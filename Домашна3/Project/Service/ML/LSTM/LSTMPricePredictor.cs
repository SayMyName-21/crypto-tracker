using Tensorflow;
using Tensorflow.Keras;
using Tensorflow.Keras.Engine;
using Tensorflow.NumPy;
using static Tensorflow.Binding;
using static Tensorflow.KerasApi;
using System.Collections.Generic;
using System.IO;
using System;
using System.Linq;
using HDF.PInvoke;
using Numpy;

namespace Service.ML
{
    public class LSTMPricePredictor
    {
        private IModel _model;
        private readonly int _lookbackPeriod;
        private readonly int _features;

        public LSTMPricePredictor(int lookbackPeriod = 180, int features = 1)
        {
            _lookbackPeriod = lookbackPeriod;
            _features = features;
        }

        public void BuildModel()
        {
            var layers = new List<ILayer>
            {
                keras.layers.InputLayer(new Shape(_lookbackPeriod, _features)),

                keras.layers.LSTM(50, return_sequences: true),

                keras.layers.Dropout(0.2f),

                keras.layers.LSTM(50, return_sequences: false),

                keras.layers.Dropout(0.2f),

                keras.layers.Dense(25, activation: keras.activations.Relu),
                keras.layers.Dense(1)
            };

            _model = keras.Sequential(layers);

            _model.compile(
                optimizer: keras.optimizers.Adam(0.001f),
                loss: keras.losses.MeanSquaredError(),
                metrics: new[] { "mae" });

            Console.WriteLine("LSTM Model built successfully!");
            _model.summary();
        }

        public (float trainingLoss, float validationLoss) Train(
            NDArray X_train, NDArray y_train,
            int epochs = 50, int batchSize = 32)
        {
            if (_model == null)
                throw new InvalidOperationException("Model not built. Call BuildModel() first.");

            Console.WriteLine($"Training LSTM with {X_train.shape[0]} samples...");

            var history = _model.fit(
                x: X_train,
                y: y_train,
                batch_size: batchSize,
                epochs: epochs,
                verbose: 1,
                validation_split: 0.2f
            );

            var trainingLoss = 0.0f;
            var validationLoss = 0.0f;

            try
            {
                if (history.history.ContainsKey("loss"))
                {
                    var losses = history.history["loss"];
                    trainingLoss = (float)losses.Last();
                }

                if (history.history.ContainsKey("val_loss"))
                {
                    var valLosses = history.history["val_loss"];
                    validationLoss = (float)valLosses.Last();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not extract loss values: {ex.Message}");
            }

            Console.WriteLine($"Training complete! Final loss: {trainingLoss:F4}");

            return (trainingLoss, validationLoss);
        }

        public NDArray Predict(NDArray X)
        {
            if (_model == null)
                throw new InvalidOperationException("Model not trained or loaded");

            var tensorInput = tf.constant(X);
            var resultTensors = _model.predict(tensorInput);
            return resultTensors.numpy();
        }

        public float PredictSingle(NDArray sequence)
        {
            if (_model == null)
                throw new InvalidOperationException("Model not trained or loaded");

            var reshaped = sequence.reshape(new Shape(1, _lookbackPeriod, _features));

            var tensorInput = tf.constant(reshaped);
            var prediction = _model.predict(tensorInput);

            var resultArray = prediction.numpy();
            return (float)resultArray[0];
        }

        public void SaveModel(string path)
        {
            if (_model == null)
                throw new InvalidOperationException("No model to save");

            try
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                Console.WriteLine($"Attempting to save model to: {path}");
                Console.WriteLine($"Directory exists: {Directory.Exists(directory)}");
                Console.WriteLine($"Path contains non-ASCII: {path.Any(c => c > 127)}");
        
                _model.save(path);
        
                Console.WriteLine($"Model saved to: {path}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Save failed: {ex.Message}");
                throw new InvalidOperationException($"Failed to save model: {ex.Message}", ex);
            }
        }

        public void LoadModel(string path)
        {
            if (Directory.Exists(path))
            {
                _model = tf.keras.models.load_model(path);
                Console.WriteLine($"Model loaded from directory: {path}");
            }
            else if (File.Exists(path))
            {
                _model = tf.keras.models.load_model(path);
                Console.WriteLine($"Model loaded from file: {path}");
            }
            else
            {
                throw new FileNotFoundException($"Model not found: {path}");
            }
        }

        public bool IsModelTrained() => _model != null;
    }
}