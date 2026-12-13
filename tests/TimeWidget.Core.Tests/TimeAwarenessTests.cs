using TimeWidget.Core.TimeAwareness;

namespace TimeWidget.Core.Tests;

[TestClass]
public sealed class TimeAwarenessTests
{
    [TestMethod]
    public void Normalize_RemovesControlCharactersAndTrims()
    {
        var result = TransitionTask.Normalize("  feed\r\nthe dogs\t  ");

        Assert.AreEqual("feed the dogs", result);
    }

    [TestMethod]
    public void Normalize_TruncatesToMaximumLength()
    {
        var result = TransitionTask.Normalize(new string('a', 120));

        Assert.IsNotNull(result);
        Assert.HasCount(TransitionTask.MaximumLength, result);
    }

    [TestMethod]
    public void Ledger_AddingSameIdTwice_StoresOneRecord()
    {
        var ledger = new TimeReflectionLedger();
        var record = CreateRecord(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.IsTrue(ledger.Add(record));
        Assert.IsFalse(ledger.Add(record));
        Assert.HasCount(1, ledger.Entries);
    }

    [TestMethod]
    public void Ledger_Prune_RemovesRecordsOlderThan365Days()
    {
        var today = new DateOnly(2026, 12, 12);
        var ledger = new TimeReflectionLedger(
        [
            CreateRecord(Guid.NewGuid(), new DateTimeOffset(2025, 12, 11, 12, 0, 0, TimeSpan.Zero)),
            CreateRecord(Guid.NewGuid(), new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero))
        ]);

        ledger.Prune(today);

        Assert.HasCount(1, ledger.Entries);
    }

    private static TimeReflectionRecord CreateRecord(Guid id, DateTimeOffset submittedAt) =>
        new(id, submittedAt, 900, 3600, 900, "feed the dogs");
}
