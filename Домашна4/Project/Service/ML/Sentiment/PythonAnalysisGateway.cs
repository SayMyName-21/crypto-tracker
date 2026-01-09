using System.Net.Http;
using System.Text.Json;
using Domain.Dtos;

namespace Service;

public class PythonAnalysisGateway
{
    private readonly HttpClient _httpClient;
    private const string BaseUrl = "http://localhost:8000";

    public PythonAnalysisGateway(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(BaseUrl);
    }

    public async Task<PythonSentimentResponse> GetSentimentAnalysisAsync(string symbol)
    {
        string encodedSymbol = Uri.EscapeDataString(symbol);
        string endpoint = $"api/sentiment/{encodedSymbol}?since_days=7";

        var response = await _httpClient.GetAsync(endpoint);

        if (!response.IsSuccessStatusCode)
        {
            string errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"FastAPI Sentiment failed. Status: {response.ReasonPhrase}. Details: {errorContent}");
        }

        var jsonResponse = await response.Content.ReadAsStringAsync();
        var sentimentResult = System.Text.Json.JsonSerializer.Deserialize<PythonSentimentResponse>(
            jsonResponse,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        );

        return sentimentResult;
    }
}