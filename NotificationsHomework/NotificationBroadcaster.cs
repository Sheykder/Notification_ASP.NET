using System.Threading.Channels;

namespace NotificationsHomework;

public class NotificationBroadcaster
{
    private readonly Channel<string> _channel = Channel.CreateUnbounded<string>();

    public async Task BroadcastAsync(string message)
    {
        await _channel.Writer.WriteAsync(message);
    }

    public IAsyncEnumerable<string> SubscribeAsync(CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}
