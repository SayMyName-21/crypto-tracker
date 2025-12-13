using Domain.Dtos;
using Microsoft.AspNetCore.Mvc;
using Service.Interfaces;
using Domain.Models;

namespace WebApplication.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LSTMPredictionController : ControllerBase
    {
        private readonly ILSTMPredictionService _lstmService;
        private readonly ILogger<LSTMPredictionController> _logger;

        public LSTMPredictionController(
            ILSTMPredictionService lstmService,
            ILogger<LSTMPredictionController> logger)
        {
            _lstmService = lstmService;
            _logger = logger;
        }

        [HttpGet("{cryptoId}/predict")]
        [ProducesResponseType(typeof(LstmDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<LstmDto>> GetPrediction(
            int cryptoId, 
            [FromQuery] int daysAhead = 7)
        {
            try
            {
                if (daysAhead < 1 || daysAhead > 30)
                {
                    return BadRequest(new 
                    { 
                        message = "Days ahead must be between 1 and 30" 
                    });
                }

                _logger.LogInformation(
                    "Getting LSTM prediction for crypto {CryptoId}, {Days} days ahead",
                    cryptoId, daysAhead);

                var prediction = await _lstmService
                    .GetPredictionAsync(cryptoId, daysAhead);
                
                return Ok(prediction);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, 
                    "Invalid operation for crypto {CryptoId}", cryptoId);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error getting prediction for crypto {CryptoId}", cryptoId);
                return StatusCode(500, new 
                { 
                    message = "An error occurred while generating prediction",
                    detail = ex.Message 
                });
            }
        }

        [HttpPost("{cryptoId}/train")]  
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> TrainModel(
            int cryptoId, 
            [FromQuery] int epochs = 50)
        {
            try
            {
                if (epochs < 10 || epochs > 200)
                {
                    return BadRequest(new 
                    { 
                        message = "Epochs must be between 10 and 200" 
                    });
                }

                _logger.LogInformation(
                    "Training LSTM model for crypto {CryptoId} with {Epochs} epochs",
                    cryptoId, epochs);

                await _lstmService.TrainModelAsync(cryptoId, epochs);
                
                return Ok(new 
                { 
                    message = $"Model trained successfully with {epochs} epochs",
                    cryptoId = cryptoId
                });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, 
                    "Training failed for crypto {CryptoId}", cryptoId);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error training model for crypto {CryptoId}", cryptoId);
                return StatusCode(500, new 
                { 
                    message = "Training failed", 
                    detail = ex.Message 
                });
            }
        }

        [HttpGet("{cryptoId}/metrics")]
        [ProducesResponseType(typeof(ModelMetrics), StatusCodes.Status200OK)]
        public async Task<ActionResult<ModelMetrics>> GetModelMetrics(int cryptoId)
        {
            try
            {
                var metrics = await _lstmService.GetModelMetricsAsync(cryptoId);
                return Ok(metrics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error getting metrics for crypto {CryptoId}", cryptoId);
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("{cryptoId}/exists")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<object>> ModelExists(int cryptoId)
        {
            try
            {
                var exists = await _lstmService.ModelExistsAsync(cryptoId);
                return Ok(new { cryptoId, exists });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error checking model for crypto {CryptoId}", cryptoId);
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpDelete("{cryptoId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult> DeleteModel(int cryptoId)
        {
            try
            {
                await _lstmService.DeleteModelAsync(cryptoId);
                return Ok(new 
                { 
                    message = $"Model deleted for crypto {cryptoId}" 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error deleting model for crypto {CryptoId}", cryptoId);
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}