using System.Windows;
using System.Windows.Controls;
using Magnifier.App.Localization;
using Magnifier.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.App.Tests;

[TestClass]
public sealed class LensInputPolicyTests
{
    private static readonly RelayStatus Halted = new(false, false, false, false, default, "Esc", InputRequested: false, Code: RelayMessage.EscapePressed);
    private static readonly RelayStatus Paused = Halted with { InputRequested = true, Code = RelayMessage.FrameWaiting };

    [TestMethod]
    public void StartWithoutAFrame_IsIssuedOnceWhenTheFirstFrameArrives()
    {
        var pending = new PendingInputStart();
        Assert.IsFalse(pending.TryBegin(blocked: false, hasFrame: false));
        Assert.IsTrue(pending.IsWaiting);
        Assert.IsTrue(pending.TakeOnFrame());
        Assert.IsTrue(pending.TryBegin(blocked: false, hasFrame: true));
        Assert.IsFalse(pending.TakeOnFrame(), "다음 화면마다 다시 시작하지 않는다.");
    }

    [TestMethod]
    public void StopOrBlockedLens_LeavesNoDelayedStart()
    {
        var pending = new PendingInputStart();
        pending.TryBegin(blocked: false, hasFrame: false);
        pending.Cancel();
        Assert.IsFalse(pending.TakeOnFrame());
        Assert.IsFalse(pending.TryBegin(blocked: true, hasFrame: false));
        Assert.IsFalse(pending.TakeOnFrame());
    }

    [TestMethod]
    public void HaltNotice_ShowsOnlyWhenInputWillNotComeBackByItself()
    {
        Assert.IsTrue(InputHaltPolicy.ShouldShow(true, false, false, Halted));
        Assert.IsTrue(InputHaltPolicy.ShouldShow(true, false, false, Paused with { RetryingConnection = true }));
        Assert.IsFalse(InputHaltPolicy.ShouldShow(true, false, false, Paused), "스스로 재개되는 잠깐 멈춤");
        Assert.IsFalse(InputHaltPolicy.ShouldShow(false, false, false, Halted), "확대를 여는 중");
        Assert.IsFalse(InputHaltPolicy.ShouldShow(true, true, false, Halted), "시작을 기다리는 중");
        Assert.IsFalse(InputHaltPolicy.ShouldShow(true, false, true, Halted), "손 도구·보조 도구·편집 중");
        Assert.IsFalse(InputHaltPolicy.ShouldShow(true, false, false, null));
    }

    [DataTestMethod]
    [DataRow(LensDisplayMode.Normal)]
    [DataRow(LensDisplayMode.Compact)]
    public Task HaltedLens_ShowsReasonAndALargeResumeButtonInBothModes(LensDisplayMode mode) => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows(AppLanguage.En);
        await host.Lens.SetSourceAsync(new ScreenRegion(20, 30, 80, 60), 0);
        host.Lens.SetDisplayMode(mode);
        var panel = (Border)host.Lens.FindName("InputHaltPanel");
        var button = (Button)host.Lens.FindName("ResumeInputButton");
        Assert.AreEqual(Visibility.Collapsed, panel.Visibility);

        PrivateAccess.Set(host.Lens, "_inputSessionStarted", true);
        Apply(host, Halted);
        Assert.AreEqual(Visibility.Visible, panel.Visibility);
        Assert.IsTrue(button.MinHeight >= 44 && button.MinWidth >= 44);
        Assert.AreEqual("Turn input back on", button.Content);
        var reason = (TextBlock)host.Lens.FindName("InputHaltReason");
        Assert.AreEqual("Esc pressed · switched to view only", reason.Text);

        Apply(host, Halted with { Code = RelayMessage.LayoutChanging });
        Assert.AreEqual("Esc pressed · switched to view only", reason.Text, "안내 줄이 만든 배치 변경이 이유를 덮지 않는다.");
        Loc.Instance.SetLanguage(AppLanguage.Ko);
        Assert.AreEqual("Esc를 눌러 보기로 바꿨습니다", reason.Text);

        Apply(host, Halted with { InputRequested = true, IsEnabled = true, Code = RelayMessage.InputOn });
        Assert.AreEqual(Visibility.Collapsed, panel.Visibility);
        Assert.AreEqual(0, host.Pointer.CallCount);
    });

    [DataTestMethod]
    [DataRow(AppLanguage.Ko)]
    [DataRow(AppLanguage.En)]
    [DataRow(AppLanguage.ZhHans)]
    [DataRow(AppLanguage.Ja)]
    public Task HaltNotice_StaysSmallAtTheMinimumLensWidth(AppLanguage language) => StaTest.Run(() =>
    {
        using var host = new HiddenWindows(language);
        host.Lens.SetDisplayMode(LensDisplayMode.Compact);
        PrivateAccess.Set(host.Lens, "_inputSessionStarted", true);
        // The longest reason: repeated hook loss.
        Apply(host, Halted with { InputRequested = true, RetryingConnection = true, Code = RelayMessage.HookRetrying });
        var panel = (Border)host.Lens.FindName("InputHaltPanel");
        panel.Measure(new Size(host.Lens.MinWidth - 18, double.PositiveInfinity)); // Outer margin and border.
        var button = (Button)host.Lens.FindName("ResumeInputButton");
        Assert.IsTrue(button.DesiredSize.Width <= 200d, $"{language} 단추 폭 {button.DesiredSize.Width:0}");
        Assert.IsTrue(panel.DesiredSize.Height <= 100d, $"{language} 안내 줄 높이 {panel.DesiredSize.Height:0}");
        return Task.CompletedTask;
    });

    [TestMethod]
    public Task ClosingTheLens_DoesNotFlashTheHaltNotice() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        await host.Lens.SetSourceAsync(new ScreenRegion(20, 30, 80, 60), 0);
        PrivateAccess.Set(host.Lens, "_inputSessionStarted", true);
        await host.Lens.StopAsync("원래 화면", closing: true);
        Apply(host, Halted);
        Assert.AreEqual(Visibility.Collapsed, ((Border)host.Lens.FindName("InputHaltPanel")).Visibility);
    });

    [TestMethod]
    public Task ExplicitStop_CancelsAStartThatWaitedForAFrame() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        var source = new ScreenRegion(20, 30, 80, 60);
        await host.Lens.SetSourceAsync(source, 0);
        await host.Lens.ShowCaptureFailureAsync(source, "일시적인 캡처 오류");
        var pending = PrivateAccess.Get<PendingInputStart>(host.Lens, "_pendingStart");
        pending.TryBegin(blocked: false, hasFrame: false);

        await host.Lens.StopAsync("원래 화면");
        host.Lens.UpdateCapture(new CapturedFrame(source, new byte[80 * 60 * 4]), true);

        Assert.IsFalse(pending.IsWaiting);
        Assert.AreEqual(0, host.Relay.StartCount);
    });

    private static void Apply(HiddenWindows host, RelayStatus status)
    {
        host.Relay.Publish(status);
        typeof(SelectionPreviewWindow).GetMethod("ApplyPendingRelayStatus",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(host.Lens, null);
    }
}
