using TimeWidget.Core.Updates;

namespace TimeWidget.Core.Tests;

[TestClass]
public sealed class ReleaseVersionTests
{
    [DataRow("0.3.0", 0, 3, 0)]
    [DataRow("v12.34.56", 12, 34, 56)]
    [DataRow(" V1.2.3 ", 1, 2, 3)]
    [TestMethod]
    public void TryParseAcceptsReleaseTags(string value, int major, int minor, int patch)
    {
        var parsed = ReleaseVersion.TryParse(value, out var version);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ReleaseVersion(major, minor, patch), version);
    }

    [DataRow(null)]
    [DataRow("")]
    [DataRow("1.2")]
    [DataRow("1.2.3.4")]
    [DataRow("1.02.3")]
    [DataRow("1.2.3-beta")]
    [DataRow("release-1.2.3")]
    [TestMethod]
    public void TryParseRejectsUnsupportedVersions(string? value)
    {
        Assert.IsFalse(ReleaseVersion.TryParse(value, out _));
    }

    [TestMethod]
    public void CompareToOrdersMajorMinorAndPatch()
    {
        Assert.IsGreaterThan(0, new ReleaseVersion(2, 0, 0).CompareTo(new ReleaseVersion(1, 99, 99)));
        Assert.IsGreaterThan(0, new ReleaseVersion(1, 3, 0).CompareTo(new ReleaseVersion(1, 2, 99)));
        Assert.IsGreaterThan(0, new ReleaseVersion(1, 2, 4).CompareTo(new ReleaseVersion(1, 2, 3)));
        Assert.AreEqual(0, new ReleaseVersion(1, 2, 3).CompareTo(new ReleaseVersion(1, 2, 3)));
    }
}
