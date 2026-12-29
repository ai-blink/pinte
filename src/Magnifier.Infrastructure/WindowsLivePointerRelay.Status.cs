using Magnifier.Core;

namespace Magnifier.Infrastructure;

public sealed partial class WindowsLivePointerRelay
{
    // Text is Korean diagnostic wording for the log. The App shows its own text for Code and Fault;
    // a reason that came from the App (Code None) is already localized and is passed back as is.
    private readonly record struct Notice(string Text, RelayMessage Code, RelayMessage Fault = RelayMessage.None,
        int? ErrorCode = null, string? FaultText = null, bool ReleaseRetryNeeded = false);

    private Notice _notice = new("보기 · 실제 입력 꺼짐", RelayMessage.ViewOnly);

    private static Notice Failure(string text, RelayMessage code, Exception cause)
    {
        var fault = RelayFault.Of(cause);
        return new($"{text}: {cause.Message}", code, fault, RelayFault.ErrorCodeOf(cause),
            fault == RelayMessage.None ? cause.Message : null);
    }

    private void Publish(string text, RelayMessage code) => Publish(new Notice(text, code));

    private void PublishReadiness()
    {
        if (_state.IsEnabled) Publish("조작 켜짐 · 렌즈 안으로 이동하세요", RelayMessage.InputOn);
        else Publish("버튼 해제와 최신 화면을 기다린 뒤 자동 재개합니다", RelayMessage.WaitingForReleaseAndFrame);
    }

    private void Publish(Notice notice)
    {
        _notice = notice;
        var message = notice.ReleaseRetryNeeded ? $"{notice.Text} · 해제 재시도 필요" : notice.Text;
        StatusChanged?.Invoke(new(_state.IsEnabled, _relaying, _state.IsPressed,
            _state.IsWaitingForRelease || _draining, _logical, message, _state.IsRequested,
            notice.Code, notice.Fault, notice.ErrorCode, notice.Code == RelayMessage.None ? notice.Text : notice.FaultText,
            notice.ReleaseRetryNeeded, _hookRecoveryExhausted && _state.IsRequested));
    }
}
