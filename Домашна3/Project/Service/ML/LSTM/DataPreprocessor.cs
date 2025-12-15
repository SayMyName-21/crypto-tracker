using Domain.Models;
using Tensorflow;
using Tensorflow.NumPy;
using np = Tensorflow.NumPy.np;

namespace Service.ML
{
    public class DataPreprocessor
    {
        private float[,] To2DArray(List<float[]>? jaggedArray)
        {
            if (jaggedArray == null || !jaggedArray.Any())
                return new float[0, 0];

            int rows = jaggedArray.Count;
            int cols = jaggedArray[0].Length;
            float[,] result = new float[rows, cols];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    result[i, j] = jaggedArray[i][j];
                }
            }

            return result;
        }
        
        private float[,,] To3DArray(List<float[][]> jaggedStructure)
        {
            if (jaggedStructure == null || !jaggedStructure.Any())
                return new float[0, 0, 0];
        
            int dim0 = jaggedStructure.Count;
            int dim1 = jaggedStructure[0].Length;
            int dim2 = jaggedStructure[0][0].Length;
        
            float[,,] result = new float[dim0, dim1, dim2];
        
            for (int i = 0; i < dim0; i++)
            {
                for (int j = 0; j < dim1; j++)
                {
                    for (int k = 0; k < dim2; k++)
                    {
                        result[i, j, k] = jaggedStructure[i][j][k];
                    }
                }
            }
            return result;
        }

        private float _minPrice;
        private float _maxPrice;

        public (NDArray X, NDArray y, float min, float max) PrepareData(
            List<Cryptocurrencyprice> historicalData,
            int lookbackPeriod)
        {
            var prices = historicalData
                .OrderBy(c => c.Timestamp)
                .Where(c => c.Close.HasValue) 
                .Select(c => (float)c.Close!.Value)
                .ToArray();

            if (prices.Length < lookbackPeriod + 1)
            {
                throw new InvalidOperationException(
                    $"Insufficient data: {prices.Length} points, need at least {lookbackPeriod + 1}");
            }

            _minPrice = prices.Min();
            _maxPrice = prices.Max();

            if (_maxPrice == _minPrice)
            {
                _maxPrice += 0.0001f;
            }

            var normalizedPrices = prices
                .Select(p => Normalize(p, _minPrice, _maxPrice))
                .ToArray();

            var xList = new List<float[]>();
            var yList = new List<float>();

            for (int i = 0; i < normalizedPrices.Length - lookbackPeriod; i++)
            {
                xList.Add(normalizedPrices
                    .Skip(i)
                    .Take(lookbackPeriod)
                    .ToArray());

                yList.Add(normalizedPrices[i + lookbackPeriod]);
            }

            var X_data_2d = To2DArray(xList);
            var X = np.array(X_data_2d);
            var y = np.array(yList.ToArray());

            X = X.reshape(new(y.shape[0], lookbackPeriod, 1));

            return (X, y, _minPrice, _maxPrice);
        }


        public (NDArray X, NDArray y, float min, float max) PrepareMultiFeatureData(
            List<Cryptocurrencyprice> historicalData,
            int lookbackPeriod)
        {
            var dataPoints = historicalData
                .OrderBy(c => c.Timestamp)
                .Where(c => c.Close.HasValue && c.Open.HasValue
                                             && c.High.HasValue && c.Low.HasValue)
                .ToList();

            if (dataPoints.Count < lookbackPeriod + 1)
            {
                throw new InvalidOperationException("Insufficient data for multi-feature");
            }

            var closeData = dataPoints.Select(d => (float)d.Close!.Value).ToArray();
            _minPrice = closeData.Min();
            _maxPrice = closeData.Max();

            if (_maxPrice == _minPrice) _maxPrice += 0.0001f;

            var features = new List<float[][]>();
            var targets = new List<float>();

            int numDataPoints = dataPoints.Count;

            for (int i = 0; i < numDataPoints - lookbackPeriod; i++)
            {
                var sequence = new List<float[]>();

                for (int j = 0; j < lookbackPeriod; j++)
                {
                    var point = dataPoints[i + j];
                    sequence.Add(new[]
                    {
                        Normalize((float)point.Open!.Value, _minPrice, _maxPrice),
                        Normalize((float)point.High!.Value, _minPrice, _maxPrice),
                        Normalize((float)point.Low!.Value, _minPrice, _maxPrice),
                        Normalize((float)point.Close!.Value, _minPrice, _maxPrice)
                    });
                }

                features.Add(sequence.ToArray());

                targets.Add(Normalize(
                    (float)dataPoints[i + lookbackPeriod].Close!.Value,
                    _minPrice, _maxPrice));
            }

            var X_data_3d = To3DArray(features);
            var X = np.array(X_data_3d);
            var y = np.array(targets.ToArray());


            return (X, y.reshape(new(-1, 1)), _minPrice, _maxPrice);
        }

        private float Normalize(float value, float min, float max)
        {
            return (value - min) / (max - min);
        }

        public float[] DenormalizePrices(float[] normalizedPrices,
            float min, float max)
        {
            return normalizedPrices
                .Select(p => DenormalizePrice(p, min, max))
                .ToArray();
        }

        public float DenormalizePrice(float normalizedPrice, float min, float max)
        {
            return normalizedPrice * (max - min) + min;
        }

        public NDArray GetLastSequence(NDArray X_data)
        {
            if (X_data.ndim < 3 || X_data.shape[0] == 0)
            {
                throw new InvalidOperationException(
                    "X_data is not in the expected (samples, lookback, features) shape.");
            }

            return X_data[X_data.shape[0] - 1];
        }
    }
}