using Magnifier.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.Core.Tests;

[TestClass]
public sealed class LensPlacementTests
{
    private static ScreenRegion Preferred(ScreenRegion work) => new(work.X + work.Width / 3,
        work.Y + work.Height / 3, Math.Min(800, work.Width * 2 / 3), Math.Min(640, work.Height - 60));

    [TestMethod]
    public void Opening_KeepsThePreferredPlaceWhenItDoesNotTouchTheSource()
    {
        var work = new ScreenRegion(0, 0, 1920, 1040);
        Assert.AreEqual(Preferred(work), LensPlacement.Opening(work, new(0, 0, 400, 300), Preferred(work), 640, 360));
    }

    [DataTestMethod]
    [DataRow(0, 0, 2560, 1400, 800, 430, 960, 540)] // 가운데 원본, 좌우에 최소 폭 이상 여유
    [DataRow(0, 0, 1920, 1040, 40, 200, 960, 540)] // 왼쪽 원본
    [DataRow(0, 0, 1920, 1040, 900, 200, 960, 540)] // 오른쪽 원본
    [DataRow(-1080, -400, 1080, 1880, -1020, -300, 960, 540)] // 세로 모니터·음수 좌표
    public void Opening_PutsTheLensBesideTheSourceWhenThereIsRoom(
        int wx, int wy, int ww, int wh, int sx, int sy, int sw, int sh)
    {
        var work = new ScreenRegion(wx, wy, ww, wh);
        var source = new ScreenRegion(sx, sy, sw, sh);
        Assert.IsNotNull(LensPlacement.Overlap(source, Preferred(work)), "이 경우는 옛 자리에서 겹쳐야 한다.");

        var lens = LensPlacement.Opening(work, source, Preferred(work), 640, 360);

        Assert.IsNull(LensPlacement.Overlap(source, lens), $"렌즈 {lens}가 원본을 가린다.");
        Assert.IsTrue(lens.Width >= 640 && lens.Height >= 360);
        Assert.AreEqual(lens, LensPlacement.Overlap(work, lens), "렌즈가 작업 영역을 벗어났다.");
    }

    [DataTestMethod]
    [DataRow(1920, 1040, 480, 250, 800, 640)]
    [DataRow(1024, 720, 32, 90, 640, 360)] // 시험용 가상 PC 화면: 절반 넘게 가리므로 최소 크기로 줄인다.
    public void Opening_WithoutRoomStaysInsideTheWorkAreaAndCoversLessThanBefore(
        int ww, int wh, int sx, int sy, int expectedWidth, int expectedHeight)
    {
        var work = new ScreenRegion(0, 0, ww, wh);
        var source = new ScreenRegion(sx, sy, 960, 540);
        var preferred = Preferred(work);

        var lens = LensPlacement.Opening(work, source, preferred, 640, 360);

        Assert.AreEqual((expectedWidth, expectedHeight), (lens.Width, lens.Height));
        Assert.AreEqual(lens, LensPlacement.Overlap(work, lens), "렌즈가 작업 영역을 벗어났다.");
        Assert.IsTrue(Area(LensPlacement.Overlap(source, lens)) < Area(LensPlacement.Overlap(source, preferred)));
    }

    [TestMethod]
    public void Opening_UsesTheMinimumSizeOnHighDpiScreens()
    {
        // 150% 화면의 최소 폭 960px는 원하는 폭 800px보다 크다.
        var work = new ScreenRegion(0, 0, 1920, 1000);
        var source = new ScreenRegion(20, 300, 900, 540);

        var lens = LensPlacement.Opening(work, source, Preferred(work), 960, 540);

        Assert.AreEqual(960, lens.Width);
        Assert.IsNull(LensPlacement.Overlap(source, lens));
    }

    [TestMethod]
    public void Overlap_IgnoresTouchingEdges()
    {
        var source = new ScreenRegion(100, 100, 200, 100);
        Assert.IsNull(LensPlacement.Overlap(source, new(300, 100, 50, 50)));
        Assert.AreEqual(new ScreenRegion(299, 150, 1, 50), LensPlacement.Overlap(source, new(299, 150, 50, 90)));
        Assert.AreEqual(new ScreenRegion(100, 100, 250, 100), LensPlacement.Union(source, new(300, 100, 50, 50)));
    }

    private static long Area(ScreenRegion? region) => region is { } r ? (long)r.Width * r.Height : 0;
}
