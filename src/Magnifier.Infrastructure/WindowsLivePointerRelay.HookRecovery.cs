using System.ComponentModel;
using System.Runtime.InteropServices;
using Magnifier.Core;

namespace Magnifier.Infrastructure;

public sealed partial class WindowsLivePointerRelay
{
    private static int ReadOtherButtons() => ((GetAsyncKeyState(2) & 0x8000) != 0 ? 1 : 0)
        | ((GetAsyncKeyState(4) & 0x8000) != 0 ? 2 : 0)
        | ((GetAsyncKeyState(5) & 0x8000) != 0 ? 4 : 0)
        | ((GetAsyncKeyState(6) & 0x8000) != 0 ? 8 : 0);

    // Hook-side layout: left 1, right 2, middle 4, X1 8, X2 16.
    private static int ReadAllButtons() => ((GetAsyncKeyState(1) & 0x8000) != 0 ? 1 : 0) | (ReadOtherButtons() << 1);

    // Without a lens session this process must not sit in every other program's mouse path.
    // A press we already swallowed still needs its Up, so the hooks outlive a stop until then.
    internal static bool NeedsHooks(bool requested, bool relayOwnsInput) => requested || relayOwnsInput;

    private bool RelayOwnsInput => _relaying || _intercepting || _draining || _state.IsPressed;

    private bool TryInstallHooks(out string failure, out int error)
    {
        failure = string.Empty;
        if (!InstallHook(out error))
            failure = $"마우스 입력 훅 설치 실패 (Win32 {error})";
        else if (!InstallKeyboardHook(out error))
            failure = $"Esc 입력 훅 설치 실패 (Win32 {error})";
        if (failure.Length != 0)
        {
            RemoveHooks();
            SynchronizeObservedButtons(ReadAllButtons());
            return false;
        }

        _hookLiveness.NoteReinstalled(Environment.TickCount64);
        _hookLossRecovery.Reset();
        SynchronizeObservedButtons(ReadAllButtons());
        return true;
    }

    private void RemoveHooks()
    {
        if (_keyboardHook != 0) UnhookWindowsHookEx(_keyboardHook);
        if (_hook != 0) UnhookWindowsHookEx(_hook);
        _keyboardHook = 0;
        _hook = 0;
    }

    // Runs from the 50ms timer only, never inside a hook callback or in front of a queued command.
    private void RemoveUnneededHooks()
    {
        if (_hook == 0 || NeedsHooks(_state.IsRequested, RelayOwnsInput || _state.IsWaitingForRelease)) return;
        RemoveHooks();
        SynchronizeObservedButtons(0); // Nothing observes a release from here on; install re-reads it.
    }

    private bool InstallHook(out int error)
    {
        if (_hook != 0) { UnhookWindowsHookEx(_hook); _hook = 0; }
        _hook = SetWindowsHookEx(14, _mouseProc, GetModuleHandle(null), 0);
        error = _hook == 0 ? Marshal.GetLastWin32Error() : 0;
        return _hook != 0;
    }

    private void CheckHookLiveness()
    {
        var buttons = ReadAllButtons();
        var now = Environment.TickCount64;
        // While waiting to retry, no trusted hook can deliver the Up of an old swallowed press.
        if (_hookRecoveryExhausted && _draining) SynchronizeObservedButtons(buttons);
        var relayOwnsInput = RelayOwnsInput;
        if (_hookRecoveryExhausted)
        {
            if (!_state.IsRequested || relayOwnsInput || buttons != 0 || !_hookRecovery.TryAcquireSlowRetry(now)) return;
            _hookRecoveryExhausted = false;
            RequestHookWorkerReplacement(_hookLiveness.Strikes, buttons);
            return;
        }
        if (_hook == 0 || !GetCursorPos(out var cursor)) return;
        var pending = _hookLossRecovery.Decide(HookLivenessMonitor.Action.None, relayOwnsInput, buttons);
        if (pending != HookLossRecoveryState.Action.None)
        {
            ApplyHookRecoveryAction(pending, now, buttons);
            return;
        }

        var action = _hookLiveness.Sample(now, cursor.X, cursor.Y, buttons);
        if (action == HookLivenessMonitor.Action.None) return;

        if (action == HookLivenessMonitor.Action.Probe)
        {
            // A current OS button state is authoritative even when a dead hook left the cached
            // callback state stale. Never inject a probe into a held physical press.
            if (relayOwnsInput || buttons != 0) return;
            // A tagged move to the current position is invisible and presses nothing, yet a live
            // hook echoes it back as activity, which clears the suspicion before any reinstall.
            try { _output.MoveTo(new ScreenPoint(cursor.X, cursor.Y)); } catch { }
            return;
        }

        // The self-probe never echoed: the hook is confirmed dropped. A held press waits for its
        // real OS release; a relayed press then receives exactly one synthetic Up before stopping.
        var recovery = _hookLossRecovery.Decide(action, relayOwnsInput, buttons);
        RecordHookLoss("입력 훅 응답 없음 확인", buttons, recovery.ToString());
        ApplyHookRecoveryAction(recovery, now, buttons);
    }

    private void ApplyHookRecoveryAction(HookLossRecoveryState.Action action, long now, int buttons)
    {
        switch (action)
        {
            case HookLossRecoveryState.Action.WaitForPhysicalRelease:
                Publish("입력 훅 응답 없음 · 버튼 해제 대기", RelayMessage.HookWaitingForRelease);
                return;
            case HookLossRecoveryState.Action.StopAfterPhysicalRelease:
                // The relayed press gets its one synthetic Up here. The request survives, so a
                // working hook resumes it; a refused Up still cancels the request in Pause.
                SynchronizeObservedButtons(buttons);
                StopInternal("입력 훅 응답 없음 · 버튼 해제 후 다시 연결", RelayMessage.HookReconnecting, resume: true, failed: true);
                break;
            case HookLossRecoveryState.Action.Reinstall:
                break;
            default:
                return;
        }

        var strikes = _hookLiveness.Strikes;
        // A short continuous outage may retry quickly. Once that budget is exhausted, pause visibly
        // and retry only once per slow interval; the user can also retry at once from the lens.
        if (!_hookRecovery.TryAcquire(now))
        {
            _hookRecoveryExhausted = true;
            RecordRecoveryExhausted(buttons);
            StopInternal("입력 훅이 계속 끊겨 조작을 멈췄습니다 · 30초마다 다시 연결합니다", RelayMessage.HookRetrying, resume: true, failed: true);
            return;
        }
        // Windows binds a low-level hook to this message thread. The log showed a non-zero
        // SetWindowsHookEx result followed by another silent callback stream, so replacing only
        // the handle here is not recovery. Exit this worker and let its finally create a fresh
        // STA message thread after all old handles have been unhooked.
        RequestHookWorkerReplacement(strikes, buttons);
    }

    private bool PrepareNewInputSession()
    {
        _hookRecovery.Reset();
        _hookLossRecovery.Reset();
        if (_hook != 0) return true;
        if (TryInstallHooks(out var failure, out var error)) return true;
        Publish(new Notice($"{failure} · 조작 중지", RelayMessage.HookInstallFailed, ErrorCode: error));
        return false;
    }

    private Task? RequestHookWorkerReplacement(int strikes, int buttons)
    {
        lock (_workerGate)
        {
            if (_disposed) return null;
            if (_workerLifecycle.ReplacementPending) return _replacementReady?.Task;
            if (!_workerLifecycle.TryBeginReplacement()) return null;
            _replacementReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _ready = _replacementReady;
            _threadId = 0;
        }
        RecordHookWorkerRestart("입력 훅 응답 없음 · 새 메시지 스레드 요청", strikes, buttons);
        Publish("입력 훅 응답 없음 · 새 입력 스레드로 복구합니다", RelayMessage.HookRecovering);
        PostQuitMessage(0);
        return _replacementReady.Task;
    }

    // Call only where hook events may have been missed; see InputDesktopTracker.KeepsDraining.
    private void SynchronizeObservedButtons(int buttons)
    {
        _hookButtons = buttons;
        _draining = InputDesktopTracker.KeepsDraining(_draining, buttons);
        _leftHeld = (buttons & 1) != 0;
        _otherButtonsHeld = buttons >> 1;
        _state.ObservePhysicalButton(_leftHeld || OtherHeld);
    }
}
