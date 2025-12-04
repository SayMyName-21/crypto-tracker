using Microsoft.AspNetCore.Mvc;
using Service;

namespace WebApplication.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CryptoCurrencyController : ControllerBase
{
    private readonly CryptoCurrenciesService _cryptoService;

    public CryptoCurrencyController(CryptoCurrenciesService cryptoService)
    {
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
        var cryptocurrencies = await _cryptoService.GetAllCurrenciesWithLatestPricesAsync();
        return Ok(cryptocurrencies);
    }
}