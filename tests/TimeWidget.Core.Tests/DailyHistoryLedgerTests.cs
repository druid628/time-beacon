using TimeWidget.Core.History;

namespace TimeWidget.Core.Tests;

[TestClass]
public sealed class DailyHistoryLedgerTests
{
    [TestMethod]
    public void Prune_KeepsOnlyNewest31CompletedLocalDates()
    {
        var today = new DateOnly(2026, 12, 12);
        var entries = Enumerable.Range(1, 40)
            .Select(daysAgo => new DailyTotal(today.AddDays(-daysAgo), daysAgo * 60L));
        var ledger = new DailyHistoryLedger(entries);

        ledger.Prune(today);

        Assert.HasCount(31, ledger.Entries);
        Assert.AreEqual(today.AddDays(-1), ledger.Entries[0].Day);
        Assert.AreEqual(today.AddDays(-31), ledger.Entries[^1].Day);
    }

    [TestMethod]
    public void Archive_ReplacesExistingDayAndOrdersOnPrune()
    {
        var today = new DateOnly(2026, 12, 12);
        var ledger = new DailyHistoryLedger(
            [new DailyTotal(today.AddDays(-1), 60)]);

        ledger.Archive(today.AddDays(-1), TimeSpan.FromMinutes(30));
        ledger.Prune(today);

        Assert.HasCount(1, ledger.Entries);
        Assert.AreEqual(1800, ledger.Entries[0].ActiveSeconds);
    }
}
