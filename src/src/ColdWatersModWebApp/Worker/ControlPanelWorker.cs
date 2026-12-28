using ColdWatersModWebApp.Services;
using Microsoft.Extensions.Options;

namespace ColdWatersModWebApp.Worker;

public class ControlPanelWorker : IHostedService
{
    private readonly IOptions<ControlPanelSettings> settings;
    private readonly ControlPanelHub controlPanelHub;
    private readonly ILogger<ControlPanelWorker> logger;

    public ControlPanelWorker(IOptions<ControlPanelSettings> settings,
        ControlPanelHub controlPanelHub,
        ILogger<ControlPanelWorker> logger)
    {
        this.settings = settings;
        this.controlPanelHub = controlPanelHub;
        this.logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        this.controlPanelHub.Start();
        await this.controlPanelHub.ClearState();

        this.controlPanelHub.OnBtnChange = this.OnBtnChange;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        this.controlPanelHub.OnBtnChange = null;
        this.controlPanelHub.Dispose();

        return Task.CompletedTask;
    }

    private void OnBtnChange(int btnNumber, bool down)
    {
        string changeValue = $"{(down ? "down" : "up")}#{btnNumber}";

        if (this.settings.Value.Bindings.TryGetValue(changeValue, out string[]? commands))
        {
            this.ExceuteCommands(commands);
        }
    }

    private void ExceuteCommands(string[] commands)
    {
        _ = KeyExceutor.Exceute(commands, this.logger);
    }
}
