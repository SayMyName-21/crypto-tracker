namespace Service.ML;

public class ModelPathProvider
{
    private readonly string _baseDirectory;
    
    public ModelPathProvider()
    {

        _baseDirectory = @"C:\MLModels";
        if (!Directory.Exists(_baseDirectory))
        {
            Directory.CreateDirectory(_baseDirectory);
        }
    }
    
    public string GetModelPath(int cryptoId)
    {
        return Path.Combine(_baseDirectory, $"lstm_model_{cryptoId}.h5");
    }
    
    public string GetMetricsPath(int cryptoId)
    {
        return Path.Combine(_baseDirectory, $"metrics_{cryptoId}.json");
    }
}