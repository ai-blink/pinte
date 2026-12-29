using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Magnifier.App.Localization;
using Magnifier.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.App.Tests;

[TestClass]
public sealed class LensResizeTests
{
    [TestMethod]
    public Task ResizeControls_KeepTheLensContentAreaUsableAtMinimumSize() => StaTest.Run(() =>
    {
        using var host = new HiddenWindows();
        var lens = host.Lens;
        var outerBorder = (Border)lens.FindName("OuterBorder");

        lens.SetResizeControlsVisible(true);

        Assert.AreEqual(new Thickness(12, 12, 12, 54), outerBorder.Margin);
        Assert.AreEqual(664d, lens.MinWidth);
        Assert.AreEqual(426d, lens.MinHeight);
        var resizeLayer = lens.FindName("ResizeLayer") as Grid;
        Assert.IsNotNull(resizeLayer);
        var controls = resizeLayer.Children.OfType<Thumb>().ToArray();
        Assert.AreEqual(12d, controls.Single(thumb => (string)thumb.Tag == "NW").Width);
        Assert.AreEqual(12d, controls.Single(thumb => (string)thumb.Tag == "S").Height);
        // 변 손잡이는 모서리 사이 변 전체를 덮는다.
        var north = controls.Single(thumb => (string)thumb.Tag == "N");
        Assert.IsTrue(double.IsNaN(north.Width));
        Assert.AreEqual(HorizontalAlignment.Stretch, north.HorizontalAlignment);
        var east = controls.Single(thumb => (string)thumb.Tag == "E");
        Assert.IsTrue(double.IsNaN(east.Height));
        Assert.AreEqual(VerticalAlignment.Stretch, east.VerticalAlignment);
        // 완료 버튼은 렌즈 콘텐츠 아래 띠 안에 있어 콘텐츠를 가리지 않는다.
        var done = (Button)lens.FindName("ResizeDoneButton");
        Assert.IsTrue(done.Margin.Bottom + done.Height <= outerBorder.Margin.Bottom);
        Assert.IsTrue(done.Margin.Bottom >= 12d);

        lens.SetResizeControlsVisible(false);

        Assert.AreEqual(new Thickness(8), outerBorder.Margin);
        Assert.AreEqual(640d, lens.MinWidth);
        Assert.AreEqual(360d, lens.MinHeight);
        Assert.AreEqual(8, controls.Length);
        // 조절 모드가 꺼지면 가장자리 판정 영역이 없어 크기 조절 커서도 뜨지 않는다.
        Assert.IsTrue(controls.All(thumb => thumb.Visibility == Visibility.Collapsed));
        return Task.CompletedTask;
    });

    [DataTestMethod]
    [DataRow(AppLanguage.Ko, 880d)]
    // English labels are longer: below this lens width the app already switches to the short labels.
    [DataRow(AppLanguage.En, 940d)]
    public Task NormalToolbar_FitsOneLineAtTypicalLensWidth(AppLanguage language, double lensWidth) => StaTest.Run(() =>
    {
        using var host = new HiddenWindows(language);
        var lens = host.Lens;
        lens.SetDisplayMode(LensDisplayMode.Normal);
        var toolbar = (WrapPanel)lens.FindName("NormalToolbar");

        // 렌즈 폭(한국어 880 DIP = 160% 화면의 1409 px)에서 테두리·툴바 여백 42 DIP를 뺀 폭 안에 들어간다.
        var wide = MeasureOneLine(toolbar);
        Assert.IsTrue(wide <= lensWidth - 42d, $"{language} 일반 툴바 긴 표기 한 줄 폭 {wide:0.0} DIP");

        // 최소 렌즈 폭 640 DIP에서는 짧은 표기로 바꿔 598 DIP 안에 들어간다.
        typeof(SelectionPreviewWindow).GetMethod("SetNormalToolbarNarrow",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(lens, [true, false]);
        var narrow = MeasureOneLine(toolbar);
        Assert.IsTrue(narrow <= lens.MinWidth - 42d, $"{language} 일반 툴바 짧은 표기 한 줄 폭 {narrow:0.0} DIP");
        Assert.AreEqual(Visibility.Collapsed, ((Slider)lens.FindName("FineZoomSlider")).Visibility);
        return Task.CompletedTask;
    });

    private static double MeasureOneLine(Panel toolbar)
    {
        var width = 0d;
        // 표기가 바뀐 버튼의 내부 ContentPresenter까지 다시 재도록 레이아웃을 먼저 갱신한다.
        toolbar.UpdateLayout();
        foreach (FrameworkElement child in toolbar.Children)
        {
            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            width += child.DesiredSize.Width;
        }
        return width;
    }

    [TestMethod]
    public Task CompactToolbar_ContainsTheLensHideToggleAtMinimumWidth() => StaTest.Run(() =>
    {
        using var host = new HiddenWindows();
        var lens = host.Lens;

        lens.SetDisplayMode(LensDisplayMode.Compact);

        var hide = (Button)lens.FindName("CompactHideLensButton");
        var returnButton = (Button)lens.FindName("CompactReturnButton");
        Assert.AreEqual("숨김", hide.Content);
        Assert.AreEqual(44d, returnButton.MinWidth);
        Assert.IsTrue(lens.MinWidth >= 440d);
        return Task.CompletedTask;
    });

    [DataTestMethod]
    [DataRow(LensDisplayMode.Normal, ToolbarPlacement.Top, 1)]
    [DataRow(LensDisplayMode.Normal, ToolbarPlacement.Bottom, 4)]
    [DataRow(LensDisplayMode.Compact, ToolbarPlacement.Top, 1)]
    [DataRow(LensDisplayMode.Compact, ToolbarPlacement.Bottom, 4)]
    public Task SharedToolbarPlacement_PreservesSourceZoomAndOuterRect(
        LensDisplayMode mode, ToolbarPlacement placement, int row) => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        var lens = host.Lens;
        var source = new ScreenRegion(-900, -200, 321, 181);
        await lens.SetSourceAsync(source, 0);
        lens.SetZoom(2.5);
        lens.Left = -700;
        lens.Top = 30;
        lens.Width = 800;
        lens.Height = 640;
        var toolbar = (FrameworkElement)lens.FindName("Toolbar");

        lens.SetDisplayMode(mode);
        lens.SetToolbarPlacement(placement);

        Assert.AreSame(toolbar, lens.FindName("Toolbar"));
        Assert.AreEqual(row, Grid.GetRow(toolbar));
        Assert.AreEqual(source, lens.CurrentRegion);
        Assert.AreEqual(2.5, lens.Zoom);
        Assert.AreEqual(-700d, lens.Left);
        Assert.AreEqual(30d, lens.Top);
        Assert.AreEqual(800d, lens.Width);
        Assert.AreEqual(640d, lens.Height);
        Assert.AreEqual((nint)0, lens.WindowHandle);
        Assert.AreEqual(0, host.Pointer.CallCount);
    });

    [TestMethod]
    public Task FineZoomControls_NormalizeTenthsAndCommitDirectInput() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        var lens = host.Lens;
        await lens.SetSourceAsync(new ScreenRegion(20, 30, 80, 60), 0);

        lens.SetZoom(2.26);

        var slider = (Slider)lens.FindName("FineZoomSlider");
        var text = (TextBox)lens.FindName("FineZoomText");
        Assert.AreEqual(2.3, lens.Zoom, 0.001);
        Assert.AreEqual(2.3, slider.Value, 0.001);
        Assert.AreEqual("2.3", text.Text);

        text.Text = "3.4×";
        await PrivateAccess.CallAsync(lens, "CommitFineZoomTextAsync");

        Assert.AreEqual(3.4, lens.Zoom, 0.001);
        Assert.AreEqual(3.4, slider.Value, 0.001);
        Assert.AreEqual("3.4", text.Text);
        CollectionAssert.Contains(host.Relay.Calls, "pause");
    });

    [TestMethod]
    public Task CompactZoomText_AcceptsManualTenths() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        var lens = host.Lens;
        await lens.SetSourceAsync(new ScreenRegion(20, 30, 80, 60), 0);
        lens.SetDisplayMode(LensDisplayMode.Compact);
        var text = (TextBox)lens.FindName("CompactZoomText");

        text.Text = "1.7";
        await PrivateAccess.CallAsync(lens, "CommitZoomTextAsync", text);

        Assert.AreEqual(1.7, lens.Zoom, 0.001);
        Assert.AreEqual("1.7", text.Text);
        Assert.IsTrue(text.IsEnabled);
    });

    [TestMethod]
    public Task ExternalResume_WhileHandToolActive_KeepsRelaySuspended() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        await host.Lens.SetInputSuspendedAsync(true, "모달 시작");
        await PrivateAccess.CallAsync(host.Lens, "SetPanModeAsync", true);

        await host.Lens.SetInputSuspendedAsync(false, "모달 종료");

        Assert.IsTrue(host.Relay.Suspensions[^1]);
        await host.Lens.EndPanModeAsync();
        Assert.IsFalse(host.Relay.Suspensions[^1]);
        Assert.AreEqual(0, host.Relay.StartCount);
        Assert.AreEqual(0, host.Pointer.CallCount);
    });

    [TestMethod]
    public Task HandToolExit_DuringSourceEditing_KeepsExternalSuspension() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        await PrivateAccess.CallAsync(host.Lens, "SetPanModeAsync", true);
        await host.Lens.SetInputSuspendedAsync(true, "영역 편집 시작");

        await host.Lens.EndPanModeAsync();

        Assert.IsTrue(host.Relay.Suspensions[^1]);
        await host.Lens.SetInputSuspendedAsync(false, "영역 편집 완료");
        Assert.IsFalse(host.Relay.Suspensions[^1]);
        Assert.AreEqual(0, host.Relay.StartCount);
    });

    [TestMethod]
    public Task ResizeEnd_DuringExternalSuspension_CannotResumeRelay() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        PrivateAccess.Set(host.Lens, "_isResizing", true);
        await PrivateAccess.CallAsync(host.Lens, "ApplyInputSuspensionAsync", "렌즈 크기 조절 시작");
        Assert.IsTrue(host.Relay.Suspensions[^1]);
        await host.Lens.SetInputSuspendedAsync(true, "영역 편집 보류");

        PrivateAccess.Set(host.Lens, "_isResizing", false);
        await PrivateAccess.CallAsync(host.Lens, "ApplyInputSuspensionAsync", "렌즈 크기 조절 종료");

        Assert.IsTrue(host.Relay.Suspensions[^1]);
        await host.Lens.SetInputSuspendedAsync(false, "영역 편집 종료");
        Assert.IsFalse(host.Relay.Suspensions[^1]);
        Assert.AreEqual(0, host.Relay.StartCount);
        Assert.AreEqual(0, host.Pointer.CallCount);
    });

    [TestMethod]
    public Task ExternalResume_DuringResize_KeepsRelaySuspended() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        await host.Lens.SetInputSuspendedAsync(true, "외부 보류 시작");
        PrivateAccess.Set(host.Lens, "_isResizing", true);

        await host.Lens.SetInputSuspendedAsync(false, "외부 보류 종료");

        Assert.IsTrue(host.Relay.Suspensions[^1]);
        PrivateAccess.Set(host.Lens, "_isResizing", false);
        await PrivateAccess.CallAsync(host.Lens, "ApplyInputSuspensionAsync", "렌즈 크기 조절 종료");
        Assert.IsFalse(host.Relay.Suspensions[^1]);
        Assert.AreEqual(0, host.Relay.StartCount);
    });

    [TestMethod]
    public Task AfterStop_NewFrameAndHandToolExit_DoNotIssueAnotherStart() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        var source = new ScreenRegion(10, 20, 80, 60);
        await host.Lens.SetSourceAsync(source, 0);
        await PrivateAccess.CallAsync(host.Lens, "SetPanModeAsync", true);
        PrivateAccess.Set(host.Lens, "_isResizing", true);
        PrivateAccess.Set(host.Lens, "_isMoving", true);
        await host.Lens.StopAsync("명시적 중지");

        await host.Lens.EndPanModeAsync();
        host.Lens.UpdateCapture(new CapturedFrame(source, new byte[80 * 60 * 4]), true);

        Assert.AreEqual(1, host.Relay.StopCount);
        Assert.AreEqual(1, host.Relay.FrameCount);
        Assert.AreEqual(0, host.Relay.StartCount);
        Assert.IsFalse(PrivateAccess.Get<bool>(host.Lens, "_handToolEnabled"));
        Assert.IsFalse(PrivateAccess.Get<bool>(host.Lens, "_isResizing"));
        Assert.IsFalse(PrivateAccess.Get<bool>(host.Lens, "_isMoving"));
        Assert.IsFalse(host.Relay.Suspensions[^1], "내부 보류 해제는 새 입력 요청을 만들지 않는다.");
        Assert.AreEqual(0, host.Pointer.CallCount);
    });

    [TestMethod]
    public Task AfterInputFailure_NewFrameAndExternalResume_DoNotIssueAnotherStart() => StaTest.Run(async () =>
    {
        using var host = new HiddenWindows();
        var source = new ScreenRegion(10, 20, 80, 60);
        await host.Lens.SetSourceAsync(source, 0);
        PrivateAccess.Set(host.Lens, "_relayStatus",
            new RelayStatus(false, false, false, false, default, "입력 실패", InputRequested: false));
        await host.Lens.SetInputSuspendedAsync(true, "영역 편집");

        await host.Lens.SetInputSuspendedAsync(false, "편집 종료");
        host.Lens.UpdateCapture(new CapturedFrame(source, new byte[80 * 60 * 4]), true);

        Assert.AreEqual(1, host.Relay.FrameCount);
        Assert.AreEqual(0, host.Relay.StartCount);
        Assert.AreEqual(0, host.Pointer.CallCount);
    });
}
