using Microsoft.ML.Data;

namespace PredictiveMaintenance;

/// <summary>
/// NASA C-MAPSS FD001 turbofan degradation dataset. Each row is one operational
/// cycle of one engine: unit, cycle, 3 operational settings, 21 sensors.
/// </summary>
public static class Cmapss
{
    /// <summary>Standard RUL clip — degradation is only informative near end of life.</summary>
    public const float RulCap = 125f;

    /// <summary>1-based sensor indices that carry signal in FD001 (rest are constants).</summary>
    public static readonly int[] FeatureSensors =
        { 2, 3, 4, 7, 8, 9, 11, 12, 13, 14, 15, 17, 20, 21 };

    public static int FeatureCount => FeatureSensors.Length;

    public static string[] FeatureNames =>
        FeatureSensors.Select(s => $"sensor{s}").ToArray();
}

/// <summary>One parsed C-MAPSS row with the raw sensor vector retained.</summary>
public sealed class EngineCycle
{
    public int Unit { get; init; }
    public int Cycle { get; init; }
    public float[] Sensors { get; init; } = Array.Empty<float>(); // 21 raw sensors, 0-based
    public float[] Features { get; init; } = Array.Empty<float>(); // selected 14

    public float SensorByNumber(int oneBased) => Sensors[oneBased - 1];
}

/// <summary>ML.NET sample: selected features + (training) label.</summary>
public sealed class RulSample
{
    [VectorType(14)]
    public float[] Features { get; set; } = Array.Empty<float>();

    public float Rul { get; set; }
}

public sealed class RulPrediction
{
    [ColumnName("Score")]
    public float Rul { get; set; }
}

public static class CmapssParser
{
    /// <summary>Parse a C-MAPSS text file into per-engine ordered cycle lists.</summary>
    public static Dictionary<int, List<EngineCycle>> Parse(string path)
    {
        var byUnit = new Dictionary<int, List<EngineCycle>>();

        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            // 2 ids + 3 settings + 21 sensors = 26 columns
            if (parts.Length < 26) continue;

            var unit = int.Parse(parts[0]);
            var cycle = int.Parse(parts[1]);

            var sensors = new float[21];
            for (var i = 0; i < 21; i++)
                sensors[i] = float.Parse(parts[5 + i], System.Globalization.CultureInfo.InvariantCulture);

            var features = Cmapss.FeatureSensors
                .Select(s => sensors[s - 1])
                .ToArray();

            var row = new EngineCycle { Unit = unit, Cycle = cycle, Sensors = sensors, Features = features };
            if (!byUnit.TryGetValue(unit, out var list))
                byUnit[unit] = list = new List<EngineCycle>();
            list.Add(row);
        }

        foreach (var list in byUnit.Values)
            list.Sort((a, b) => a.Cycle.CompareTo(b.Cycle));

        return byUnit;
    }

    /// <summary>
    /// Training samples with piecewise-linear (clipped) RUL: for each engine the
    /// label is min(maxCycle - cycle, cap). Run-to-failure files only.
    /// </summary>
    public static List<RulSample> ToTrainingSamples(Dictionary<int, List<EngineCycle>> byUnit)
    {
        var samples = new List<RulSample>();
        foreach (var cycles in byUnit.Values)
        {
            var maxCycle = cycles[^1].Cycle;
            foreach (var c in cycles)
            {
                var rul = Math.Min(maxCycle - c.Cycle, Cmapss.RulCap);
                samples.Add(new RulSample { Features = c.Features, Rul = rul });
            }
        }
        return samples;
    }
}
