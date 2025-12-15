using Domain.Dtos;
using Domain.Models;

namespace Service.Interfaces
{
    public interface ILSTMPredictionService
    {
        Task<LstmDto> GetPredictionAsync(int cryptoId, int daysAhead = 7);
        
        Task TrainModelAsync(int cryptoId, int epochs = 50);
        
        Task<ModelMetrics> GetModelMetricsAsync(int cryptoId);
        
        Task<bool> ModelExistsAsync(int cryptoId);
        
        Task DeleteModelAsync(int cryptoId);
    }
}