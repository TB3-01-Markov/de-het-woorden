namespace DeHetWoorden.Client.Pages;

/// <summary>Counts down the seconds of a live question on the client, based on what the server said.</summary>
internal sealed class LiveClock
{
    private DateTime _endsAt;
    private int _total;

    public void Set(double secondsLeft, int total)
    {
        _endsAt = DateTime.UtcNow.AddSeconds(secondsLeft);
        _total = total;
    }

    public double SecondsLeft => Math.Max(0, (_endsAt - DateTime.UtcNow).TotalSeconds);
    public int Whole => (int)Math.Ceiling(SecondsLeft);
    public double Fraction => _total == 0 ? 0 : SecondsLeft / _total;
    public string Percent => (Fraction * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
}
