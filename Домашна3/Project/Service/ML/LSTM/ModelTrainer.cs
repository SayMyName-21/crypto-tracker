using Domain.Dtos;
using Domain.Models;
using Domain.Models;
using Tensorflow.NumPy; 
using Service.ML;

namespace Service.ML
{
    public class ModelTrainer
    {
        private readonly DataPreprocessor _preprocessor;
        private readonly int _lookbackPeriod;
        
        public ModelTrainer(int lookbackPeriod = 30)
        {
            _preprocessor = new DataPreprocessor();
            _lookbackPeriod = lookbackPeriod;
        }
        
        public (LSTMPricePredictor model, ModelMetrics metrics) TrainModel(
            List<Cryptocurrencyprice> historicalData,
            int epochs = 50)
        {
            Console.WriteLine($"Starting training with {historicalData.Count} data points...");
            
            var (X, y, minPrice, maxPrice) = _preprocessor.PrepareData(
                historicalData, _lookbackPeriod);
            
            Console.WriteLine($"Prepared {X.shape[0]} sequences");
            
            int trainSize = (int)(X.shape[0] * 0.7);
            
            var X_train = X[$":{trainSize}"];
            var y_train = y[$":{trainSize}"];
            var X_test = X[$"{trainSize}:"];
            var y_test = y[$"{trainSize}:"];
            
            Console.WriteLine($"Training set: {X_train.shape[0]} samples");
            Console.WriteLine($"Test set: {X_test.shape[0]} samples");
            
            // Изгради и тренирај модел
            var predictor = new LSTMPricePredictor(_lookbackPeriod);
            predictor.BuildModel();
            
            var (trainingLoss, validationLoss) = predictor.Train(
                X_train, y_train, epochs: epochs);
            
            // Евалуирај на test set
            var predictions = predictor.Predict(X_test);
            var metrics = CalculateMetrics(
                y_test, predictions, minPrice, maxPrice, epochs, 
                trainingLoss, validationLoss);
            
            Console.WriteLine($"Training complete!");
            Console.WriteLine($"RMSE: {metrics.Rmse:F2}");
            Console.WriteLine($"MAPE: {metrics.Mape:F2}%");
            Console.WriteLine($"R²: {metrics.RSquared:F4}");
            
            return (predictor, metrics);
        }
        
        private ModelMetrics CalculateMetrics(
            NDArray y_true, NDArray y_pred,
            float minPrice, float maxPrice,
            int epochs, float trainingLoss, float validationLoss)
        {
            var yTrueArray = y_true.ToArray<float>(); 
            var yPredArray = y_pred.reshape(-1).ToArray<float>();
            
            var yTrueReal = _preprocessor.DenormalizePrices(
                yTrueArray, minPrice, maxPrice);
            var yPredReal = _preprocessor.DenormalizePrices(
                yPredArray, minPrice, maxPrice);
            
            var squaredErrors = yTrueReal
                .Zip(yPredReal, (t, p) => Math.Pow(t - p, 2));
            var rmse = Math.Sqrt(squaredErrors.Average());
            
            var absoluteErrors = yTrueReal
                .Zip(yPredReal, (t, p) => Math.Abs(t - p));
            var mae = absoluteErrors.Average();
            
            var percentageErrors = yTrueReal
                .Zip(yPredReal, (t, p) => Math.Abs((t - p) / t) * 100)
                .Where(pe => !float.IsInfinity(pe) && !float.IsNaN(pe));
            var mape = percentageErrors.Any() ? percentageErrors.Average() : 0;
            
            var mean = yTrueReal.Average();
            var ssTotal = yTrueReal.Sum(t => Math.Pow(t - mean, 2));
            var ssResidual = yTrueReal
                .Zip(yPredReal, (t, p) => Math.Pow(t - p, 2))
                .Sum();
            var rSquared = ssTotal > 0 ? 1 - (ssResidual / ssTotal) : 0;
            
            return new ModelMetrics
            {
                Rmse = rmse,
                Mae = mae,
                Mape = mape,
                RSquared = rSquared,
                EpochsTrained = epochs,
                TrainingLoss = trainingLoss,
                ValidationLoss = validationLoss
            };
        }
    }
}