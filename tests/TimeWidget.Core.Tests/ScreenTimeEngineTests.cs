using TimeWidget.Core.ScreenTime;

namespace TimeWidget.Core.Tests;

[TestClass]
public sealed class ScreenTimeEngineTests
{
    private static readonly DateOnly Day = new(2026, 12, 12);

    [TestMethod]
    public void Observe_ActiveTicks_AccumulatesTodayAndSession()
    {
        var engine = CreateEngine();

        engine.Observe(Day, TimeSpan.Zero, TimeSpan.Zero, sessionAvailable: true);
        var result = engine.Observe(
            Day,
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1),
            sessionAvailable: true);

        Assert.AreEqual(TimeSpan.FromSeconds(1), result.Today);
        Assert.AreEqual(TimeSpan.FromSeconds(1), result.CurrentSession);
        Assert.IsTrue(result.IsActive);
    }

    [TestMethod]
    public void Observe_IdleThresholdReached_RemovesGracePeriodAndEndsSession()
    {
        var engine = CreateEngine();
        engine.Observe(Day, TimeSpan.Zero, TimeSpan.Zero, sessionAvailable: true);

        for (var minute = 1; minute <= 5; minute++)
        {
            engine.Observe(
                Day,
                TimeSpan.FromMinutes(1),
                TimeSpan.FromMinutes(minute),
                sessionAvailable: true);
        }

        var result = engine.Snapshot();
        Assert.AreEqual(TimeSpan.Zero, result.Today);
        Assert.AreEqual(TimeSpan.Zero, result.CurrentSession);
        Assert.IsFalse(result.IsActive);
    }

    [TestMethod]
    public void Observe_LockEndsSessionWithoutRemovingPriorActivity()
    {
        var engine = CreateEngine();
        engine.Observe(Day, TimeSpan.Zero, TimeSpan.Zero, sessionAvailable: true);
        engine.Observe(Day, TimeSpan.FromMinutes(10), TimeSpan.Zero, sessionAvailable: true);

        var result = engine.Observe(
            Day,
            TimeSpan.Zero,
            TimeSpan.Zero,
            sessionAvailable: false);

        Assert.AreEqual(TimeSpan.FromMinutes(10), result.Today);
        Assert.AreEqual(TimeSpan.Zero, result.CurrentSession);
    }

    [TestMethod]
    public void Observe_NewDayResetsDailyTotal()
    {
        var engine = CreateEngine();
        engine.Observe(Day, TimeSpan.Zero, TimeSpan.Zero, sessionAvailable: true);
        engine.Observe(Day, TimeSpan.FromMinutes(10), TimeSpan.Zero, sessionAvailable: true);

        var result = engine.Observe(
            Day.AddDays(1),
            TimeSpan.Zero,
            TimeSpan.Zero,
            sessionAvailable: true);

        Assert.AreEqual(TimeSpan.Zero, result.Today);
    }

    [TestMethod]
    public void Observe_IdleThresholdCrossingAfterMidnight_NeverMakesTodayNegative()
    {
        var engine = CreateEngine();
        engine.Observe(Day, TimeSpan.Zero, TimeSpan.Zero, sessionAvailable: true);
        engine.Observe(Day, TimeSpan.FromMinutes(10), TimeSpan.Zero, sessionAvailable: true);
        engine.Observe(
            Day.AddDays(1),
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(1),
            sessionAvailable: true);

        var result = engine.Observe(
            Day.AddDays(1),
            TimeSpan.FromMinutes(4),
            TimeSpan.FromMinutes(5),
            sessionAvailable: true);

        Assert.AreEqual(TimeSpan.Zero, result.Today);
    }

    [TestMethod]
    public void Observe_RestoredActiveSession_PreservesPriorSessionTime()
    {
        var engine = new ScreenTimeEngine(
            Day,
            TimeSpan.FromMinutes(5),
            initialToday: TimeSpan.FromHours(2),
            initialSession: TimeSpan.FromMinutes(45));

        engine.Observe(Day, TimeSpan.Zero, TimeSpan.Zero, sessionAvailable: true);
        var result = engine.Observe(
            Day,
            TimeSpan.FromSeconds(1),
            TimeSpan.Zero,
            sessionAvailable: true);

        Assert.AreEqual(TimeSpan.FromMinutes(45) + TimeSpan.FromSeconds(1), result.CurrentSession);
    }

    private static ScreenTimeEngine CreateEngine() =>
        new(Day, TimeSpan.FromMinutes(5));
}
