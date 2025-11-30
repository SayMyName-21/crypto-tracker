using Microsoft.AspNetCore.Mvc;

namespace WebApplication.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CryptoCurrencyController : ControllerBase
{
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
}