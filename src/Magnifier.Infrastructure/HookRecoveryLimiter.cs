namespace Magnifier.Infrastructure;

/// <summary>
/// Limits consecutive low-level-hook recoveries without making recovery-free gaps
/// accumulate for the entire process lifetime.
/// </summary>
internal sealed class HookRecoveryLimiter
{
    private readonly int _maximumAttempts;
    private readonly long _quietPeriodMilliseconds;
    private readonly long _slowRetryMilliseconds;
    private long? _lastAttemptAt;

    public HookRecoveryLimiter(int maximumAttempts = 12, long quietPeriodMilliseconds = 60_000,
        long slowRetryMilliseconds = 30_000)
    {
        if (maximumAttempts < 1) throw new ArgumentOutOfRangeException(nameof(maximumAttempts));
        if (quietPeriodMilliseconds < 1) throw new ArgumentOutOfRangeException(nameof(quietPeriodMilliseconds));
        _maximumAttempts = maximumAttempts;
        if (slowRetryMilliseconds < 1) throw new ArgumentOutOfRangeException(nameof(slowRetryMilliseconds));
        _quietPeriodMilliseconds = quietPeriodMilliseconds;
        _slowRetryMilliseconds = slowRetryMilliseconds;
    }

    public int Attempts { get; private set; }
    public int MaximumAttempts => _maximumAttempts;

    /// <summary>Reserves one automatic reinstall. A recovery-free interval starts a new budget.</summary>
    public bool TryAcquire(long now)
    {
        if (_lastAttemptAt is not null && now - _lastAttemptAt.Value >= _quietPeriodMilliseconds)
        {
            Attempts = 0;
        }

        _lastAttemptAt = now;
        if (Attempts >= _maximumAttempts) return false;
        Attempts++;
        return true;
    }

    /// <summary>After the budget is spent: one more attempt per slow interval, for as long as it is needed.</summary>
    public bool TryAcquireSlowRetry(long now)
    {
        if (_lastAttemptAt is not null && now - _lastAttemptAt.Value < _slowRetryMilliseconds) return false;
        _lastAttemptAt = now;
        return true;
    }

    /// <summary>Enters slow retry directly, e.g. when a hook could not be installed at all.</summary>
    public void BeginSlowRetry(long now)
    {
        Attempts = _maximumAttempts;
        _lastAttemptAt = now;
    }

    /// <summary>A user-initiated new lens session is a separate recovery cycle.</summary>
    public void Reset()
    {
        Attempts = 0;
        _lastAttemptAt = null;
    }
}
