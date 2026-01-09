namespace Domain.Models;

public class TimeframeAnalysis
{
    public string Timeframe { get; set; } = string.Empty;
    public string TimeframeDecision { get; set; } = "HOLD";
    public double LatestPrice { get; set; }
    public List<IndicatorSignal> IndicatorSignals { get; set; } = new();
}