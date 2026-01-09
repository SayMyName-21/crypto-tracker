namespace Domain.Dtos;

public class SentimentDto
{
    public string label { get; set; }  
    public double score { get; set; }
}

public class PythonSentimentResponse
{
    public string symbol { get; set; }
    public List<SentimentDto> sentiment { get; set; }
}