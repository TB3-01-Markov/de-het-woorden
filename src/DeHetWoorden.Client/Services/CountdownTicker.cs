namespace DeHetWoorden.Client.Services;

/// <summary>Redraws a page four times a second while <paramref name="running"/> is true, e.g. a question's countdown.</summary>
public sealed class CountdownTicker(Func<bool> running, Func<Task> redraw) : IDisposable
{
    private readonly Timer _timer = new(_ =>
    {
        if (running())
        {
            _ = redraw();
        }
    }, null, 250, 250);

    public void Dispose() => _timer.Dispose();
}
