using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.Infrastructure.Tests;

[TestClass]
public sealed class HookLifetimeTests
{
    [TestMethod]
    public void WithoutALensSession_NoHookIsNeeded() =>
        Assert.IsFalse(WindowsLivePointerRelay.NeedsHooks(requested: false, relayOwnsInput: false));

    [TestMethod]
    public void RequestedSessionOrUnfinishedPress_KeepsTheHooks()
    {
        Assert.IsTrue(WindowsLivePointerRelay.NeedsHooks(requested: true, relayOwnsInput: false));
        Assert.IsTrue(WindowsLivePointerRelay.NeedsHooks(requested: false, relayOwnsInput: true),
            "중지한 뒤에도 누르고 있던 버튼의 해제는 훅이 받아야 한다.");
    }

    [TestMethod]
    public void ExhaustedBudget_RetriesSlowlyInsteadOfGivingUp()
    {
        var limiter = new HookRecoveryLimiter(maximumAttempts: 2, quietPeriodMilliseconds: 60_000, slowRetryMilliseconds: 30_000);
        Assert.IsTrue(limiter.TryAcquire(0));
        Assert.IsTrue(limiter.TryAcquire(1_000));
        Assert.IsFalse(limiter.TryAcquire(2_000));

        Assert.IsFalse(limiter.TryAcquireSlowRetry(31_999));
        Assert.IsTrue(limiter.TryAcquireSlowRetry(32_000));
        Assert.IsFalse(limiter.TryAcquireSlowRetry(32_050), "한 간격에 한 번만 다시 시도한다.");
        // The retried hook died again right away: back to waiting, still not abandoned.
        Assert.IsFalse(limiter.TryAcquire(33_000));
        Assert.IsTrue(limiter.TryAcquireSlowRetry(63_000));
        // It then stayed alive for a full quiet period, so the normal budget returns.
        Assert.IsTrue(limiter.TryAcquire(123_000));
        Assert.AreEqual(1, limiter.Attempts);
    }

    [TestMethod]
    public void FailedInstall_StartsTheSlowIntervalFromThatMoment()
    {
        var limiter = new HookRecoveryLimiter(maximumAttempts: 2, quietPeriodMilliseconds: 60_000, slowRetryMilliseconds: 30_000);
        limiter.BeginSlowRetry(5_000);
        Assert.IsFalse(limiter.TryAcquireSlowRetry(5_050));
        Assert.IsFalse(limiter.TryAcquire(6_000), "설치에 실패한 직후 빠른 재시도 예산을 새로 주지 않는다.");
        Assert.IsTrue(limiter.TryAcquireSlowRetry(36_000));
    }
}
