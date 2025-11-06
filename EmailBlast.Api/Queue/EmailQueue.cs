using System.Threading.Channels;

namespace EmailBlast.Api.Queue;

public class EmailQueue
{
    private readonly Channel<int> _channel;

    public EmailQueue(int capacity = 10000)
    {
        _channel = Channel.CreateBounded<int>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        });
    }

    public async Task EnqueueAsync(int jobId, CancellationToken cancellationToken = default)
    {
        await _channel.Writer.WriteAsync(jobId, cancellationToken);
    }

    public IAsyncEnumerable<int> DequeueAllAsync(CancellationToken cancellationToken = default)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }

    public bool TryEnqueue(int jobId)
    {
        return _channel.Writer.TryWrite(jobId);
    }
}
