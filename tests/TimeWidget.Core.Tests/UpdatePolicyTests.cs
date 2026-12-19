using TimeWidget.Core.Updates;

namespace TimeWidget.Core.Tests;

[TestClass]
public sealed class UpdatePolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 14, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void AutomaticCheckIsDueWhenNoAttemptWasRecorded()
    {
        Assert.IsTrue(UpdatePolicy.IsAutomaticCheckDue(true, null, Now));
    }

    [TestMethod]
    public void AutomaticCheckWaitsForFullDay()
    {
        Assert.IsFalse(UpdatePolicy.IsAutomaticCheckDue(true, Now - TimeSpan.FromHours(23), Now));
        Assert.IsTrue(UpdatePolicy.IsAutomaticCheckDue(true, Now - TimeSpan.FromHours(24), Now));
    }

    [TestMethod]
    public void AutomaticCheckIsNotDueWhenDisabled()
    {
        Assert.IsFalse(UpdatePolicy.IsAutomaticCheckDue(false, null, Now));
    }

    [TestMethod]
    public void FutureTimestampRecoversByCheckingAgain()
    {
        Assert.IsTrue(UpdatePolicy.IsAutomaticCheckDue(true, Now + TimeSpan.FromMinutes(1), Now));
    }

    [DataRow(true, true, true)]
    [DataRow(true, false, false)]
    [DataRow(false, true, false)]
    [DataRow(false, false, false)]
    [TestMethod]
    public void PresentationRequiresAvailableSessionAndNoTimer(
        bool sessionAvailable,
        bool timerInactive,
        bool expected)
    {
        Assert.AreEqual(expected, UpdatePolicy.CanPresentUpdate(sessionAvailable, timerInactive));
    }
}
