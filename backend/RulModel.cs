using Microsoft.ML;

namespace PredictiveMaintenance;

public sealed record PredPoint(int Unit, float Actual, float Predicted);

public sealed record ModelMetrics(
    double Rmse,
    double Mae,
    double R2,
    int TrainRows,
    int TrainEngines,
    int TestEngines,
    IReadOnlyList<PredPoint> Predictions);

/// <summary>
/// ML.NET regression model that predicts Remaining Useful Life (cycles) from a
/// turbofan's sensor readings. Trains a FastTree on the run-to-failure set and
/// evaluates on the truncated test engines against the ground-truth RUL.
/// </summary>
public sealed class RulModel
{
    private readonly MLContext _ml = new(seed: 1);
    private readonly object _predictLock = new();
    private ITransformer? _model;
    private PredictionEngine<RulSample, RulPrediction>? _engine;

    public ModelMetrics? Metrics { get; private set; }
    public bool IsReady => _model is not null;

    public void TrainAndEvaluate(string trainPath, string testPath, string rulPath, string? saveTo = null)
    {
        var trainByUnit = CmapssParser.Parse(trainPath);
        var samples = CmapssParser.ToTrainingSamples(trainByUnit);
        var data = _ml.Data.LoadFromEnumerable(samples);

        var pipeline = _ml.Transforms.NormalizeMinMax("Features")
            .Append(_ml.Regression.Trainers.FastTree(
                labelColumnName: nameof(RulSample.Rul),
                featureColumnName: nameof(RulSample.Features),
                numberOfTrees: 200,
                numberOfLeaves: 40,
                minimumExampleCountPerLeaf: 20));

        _model = pipeline.Fit(data);
        _engine = _ml.Model.CreatePredictionEngine<RulSample, RulPrediction>(_model);

        if (saveTo is not null)
            _ml.Model.Save(_model, data.Schema, saveTo);

        Metrics = Evaluate(testPath, rulPath, samples.Count, trainByUnit.Count);
    }

    public bool TryLoad(string modelPath, string testPath, string rulPath, string trainPath)
    {
        if (!File.Exists(modelPath)) return false;

        _model = _ml.Model.Load(modelPath, out _);
        _engine = _ml.Model.CreatePredictionEngine<RulSample, RulPrediction>(_model);

        // Re-derive counts for the metrics panel without retraining.
        var trainByUnit = CmapssParser.Parse(trainPath);
        var trainRows = trainByUnit.Values.Sum(v => v.Count);
        Metrics = Evaluate(testPath, rulPath, trainRows, trainByUnit.Count);
        return true;
    }

    /// <summary>Predict clamped RUL for one cycle's feature vector. Thread-safe.</summary>
    public float Predict(float[] features)
    {
        if (_engine is null) return float.NaN;
        lock (_predictLock)
        {
            var p = _engine.Predict(new RulSample { Features = features });
            return Math.Clamp(p.Rul, 0f, Cmapss.RulCap);
        }
    }

    private ModelMetrics Evaluate(string testPath, string rulPath, int trainRows, int trainEngines)
    {
        var testByUnit = CmapssParser.Parse(testPath);
        var truth = File.ReadLines(rulPath)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => float.Parse(l.Trim(), System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();

        var points = new List<PredPoint>();
        // Units are 1..N in order; RUL_FD001 line i is the truth for unit i+1.
        foreach (var (unit, cycles) in testByUnit.OrderBy(kv => kv.Key))
        {
            var last = cycles[^1];
            var predicted = Predict(last.Features);
            var actual = truth[unit - 1];
            points.Add(new PredPoint(unit, actual, predicted));
        }

        var n = points.Count;
        var mse = points.Average(p => Math.Pow(p.Predicted - p.Actual, 2));
        var mae = points.Average(p => Math.Abs(p.Predicted - p.Actual));
        var meanActual = points.Average(p => p.Actual);
        var ssTot = points.Sum(p => Math.Pow(p.Actual - meanActual, 2));
        var ssRes = points.Sum(p => Math.Pow(p.Actual - p.Predicted, 2));
        var r2 = ssTot > 0 ? 1 - ssRes / ssTot : 0;

        return new ModelMetrics(
            Rmse: Math.Sqrt(mse),
            Mae: mae,
            R2: r2,
            TrainRows: trainRows,
            TrainEngines: trainEngines,
            TestEngines: n,
            Predictions: points);
    }
}
