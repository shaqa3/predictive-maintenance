using Microsoft.AspNetCore.SignalR;

namespace PredictiveMaintenance;

/// <summary>
/// Push hub for the predictive-maintenance stream. On connect a client receives
/// the model scorecard and the current fleet snapshot; thereafter a "fleet"
/// batch arrives each tick.
/// </summary>
public sealed class TelemetryHub : Hub
{
    private readonly RulModel _model;
    private readonly FleetSimulator _fleet;

    public TelemetryHub(RulModel model, FleetSimulator fleet)
    {
        _model = model;
        _fleet = fleet;
    }

    public override async Task OnConnectedAsync()
    {
        var m = _model.Metrics!;
        var info = new ModelInfo(
            m.Rmse, m.Mae, m.R2,
            m.TrainRows, m.TrainEngines, m.TestEngines,
            m.Predictions,
            FleetSimulator.ChartSensorNumbers.Select(n => $"sensor{n}").ToArray(),
            _fleet.Latest.Count,
            Cmapss.RulCap);

        await Clients.Caller.SendAsync("modelInfo", info);
        await Clients.Caller.SendAsync("fleet", _fleet.Latest);
        await base.OnConnectedAsync();
    }
}
