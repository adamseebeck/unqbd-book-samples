using System.Threading.Channels;

public class ChannelFulfillmentJobQueue : IFulfillmentJobQueue
{
    private readonly Channel<FulfillmentJob> _channel =
        Channel.CreateBounded<FulfillmentJob>(2000);

    public int Count => _channel.Reader.Count;

    public ValueTask EnqueueAsync(FulfillmentJob job, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(job, ct);

    public ValueTask<FulfillmentJob> DequeueAsync(CancellationToken ct = default) =>
        _channel.Reader.ReadAsync(ct);
}
