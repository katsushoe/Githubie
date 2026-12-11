using System.Diagnostics;
using Githubie.Desktop;
using Xunit;

namespace Githubie.Server.Tests;

public sealed class ApprovalInputGuardTests
{
    [Fact]
    public void AcceptsInput_BeforeShown_IsFalse()
    {
        var clock = new FakeClock();
        var guard = new ApprovalInputGuard(clock.Now);

        clock.Advance(TimeSpan.FromMinutes(5));

        Assert.False(guard.AcceptsInput);
    }

    [Fact]
    public void AcceptsInput_JustBeforeDelay_IsFalse()
    {
        var clock = new FakeClock();
        var guard = new ApprovalInputGuard(clock.Now);
        guard.MarkShown();

        clock.Advance(ApprovalInputGuard.Delay - TimeSpan.FromMilliseconds(10));

        Assert.False(guard.AcceptsInput);
    }

    [Fact]
    public void AcceptsInput_AfterDelay_IsTrue()
    {
        var clock = new FakeClock();
        var guard = new ApprovalInputGuard(clock.Now);
        guard.MarkShown();

        clock.Advance(ApprovalInputGuard.Delay);

        Assert.True(guard.AcceptsInput);
    }

    [Fact]
    public void MarkShown_CalledAgain_DoesNotRestartTheDelay()
    {
        var clock = new FakeClock();
        var guard = new ApprovalInputGuard(clock.Now);
        guard.MarkShown();
        clock.Advance(ApprovalInputGuard.Delay);

        guard.MarkShown();

        Assert.True(guard.AcceptsInput);
    }

    [Fact]
    public void Delay_IsAtLeastOneSecondAndAtMostTwoSeconds()
    {
        Assert.InRange(ApprovalInputGuard.Delay, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2));
    }

    private sealed class FakeClock
    {
        private long _timestamp = 1_000_000;

        public long Now() => _timestamp;

        public void Advance(TimeSpan elapsed) => _timestamp += (long)(elapsed.TotalSeconds * Stopwatch.Frequency);
    }
}
