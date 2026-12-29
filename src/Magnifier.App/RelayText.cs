using Magnifier.App.Localization;
using Magnifier.Core;

namespace Magnifier.App;

/// <summary>Turns relay codes into the current UI language. RelayStatus.Message is log text only.</summary>
internal static class RelayText
{
    public static string Format(RelayStatus status)
    {
        // Code None = a reason this App already localized, or a relay that reports no code.
        var text = status.Code == RelayMessage.None ? status.Detail ?? status.Message : Loc.Instance[$"Relay_{status.Code}"];
        if (status.Fault != RelayMessage.None) text += $": {Loc.Instance[$"Relay_{status.Fault}"]}";
        else if (status.Code != RelayMessage.None && status.Detail is { } detail) text += $": {detail}";
        if (status.ErrorCode is { } error) text += $" (Win32 {error})";
        return status.ReleaseRetryNeeded ? $"{text} · {Loc.Instance["Relay_ReleaseRetryNeeded"]}" : text;
    }

    public static string Describe(Exception exception)
    {
        var fault = RelayFault.Of(exception);
        // An untagged Windows error already carries a message in the system language.
        if (fault is RelayMessage.None or RelayMessage.FaultWindows) return exception.Message;
        var text = Loc.Instance[$"Relay_{fault}"];
        return RelayFault.ErrorCodeOf(exception) is { } error ? $"{text} (Win32 {error})" : text;
    }
}
