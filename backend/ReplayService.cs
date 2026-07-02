using Microsoft.AspNetCore.SignalR;

namespace PredictiveMaintenance;

/// <summary>Advances the fleet replay on a fixed cadence and broadcasts each batch.</summary>
public sealed class ReplayService : BackgroundService
{
    private static readonly TimeSpan Cadence = TimeSpan.FromMilliseconds(1500);

    private readonly FleetSimulator _fleet;
    private readonly IHubContext<TelemetryHub> _hub;

    public ReplayService(FleetSimulator fleet, IHubContext<TelemetryHub> hub)
    {
        _fleet = fleet;
        _hub = hub;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Cadence);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var batch = _fleet.Tick();
            await _hub.Clients.All.SendAsync("fleet", batch, stoppingToken);
        }
    }
}
