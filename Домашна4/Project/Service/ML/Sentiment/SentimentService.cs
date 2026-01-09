using System.Linq;
using System.Threading.Tasks;
using System;
using Domain.Dtos; 

namespace Service;

public class SentimentService
{
    private readonly CryptoCurrenciesService _cryptoCurrenciesService;
    private readonly PythonAnalysisGateway _pythonGateway;

    public SentimentService(
        CryptoCurrenciesService cryptoCurrenciesService, 
        PythonAnalysisGateway pythonGateway)
    {
        _cryptoCurrenciesService = cryptoCurrenciesService;
        _pythonGateway = pythonGateway;
    }

    public async Task<object> GetAggregatedSentiment(int cryptoId)
    {
        string symbol = await _cryptoCurrenciesService.GetSymbolByIdAsync(cryptoId);
        
        PythonSentimentResponse sentimentResponse = 
            await _pythonGateway.GetSentimentAnalysisAsync(symbol);
        
        
        double totalScore = sentimentResponse.sentiment
            .Sum(r => r.score * (r.label.Equals("POSITIVE", StringComparison.OrdinalIgnoreCase) ? 1.0 : -1.0));
            
        double aggregatedScore = totalScore / Math.Max(1.0, sentimentResponse.sentiment.Count);

        return new 
        {
            symbol = symbol.Replace("/", "%2F"),
            rawResults = sentimentResponse.sentiment,
            aggregatedScore = aggregatedScore
        };
    }
}