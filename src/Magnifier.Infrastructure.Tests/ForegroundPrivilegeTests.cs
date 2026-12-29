using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.Infrastructure.Tests;

[TestClass]
public sealed class ForegroundPrivilegeTests
{
    [DataTestMethod]
    [DataRow(0x3000, 0x2000, null, "higher")]
    [DataRow(0x2000, 0x2000, null, "same")]
    [DataRow(0x1000, 0x2000, null, "lower")]
    [DataRow(null, 0x2000, 5, "access-denied")]
    [DataRow(null, 0x2000, 87, "unknown")]
    [DataRow(null, null, null, "unknown")]
    public void Compare_DoesNotTurnMissingEvidenceIntoElevation(int? foreground, int? own, int? error, string expected) =>
        Assert.AreEqual(expected, ForegroundPrivilege.Compare((uint?)foreground, (uint?)own, error));
}
