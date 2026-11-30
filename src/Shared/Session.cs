namespace EnCaf;

internal sealed class Session
{
    public bool Enabled { get; private set; }
    public DateTimeOffset? EndsAt { get; private set; }
    public void Start(DateTimeOffset? end) { Enabled = true; EndsAt = end; }
    public void Stop() { Enabled = false; EndsAt = null; }
    public bool Expire(DateTimeOffset now)
    {
        if (!Enabled || EndsAt is not { } end || now < end) return false;
        Stop();
        return true;
    }
    public bool Effective(bool pauseOnBattery, bool onBattery) =>
        Enabled && !(pauseOnBattery && onBattery);
}
