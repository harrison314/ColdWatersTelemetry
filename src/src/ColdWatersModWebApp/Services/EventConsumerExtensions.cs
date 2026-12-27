using ColdWatersModWebApp.Worker;

namespace ColdWatersModWebApp.Services;

public static class EventConsumerExtensions
{
    extension(IEnumerable<IEventConsumer> consumers)
    {
        public async ValueTask ForEach(ColdWatersTelemetryMessage message, CancellationToken cancellationToken)
        {
            foreach (IEventConsumer consumer in consumers)
            {
                await consumer.Process(message, cancellationToken);
            }
        }
    }
}
