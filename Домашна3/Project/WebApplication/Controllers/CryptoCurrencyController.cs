using Microsoft.AspNetCore.Mvc;
using Service;

namespace WebApplication.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CryptoCurrencyController : ControllerBase
{
    private readonly CryptoCurrenciesService _cryptoService;
    private readonly DataFillerService _dataFillerService;
    private readonly TaService _taService;


    public CryptoCurrencyController(CryptoCurrenciesService cryptoService, DataFillerService dataFillerService,
        TaService taService)
    {
        _dataFillerService = dataFillerService;
        _taService = taService;
        _cryptoService = cryptoService;
    }

    [HttpGet]
    public ActionResult<IEnumerable<string>> GetCurrencies()
    {
        return Ok();
    }

    [HttpGet("currencies")]
    public async Task<IActionResult> GetCurrenciesAsync()
    {
        var cryptocurrencies =
            await _cryptoService.GetAllCurrenciesWithLatestPricesAsync();
        return Ok(cryptocurrencies);
    }

    [HttpGet("currency/{id}/last/{days}")]
    public async Task<IActionResult> GetNDaysOfCurrency([FromRoute] int id,
        [FromRoute] int days)
    {
        var prices =
            await _cryptoService.GetLastNDaysOfCryptocurrencyInfoByIdWithAllPricesNotNullAsync(id, days);
        return Ok(prices);
    }

    [HttpGet("analysis/{id}")]
    public async Task<IActionResult> GetLastNDaysOfCurrencyAnalysis([FromRoute] int id)
    {
        var data =
            await _taService.PerformTechnicalAnalysis(id);
        return Ok(data);
    }

    [HttpGet("fill")]
    public async Task<IActionResult> FillDatabase()
    {
        try
        {
            await _dataFillerService.RunDatabaseFillerAsync();
            return Ok(new { message = "Database filled successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}