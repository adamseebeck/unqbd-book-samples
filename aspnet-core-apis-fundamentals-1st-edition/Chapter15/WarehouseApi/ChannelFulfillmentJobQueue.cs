using System.Threading.Channels;

public class ChannelFulfillmentJobQueue : IFulfillmentJobQueue
{
    private readonly Channel<FulfillmentJob> _channel;

    public ChannelFulfillmentJobQueue()
    {
        _channel = Channel.CreateBounded<FulfillmentJob>(new BoundedChannelOptions(capacity: 1000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public ValueTask EnqueueAsync(FulfillmentJob job, CancellationToken cancellationToken = default)
    {
        return _channel.Writer.WriteAsync(job, cancellationToken);
    }

    public ValueTask<FulfillmentJob> DequeueAsync(CancellationToken cancellationToken = default)
    {
        return _channel.Reader.ReadAsync(cancellationToken);
    }
}
