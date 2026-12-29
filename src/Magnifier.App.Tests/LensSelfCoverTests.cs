using System.Windows;
using System.Windows.Controls;
using Magnifier.App.Localization;
using Magnifier.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.App.Tests;

[TestClass]
public sealed class LensSelfCoverTests
{
    private static readonly ScreenRegion Source = new(100, 100, 400, 300);

    [TestMethod]
    public Task OverlappingLens_IsCoveredInsteadOfMirrored() => RunWithLensAt(new(300, 250, 640, 480), host =>
    {
        host.Lens.UpdateCapture(Frame(), true);

        var cover = Cover(host);
        var scale = Image(host).Width / Source.Width;
        Assert.AreEqual(Visibility.Visible, cover.Visibility);
        Assert.AreEqual(200 * scale, cover.Margin.Left, 0.01);
        Assert.AreEqual(150 * scale, cover.Margin.Top, 0.01);
        Assert.AreEqual(200 * scale, cover.Width, 0.01);
        Assert.AreEqual(150 * scale, cover.Height, 0.01);
        Assert.IsFalse(cover.IsHitTestVisible, "가림막이 렌즈의 클릭을 가로채면 안 된다.");
        Assert.AreEqual(1, host.Relay.FrameCount, "겹쳐도 새 화면으로 인정해 입력을 계속한다.");
        Assert.AreEqual(0, host.Capture.ExclusionCount, "녹화·공유 설정을 몰래 바꾸지 않는다.");
    });

    [TestMethod]
    public Task SeparateLens_ShowsTheWholeSource() => RunWithLensAt(new(500, 100, 640, 480), host =>
    {
        host.Lens.UpdateCapture(Frame(), true);
        Assert.AreEqual(Visibility.Collapsed, Cover(host).Visibility);
    });

    [TestMethod]
    public Task HiddenFromCapture_ShowsTheWholeSourceEvenWhenOverlapping() => RunWithLensAt(new(300, 250, 640, 480), host =>
    {
        host.Lens.SetCaptureExclusion(true);
        host.Lens.UpdateCapture(Frame(), true);
        Assert.AreEqual(Visibility.Collapsed, Cover(host).Visibility);

        host.Lens.SetCaptureExclusion(false);
        host.Lens.UpdateCapture(Frame(), true);
        Assert.AreEqual(Visibility.Visible, Cover(host).Visibility);
    });

    [TestMethod]
    public Task FailedCaptureExclusion_StillCoversTheLens() => RunWithLensAt(new(300, 250, 640, 480), host =>
    {
        host.Capture.ExclusionFailure = new InvalidOperationException("적용 실패");
        host.Lens.SetCaptureExclusion(true);
        host.Lens.UpdateCapture(Frame(), true);
        Assert.AreEqual(Visibility.Visible, Cover(host).Visibility);
    });

    [TestMethod]
    public Task MovedLens_CoversThePreviousPlaceForOneMoreFrame() => RunWithLensAt(new(300, 250, 640, 480), host =>
    {
        host.Lens.UpdateCapture(Frame(), true);
        host.Windows.PlaceWindow(1, new(520, 250, 640, 480));
        host.Lens.UpdateCapture(Frame(), true);
        Assert.AreEqual(Visibility.Visible, Cover(host).Visibility);
        host.Lens.UpdateCapture(Frame(), true);
        Assert.AreEqual(Visibility.Collapsed, Cover(host).Visibility);
    });

    [TestMethod]
    public Task ZoomChange_KeepsTheCoverOnTheSamePartOfTheSource() => RunWithLensAt(new(300, 250, 640, 480), host =>
    {
        host.Lens.UpdateCapture(Frame(), true);
        host.Lens.SetZoom(3);
        var scale = Image(host).Width / Source.Width;
        Assert.AreEqual(200 * scale, Cover(host).Margin.Left, 0.01);
        Assert.AreEqual(200 * scale, Cover(host).Width, 0.01);
    });

    [TestMethod]
    public Task CaptureFailure_RemovesTheCoverWithTheImage() => StaTest.Run(async () =>
    {
        using var host = await HostWithLensAt(new(300, 250, 640, 480));
        host.Lens.UpdateCapture(Frame(), true);
        await host.Lens.ShowCaptureFailureAsync(Source, "일시적인 캡처 오류");
        Assert.AreEqual(Visibility.Collapsed, Cover(host).Visibility);
    });

    [TestMethod]
    public void Explanation_QuotesTheSettingByItsRealName()
    {
        foreach (var language in new[] { AppLanguage.Ko, AppLanguage.En, AppLanguage.ZhHans, AppLanguage.Ja })
            StringAssert.Contains(Strings.Get(language, "Lens_SelfCover"), Strings.Get(language, "Capture_CheckboxLabel"));
    }

    private static Task RunWithLensAt(ScreenRegion lens, Action<HiddenWindows> test) => StaTest.Run(async () =>
    {
        using var host = await HostWithLensAt(lens);
        test(host);
    });

    private static async Task<HiddenWindows> HostWithLensAt(ScreenRegion lens)
    {
        var host = new HiddenWindows();
        await host.Lens.SetSourceAsync(Source, 0);
        // 창을 띄우지 않고 창 번호만 채운다. 위치는 시험용 대역이 답한다.
        typeof(SelectionPreviewWindow).GetProperty(nameof(SelectionPreviewWindow.WindowHandle))!.SetValue(host.Lens, (nint)1);
        host.Windows.PlaceWindow(1, lens);
        return host;
    }

    private static CapturedFrame Frame() => new(Source, new byte[Source.Width * Source.Height * 4]);
    private static Border Cover(HiddenWindows host) => (Border)host.Lens.FindName("SelfCover");
    private static Image Image(HiddenWindows host) => (Image)host.Lens.FindName("CapturedImage");
}
