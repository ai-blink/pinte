namespace Magnifier.Core;

// Stable identifiers for everything the relay can say. The App layer owns the visible wording
// (Relay_<name> in Magnifier.App.Localization.Strings); RelayStatus.Message stays diagnostic text.
public enum RelayMessage
{
    None, ViewOnly, LayoutChanging, HookThreadPreparing, InputOn, WaitingForReleaseAndFrame,
    HookInstallFailed, HookRetrying, HookThreadReady, HookRecovering, HookWaitingForRelease,
    HookReconnecting, TimerInstallFailed, RelayClosed, EscapePressed, QueuePostFailed,
    StateCheckFailed, FrameWaiting, CaptureLost, DesktopChanged, ButtonReleased, EdgeReleased,
    UnsupportedButton, InputFailed, SequenceCompleted, Arriving, Pressing, Recovering,
    BetweenGestures, InputWaiting,

    FaultPreviousButtonHeld, FaultQueueFull, FaultDragQueueFull, FaultPrepareCancelled,
    FaultCursorMoved, FaultPressCancelled, FaultReleaseRefused, FaultThreadUnavailable,
    FaultPointerUnreadable, FaultLensSurface, FaultInputRefused, FaultWindows
}

public static class RelayFault
{
    private const string Key = "Magnifier.RelayMessage";

    // Tagged instead of subclassed so existing catch filters and exception types stay the same.
    public static T Tagged<T>(this T exception, RelayMessage fault) where T : Exception
    {
        exception.Data[Key] = fault;
        return exception;
    }

    public static RelayMessage Of(Exception exception) =>
        exception.Data[Key] is RelayMessage fault ? fault
        : exception is System.ComponentModel.Win32Exception ? RelayMessage.FaultWindows : RelayMessage.None;

    public static int? ErrorCodeOf(Exception exception) =>
        exception is System.ComponentModel.Win32Exception native ? native.NativeErrorCode : null;
}
