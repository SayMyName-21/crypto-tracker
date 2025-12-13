namespace Domain.Dtos
{
    public class LstmDto
    {
        public int CryptoId { get; set; }
        public string CryptoName { get; set; } = string.Empty;
        public List<PredictionPoint> Predictions { get; set; } = new();
        public ModelMetrics Metrics { get; set; } = new();
        public DateTime TrainedOn { get; set; }
        public int LookbackPeriod { get; set; }
        public int TrainingDataPoints { get; set; }
    }

    public class PredictionPoint
    {
        public DateTime Date { get; set; }
        public double PredictedPrice { get; set; }
        
        public double ActualPrice { get; set; }
        public ConfidenceInterval Confidence { get; set; } = new();
        public string Trend { get; set; } = "Neutral";
    }

    public class ConfidenceInterval
    {
        public double Lower { get; set; }
        public double Upper { get; set; }
        public double ConfidenceLevel { get; set; } = 0.95;
    }

    public class ModelMetrics
    {
        public double Rmse { get; set; }
        public double Mape { get; set; }
        public double RSquared { get; set; }
        public double Mae { get; set; }
        public int EpochsTrained { get; set; }
        public double TrainingLoss { get; set; }
        public double ValidationLoss { get; set; }
    }

    public class TrainingProgressDto
    {
        public int Epoch { get; set; }
        public double Loss { get; set; }
        public double ValidationLoss { get; set; }
        public string Status { get; set; } = "Training";
    }
}