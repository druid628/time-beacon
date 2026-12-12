using TimeWidget.Core.Countdown;

namespace TimeWidget.Core.Tests;

[TestClass]
public sealed class CountdownTimerTests
{
    [TestMethod]
    public void Advance_WhenDurationElapses_ExpiresExactlyOnce()
    {
        var timer = new CountdownTimer();
        var expirations = 0;
        timer.Expired += (_, _) => expirations++;

        timer.Start(TimeSpan.FromMinutes(10));
        timer.Advance(TimeSpan.FromMinutes(9));
        timer.Advance(TimeSpan.FromMinutes(1));
        timer.Advance(TimeSpan.FromMinutes(1));

        Assert.AreEqual(CountdownStatus.Expired, timer.Snapshot.Status);
        Assert.AreEqual(TimeSpan.Zero, timer.Snapshot.Remaining);
        Assert.AreEqual(1, expirations);
    }

    [TestMethod]
    public void EndSession_ClearsExpiredTimer()
    {
        var timer = new CountdownTimer();
        timer.Start(TimeSpan.FromMinutes(1));
        timer.Advance(TimeSpan.FromMinutes(1));

        timer.EndSession();

        Assert.AreEqual(CountdownStatus.None, timer.Snapshot.Status);
    }

    [TestMethod]
    public void Recover_NeverExtendsExpiredTimer()
    {
        var timer = new CountdownTimer();
        var now = DateTimeOffset.Parse("2026-12-12T17:00:00Z");

        timer.Recover(TimeSpan.FromMinutes(10), now.AddMinutes(-1), now);

        Assert.AreEqual(CountdownStatus.Expired, timer.Snapshot.Status);
        Assert.AreEqual(TimeSpan.Zero, timer.Snapshot.Remaining);
    }

    [DataRow(0)]
    [DataRow(181)]
    [TestMethod]
    public void Start_OutsideAllowedRange_Throws(int minutes)
    {
        var timer = new CountdownTimer();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => timer.Start(TimeSpan.FromMinutes(minutes)));
    }
}
