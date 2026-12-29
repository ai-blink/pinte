namespace Magnifier.Infrastructure;

// A UAC prompt or the lock screen takes the input desktop away. No hook callback arrives while it
// is gone, so a button released there would stay "held" here and keep every later click swallowed.
// Each change is reported once: the relay pauses on Lost and re-reads the real buttons on Returned.
internal sealed class InputDesktopTracker
{
    internal enum Change { None, Lost, Returned }

    public bool IsLost { get; private set; }

    public Change Observe(bool available)
    {
        if (available != IsLost) return Change.None;
        IsLost = !available;
        return IsLost ? Change.Lost : Change.Returned;
    }

    // Only call this where hook events may have been missed (desktop change, new hook). While the
    // hook is alive, Windows does not count the presses it swallows, so 0 would not mean released.
    public static bool KeepsDraining(bool draining, int osButtons) => draining && osButtons != 0;
}
