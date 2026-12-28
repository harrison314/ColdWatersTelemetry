using ColdWatersModWebApp.Worker;

namespace ColdWatersModWebApp.Services;

public interface IEventConsumer
{
    ValueTask Process(ColdWatersTelemetryMessage message, CancellationToken cancellationToken);
}
