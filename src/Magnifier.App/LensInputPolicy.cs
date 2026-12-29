using Magnifier.Core;

namespace Magnifier.App;

/// <summary>Remembers a start request that only lacked a captured frame, so it is not lost.</summary>
internal sealed class PendingInputStart
{
    public bool IsWaiting { get; private set; }

    /// <summary>true = start now. A blocked lens (hidden, hand tool, editing...) is not remembered.</summary>
    public bool TryBegin(bool blocked, bool hasFrame)
    {
        if (blocked) return false;
        IsWaiting = !hasFrame;
        return hasFrame;
    }

    /// <summary>Call when a frame is shown: true exactly once if a start was waiting for it.</summary>
    public bool TakeOnFrame()
    {
        if (!IsWaiting) return false;
        IsWaiting = false;
        return true;
    }

    public void Cancel() => IsWaiting = false;
}

internal static class InputHaltPolicy
{
    /// <summary>
    /// The lens looks unchanged when input stops for good, so say it and offer one click to go on.
    /// A pause that resumes by itself and modes where input is off on purpose stay silent.
    /// </summary>
    public static bool ShouldShow(bool sessionStarted, bool startPending, bool otherMode, RelayStatus? status) =>
        sessionStarted && !startPending && !otherMode
        && status is { IsRelaying: false } && (!status.InputRequested || status.RetryingConnection);
}
