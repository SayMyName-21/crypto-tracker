using System.Text.Json;
using Domain.Dtos;
using Domain.Models;
using Tensorflow.NumPy; 
using Repository.Interfaces;
using Service.Interfaces;
using Service;

namespace Service.ML
{
    public class LstmPredictionService : ILSTMPredictionService
    {
        private readonly IRepository<Cryptocurrencyprice> _repository;
        private readonly string _modelsPath;
        private readonly int _lookbackPeriod = 30;
        
        public LstmPredictionService(IRepository<Cryptocurrencyprice> repository)
        {
            _repository = repository;
            _modelsPath = @"C:\MLModels";
            Directory.CreateDirectory(_modelsPath);
        }
        
        public async Task<LstmDto> GetPredictionAsync(
            int cryptoId, int daysAhead = 7)
        {
            var modelPath = GetModelPath(cryptoId);
            
            if (!Directory.Exists(modelPath) && !File.Exists(modelPath))
            {
                Console.WriteLine($"Model not found for crypto {cryptoId}. Training...");
                await TrainModelAsync(cryptoId);
            }
            
            var predictor = new LSTMPricePredictor(_lookbackPeriod);
            predictor.LoadModel(modelPath);
            
            var historicalData = await _repository
                .GetHistoricalPricesAsync(cryptoId, _lookbackPeriod * 3);
            
            if (historicalData.Count < _lookbackPeriod)
            {
                throw new InvalidOperationException(
                    $"Insufficient data: need {_lookbackPeriod} days, got {historicalData.Count}");
            }
            
            var crypto = await _repository.GetByIdAsync(cryptoId);
            var preprocessor = new DataPreprocessor();
            var (X, _, minPrice, maxPrice) = preprocessor.PrepareData(
                historicalData, _lookbackPeriod);
            
            var lastSequence = preprocessor.GetLastSequence(X);
            
            var predictions = new List<PredictionPoint>();
            NDArray currentSequence = lastSequence;
            
            for (int i = 0; i < daysAhead; i++)
            {
                var normalizedPrediction = predictor.PredictSingle(currentSequence);
                
                var predictedPrice = preprocessor.DenormalizePrice(
                    normalizedPrediction, minPrice, maxPrice);
                
                string trend = "Neutral";
                if (i > 0)
                {
                    var previousPrice = predictions[i - 1].PredictedPrice;
                    var change = ((predictedPrice - previousPrice) / previousPrice) * 100;
                    
                    if (change > 1) trend = "Bullish";
                    else if (change < -1) trend = "Bearish";
                }
                
                predictions.Add(new PredictionPoint
                {
                    Date = DateTime.Today.AddDays(i + 1),
                    PredictedPrice = predictedPrice,
                    Confidence = new ConfidenceInterval
                    {
                        Lower = predictedPrice * 0.95,
                        Upper = predictedPrice * 1.05,
                        ConfidenceLevel = 0.95
                    },
                    Trend = trend
                });
                
                currentSequence = UpdateSequence(currentSequence, normalizedPrediction);
            }
            
            var metrics = await GetModelMetricsAsync(cryptoId);
            
            return new LstmDto()
            {
                CryptoId = cryptoId,
                CryptoName = crypto.Symbol ?? "Unknown",
                Predictions = predictions,
                Metrics = metrics,
                TrainedOn = Directory.Exists(modelPath) 
                    ? Directory.GetLastWriteTime(modelPath) 
                    : File.GetLastWriteTime(modelPath),
                LookbackPeriod = _lookbackPeriod,
                TrainingDataPoints = historicalData.Count
            };
        }
        
        private NDArray UpdateSequence(NDArray currentSequence, float newValue)
        {
            var sequenceList = new List<float>();
            
            for (int i = 1; i < _lookbackPeriod; i++)
            {
                sequenceList.Add((float)currentSequence[i, 0]);
            }
            
            sequenceList.Add(newValue);
            
            var data = new float[_lookbackPeriod, 1];
            for (int i = 0; i < _lookbackPeriod; i++)
            {
                data[i, 0] = sequenceList[i];
            }
            
            return np.array(data);
        }
        
        public async Task TrainModelAsync(int cryptoId, int epochs = 50)
        {
            Console.WriteLine($"Training LSTM model for crypto {cryptoId}...");
            
            var historicalData = await _repository
                .GetHistoricalPricesAsync(cryptoId, 365);
            
            if (historicalData.Count < _lookbackPeriod + 30)
            {
                throw new InvalidOperationException(
                    $"Insufficient data: need at least {_lookbackPeriod + 30} days, " +
                    $"got {historicalData.Count}");
            }
            
            var trainer = new ModelTrainer(_lookbackPeriod);
            var (model, metrics) = trainer.TrainModel(historicalData, epochs);
            
            var modelPath = GetModelPath(cryptoId);
            Console.WriteLine($"Training complete. Saving model to: {modelPath}");
            model.SaveModel(modelPath);
            
            var metricsPath = GetMetricsPath(cryptoId);
            var json = JsonSerializer.Serialize(metrics, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            await File.WriteAllTextAsync(metricsPath, json);
            
            Console.WriteLine($"Model and metrics saved successfully for crypto {cryptoId}");
        }
        
        public async Task<ModelMetrics> GetModelMetricsAsync(int cryptoId)
        {
            var metricsPath = GetMetricsPath(cryptoId);
            
            if (!File.Exists(metricsPath))
            {
                return new ModelMetrics();
            }
            
            try
            {
                var json = await File.ReadAllTextAsync(metricsPath);
                return JsonSerializer.Deserialize<ModelMetrics>(json) 
                    ?? new ModelMetrics();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading metrics: {ex.Message}");
                return new ModelMetrics();
            }
        }
        
        public Task<bool> ModelExistsAsync(int cryptoId)
        {
            var modelPath = GetModelPath(cryptoId);
            return Task.FromResult(Directory.Exists(modelPath) || File.Exists(modelPath));
        }
        
        public Task DeleteModelAsync(int cryptoId)
        {
            var modelPath = GetModelPath(cryptoId);
            var metricsPath = GetMetricsPath(cryptoId);
            
            if (Directory.Exists(modelPath))
            {
                Directory.Delete(modelPath, true);
                Console.WriteLine($"Model deleted: {modelPath}");
            }
            else if (File.Exists(modelPath))
            {
                File.Delete(modelPath);
                Console.WriteLine($"Model deleted: {modelPath}");
            }
            
            if (File.Exists(metricsPath))
            {
                File.Delete(metricsPath);
                Console.WriteLine($"Metrics deleted: {metricsPath}");
            }
            
            return Task.CompletedTask;
        }
        
        private string GetModelPath(int cryptoId) =>
            Path.Combine(_modelsPath, $"lstm_model_{cryptoId}.h5");
        
        private string GetMetricsPath(int cryptoId) =>
            Path.Combine(_modelsPath, $"metrics_{cryptoId}.json");
    }
}