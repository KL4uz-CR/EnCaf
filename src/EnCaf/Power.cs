using System.Runtime.InteropServices;

namespace EnCaf;

internal sealed class Power : IDisposable
{
    const uint Continuous = 0x80000000, SystemRequired = 1, DisplayRequired = 2;
    private uint applied = Continuous;
    private bool released;
    private readonly Func<uint, uint> setExecutionState;
    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    public bool SystemRequested => !released && (applied & SystemRequired) != 0;
    public bool DisplayRequested => !released && (applied & DisplayRequired) != 0;

    public Power() : this(SetThreadExecutionState) { }

    internal Power(Func<uint, uint> setExecutionState) => this.setExecutionState = setExecutionState;

    // All calls occur on the same UI thread.
    public bool Apply(bool enabled, bool display)
    {
        if (released) return false;
        uint desired = Continuous | (enabled ? SystemRequired | (display ? DisplayRequired : 0u) : 0u);
        if (desired == applied) return true;
        if (setExecutionState(desired) == 0) return false;
        applied = desired;
        return true;
    }
    public void Dispose()
    {
        // A failed clear can be retried when the application context is disposed.
        if (!released)
            released = setExecutionState(Continuous) != 0;
    }
}
