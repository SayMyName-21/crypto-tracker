namespace Domain.Models;

public class IndicatorSignal
{
    public string Name { get; set; }
    public string Type { get; set; }
    public double LatestValue { get; set; }
    public string Signal { get; set; }

    public double High { get; set; }

    public double Low { get; set; }
}

