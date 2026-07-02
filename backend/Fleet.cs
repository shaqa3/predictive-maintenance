namespace PredictiveMaintenance;

public sealed record SensorReading(string Name, float Value);

/// <summary>Live state of one engine at its current replay cycle.</summary>
public sealed record EngineState(
    int Id,
    int Cycle,
    int TotalCycles,
    int FailureCycle,
    float PredictedRul,
    float TrueRul,
    float Health,
    string Status,
    bool Anomaly,
    IReadOnlyList<SensorReading> Sensors);

public sealed record ModelInfo(
    double Rmse,
    double Mae,
    double R2,
    int TrainRows,
    int TrainEngines,
    int TestEngines,
    IReadOnlyList<PredPoint> Predictions,
    string[] ChartSensors,
    int FleetSize,
    float RulCap);

/// <summary>Per-engine replay cursor over its held-out test cycles.</summary>
internal sealed class EngineReplay
{
    public required int Id { get; init; }
    public required List<EngineCycle> Cycles { get; init; }
    public required int FailureCycle { get; init; } // absolute cycle at which failure occurs
    public required bool[] Anomalies { get; init; }
    public int Cursor { get; set; }
}

/// <summary>
/// Streams a fixed fleet of held-out test engines through the RUL model one
/// cycle at a time. Test engines are truncated before failure, but since the
/// ground-truth RUL at truncation is known, the true remaining life at every
/// earlier cycle is recoverable (failureCycle - cycle) — so the stream carries
/// both the model's prediction and the actual, for an honest live comparison.
/// </summary>
public sealed class FleetSimulator
{
    // Sensors surfaced for the detail charts (all trend with degradation).
    public static readonly int[] ChartSensorNumbers = { 4, 11, 15, 21 };
    private const int AnomalySensor = 11;

    private readonly RulModel _model;
    private readonly List<EngineReplay> _fleet = new();
    private readonly object _gate = new();

    public IReadOnlyList<EngineState> Latest { get; private set; } = Array.Empty<EngineState>();

    public FleetSimulator(RulModel model, string testPath, string rulPath, int fleetSize = 16)
    {
        _model = model;

        var testByUnit = CmapssParser.Parse(testPath);
        var truth = File.ReadLines(rulPath)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => float.Parse(l.Trim(), System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();

        // Pick a spread of engines across the ground-truth RUL range so the fleet
        // shows healthy, warning, and critical engines at once.
        var ordered = testByUnit.Keys.OrderBy(u => truth[u - 1]).ToList();
        var chosen = new List<int>();
        for (var k = 0; k < fleetSize; k++)
            chosen.Add(ordered[(int)((double)k / fleetSize * ordered.Count)]);

        var distinct = chosen.Distinct().ToList();
        var index = 0;
        foreach (var unit in distinct)
        {
            var cycles = testByUnit[unit];
            var len = cycles.Count;
            var trueRulAtEnd = (int)truth[unit - 1];
            var failureCycle = cycles[^1].Cycle + trueRulAtEnd;

            var series = cycles.Select(c => c.SensorByNumber(AnomalySensor)).ToList();
            var anomalies = AnomalyDetector.Detect(series);

            // Stagger start positions so the initial view spans healthy → critical:
            // engines are sorted by ground-truth RUL ascending, so start the
            // low-life engines deep into their run and the long-life ones early.
            var rank = (double)index / Math.Max(1, distinct.Count - 1);
            var startFraction = 0.92 * (1 - rank) + 0.03;
            var cursor = (int)(startFraction * (len - 1));

            _fleet.Add(new EngineReplay
            {
                Id = unit,
                Cycles = cycles,
                FailureCycle = failureCycle,
                Anomalies = anomalies,
                Cursor = cursor,
            });
            index++;
        }

        Latest = BuildSnapshot();
    }

    /// <summary>Advance every engine one cycle (looping at end) and rebuild state.</summary>
    public IReadOnlyList<EngineState> Tick()
    {
        lock (_gate)
        {
            foreach (var e in _fleet)
                e.Cursor = e.Cursor + 1 >= e.Cycles.Count ? 0 : e.Cursor + 1;
            Latest = BuildSnapshot();
            return Latest;
        }
    }

    private IReadOnlyList<EngineState> BuildSnapshot()
    {
        var states = new List<EngineState>(_fleet.Count);
        foreach (var e in _fleet)
        {
            var cycle = e.Cycles[e.Cursor];
            var predicted = _model.Predict(cycle.Features);
            var trueRul = Math.Max(0, e.FailureCycle - cycle.Cycle);
            var health = Math.Clamp(predicted / Cmapss.RulCap * 100f, 0f, 100f);
            var status = predicted >= 60 ? "healthy" : predicted >= 30 ? "warning" : "critical";

            var sensors = ChartSensorNumbers
                .Select(n => new SensorReading($"sensor{n}", cycle.SensorByNumber(n)))
                .ToList();

            states.Add(new EngineState(
                Id: e.Id,
                Cycle: cycle.Cycle,
                TotalCycles: e.Cycles[^1].Cycle,
                FailureCycle: e.FailureCycle,
                PredictedRul: (float)Math.Round(predicted, 1),
                TrueRul: trueRul,
                Health: (float)Math.Round(health, 1),
                Status: status,
                Anomaly: e.Anomalies[e.Cursor],
                Sensors: sensors));
        }
        return states.OrderBy(s => s.PredictedRul).ToList();
    }
}
