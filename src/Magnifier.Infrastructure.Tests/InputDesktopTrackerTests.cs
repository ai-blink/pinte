using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.Infrastructure.Tests;

[TestClass]
public sealed class InputDesktopTrackerTests
{
    [TestMethod]
    public void SecureDesktop_ReportsLossAndReturnExactlyOnce()
    {
        var tracker = new InputDesktopTracker();
        Assert.AreEqual(InputDesktopTracker.Change.None, tracker.Observe(true));
        Assert.AreEqual(InputDesktopTracker.Change.Lost, tracker.Observe(false));
        Assert.AreEqual(InputDesktopTracker.Change.None, tracker.Observe(false), "50ms마다 다시 멈추면 안 된다.");
        Assert.IsTrue(tracker.IsLost);
        Assert.AreEqual(InputDesktopTracker.Change.Returned, tracker.Observe(true));
        Assert.AreEqual(InputDesktopTracker.Change.None, tracker.Observe(true));
        Assert.IsFalse(tracker.IsLost);
    }

    [TestMethod]
    public void ReleaseMissedOnSecureDesktop_NoLongerSwallowsLaterClicks()
    {
        // Right Down was seen, its Up happened on the UAC desktop.
        var buttons = 0;
        WindowsLivePointerRelay.ObserveMouseButtons(0x204, 0, 0, 0, ref buttons);
        var draining = true;
        WindowsLivePointerRelay.ObserveMouseButtons(0x201, 0, 0, 0, ref buttons);
        WindowsLivePointerRelay.ObserveMouseButtons(0x202, 0, 0, 0, ref buttons);
        Assert.AreNotEqual(0, buttons, "왼쪽을 새로 눌렀다 떼도 놓친 오른쪽 해제는 채워지지 않는다.");

        const int osButtons = 0;
        draining = InputDesktopTracker.KeepsDraining(draining, osButtons);
        Assert.IsFalse(draining);
    }

    [TestMethod]
    public void ButtonStillHeldAfterReturn_KeepsDrainingUntilItsRealRelease() =>
        Assert.IsTrue(InputDesktopTracker.KeepsDraining(draining: true, osButtons: 1));
}
