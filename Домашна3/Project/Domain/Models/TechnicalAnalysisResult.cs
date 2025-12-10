namespace Domain.Models;

public class TechnicalAnalysisResult
{
    public string Symbol { get; set; } = string.Empty;
    public string OverallDecision { get; set; } = "HOLD";
    public TimeframeAnalysis DailyAnalysis { get; set; } = new();
    public TimeframeAnalysis WeeklyAnalysis { get; set; } = new();
    public TimeframeAnalysis MonthlyAnalysis { get; set; } = new();
}