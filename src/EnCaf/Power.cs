using System.Runtime.InteropServices;

namespace EnCaf;

internal sealed class Power : IDisposable
{
    const uint Continuous = 0x80000000, SystemRequired = 1, DisplayRequired = 2;
    private uint applied = Continuous;
    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    // All calls occur on the same UI thread.
    public bool Apply(bool enabled, bool display)
    {
        uint desired = Continuous | (enabled ? SystemRequired | (display ? DisplayRequired : 0u) : 0u);
        if (desired == applied) return true;
        if (SetThreadExecutionState(desired) == 0) return false;
        applied = desired;
        return true;
    }
    public void Dispose() => SetThreadExecutionState(Continuous);
}
