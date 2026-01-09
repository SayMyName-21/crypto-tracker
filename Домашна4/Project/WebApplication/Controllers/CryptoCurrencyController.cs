using Domain.Dtos;
using Domain.Models;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace WebApplication.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CryptoCurrencyController : ControllerBase
{
    private readonly CryptoCurrenciesService _cryptoService;
    private readonly DataFillerService _dataFillerService;
    private readonly SentimentService _sentimentService;
    private readonly AnalysisFactoryService _analysisFactoryService;
    private readonly TaService _taService;


    public CryptoCurrencyController(CryptoCurrenciesService cryptoService, DataFillerService dataFillerService,
        TaService taService, SentimentService sentimentService, AnalysisFactoryService analysisFactoryService)
    {
        _dataFillerService = dataFillerService;
        _taService = taService;
        _sentimentService = sentimentService;
        _analysisFactoryService = analysisFactoryService;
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
    
    [HttpGet("currencies/paged")]
    public async Task<ActionResult<PaginatedResult<CryptocurrencyDto>>> GetCurrenciesPaged(
        [FromQuery] int pageNumber = 0, 
        [FromQuery] int pageSize = 25)
    {
        if (pageSize > 100) pageSize = 100; 
        if (pageNumber < 0) pageNumber = 0;
    
        var currencies = await _cryptoService.GetAllCurrenciesWithLatestPricesPaginatedAsync(pageNumber, pageSize);
        return Ok(currencies);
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
    public async Task<IActionResult> GetAnalysis([FromRoute] int id, [FromQuery] string type)
    {
        var result = await _analysisFactoryService.RunAnalysis(id, type);

        if (result == null)
        {
            return BadRequest("Invalid analysis type provided.");
        }

        return Ok(result);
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

    [HttpGet("sentiment/{id}")] 
    public async Task<IActionResult> GetSentimentAnalysis([FromRoute] int id)
    {
        try
        {
            var sentimentData = await _sentimentService.GetAggregatedSentiment(id);

            return Ok(sentimentData);
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(503, new { error = "Analysis Service Unavailable: " + ex.Message });
        }
    }
}