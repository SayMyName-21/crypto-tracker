namespace Service;

public class AnalysisFactoryService
{
    private readonly TaService _taService;
    private readonly SentimentService _sentimentService;

    public AnalysisFactoryService(TaService taService, SentimentService sentimentService)
    {
        _taService = taService;
        _sentimentService = sentimentService;
    }

    public async Task<object?> RunAnalysis(int id, string type)
    {
        if (type == "technical")
        {
            return await _taService.PerformTechnicalAnalysis(id);
        }

        if (type == "sentiment")
        {
            return await _sentimentService.GetAggregatedSentiment(id);
        }

        // Return null or throw an exception if the type doesn't match
        return null;
    }
}