using Microsoft.AspNetCore.Mvc;
using Service;

namespace WebApplication.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CryptoCurrencyController : ControllerBase
{
    private readonly CryptoCurrenciesService _cryptoService;
    private DataFillerService _dataFillerService;

    public CryptoCurrencyController(CryptoCurrenciesService cryptoService, DataFillerService dataFillerService)
    {
        _dataFillerService = dataFillerService;
        _cryptoService = cryptoService;
    }

    [HttpGet]
    public ActionResult<IEnumerable<string>> GetCurrencies()
    {
        // For now, let's just return some dummy data to confirm it works
        var data = new List<string>
        {
            "Bitcoin (BTC)",
            "Ethereum (ETH)",
            "Cardano (ADA)"
        };

        // Ok() returns an HTTP 200 status code with the JSON data
        return Ok(data);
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