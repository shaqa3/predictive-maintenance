using Microsoft.ML;
using Microsoft.ML.Data;

namespace PredictiveMaintenance;

/// <summary>
/// Batch SSA spike detection over a single sensor series. We precompute anomaly
/// flags per engine before replay, so the live stream can surface them without
/// per-tick model state. Falls back to a robust z-score if the series is too
/// short for SSA or the transform throws.
/// </summary>
public static class AnomalyDetector
{
    private sealed class Point { public float Value { get; set; } }

    private sealed class SpikePrediction
    {
        [VectorType(3)]
        public double[] Prediction { get; set; } = Array.Empty<double>();
    }

    public static bool[] Detect(IReadOnlyList<float> series)
    {
        var n = series.Count;
        var flags = new bool[n];
        if (n < 30) return flags; // too short to model a trend/seasonality

        try
        {
            var ml = new MLContext(seed: 1);
            var data = ml.Data.LoadFromEnumerable(series.Select(v => new Point { Value = v }));

            var trainingWindow = Math.Min(100, Math.Max(20, n / 2));
            var pvalueHistory = Math.Max(5, Math.Min(30, n / 4));
            var seasonality = Math.Max(2, Math.Min(12, trainingWindow / 4));

            var pipeline = ml.Transforms.DetectSpikeBySsa(
                outputColumnName: nameof(SpikePrediction.Prediction),
                inputColumnName: nameof(Point.Value),
                confidence: 95.0,
                pvalueHistoryLength: pvalueHistory,
                trainingWindowSize: trainingWindow,
                seasonalityWindowSize: seasonality);

            var transformed = pipeline.Fit(data).Transform(data);
            var preds = ml.Data.CreateEnumerable<SpikePrediction>(transformed, reuseRowObject: false).ToList();

            for (var i = 0; i < preds.Count && i < n; i++)
                flags[i] = preds[i].Prediction.Length > 0 && preds[i].Prediction[0] == 1;

            return flags;
        }
        catch
        {
            return ZScore(series);
        }
    }

    // Rolling z-score fallback: flag points > 3σ from the trailing mean.
    private static bool[] ZScore(IReadOnlyList<float> series)
    {
        var n = series.Count;
        var flags = new bool[n];
        const int window = 20;
        for (var i = window; i < n; i++)
        {
            double sum = 0, sumSq = 0;
            for (var j = i - window; j < i; j++) { sum += series[j]; sumSq += series[j] * series[j]; }
            var mean = sum / window;
            var sd = Math.Sqrt(Math.Max(1e-9, sumSq / window - mean * mean));
            flags[i] = Math.Abs(series[i] - mean) > 3 * sd;
        }
        return flags;
    }
}
