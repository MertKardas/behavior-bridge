using NUnit.Framework;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class BridgeInfoTests
    {
        [Test]
        public void InstalledVersion_IsReadFromPackageManager()
        {
            Assert.AreEqual("1.0.17", BridgeInfo.InstalledBehaviorVersion);
        }

        [Test]
        public void VersionWarning_NullWhenVersionsMatch()
        {
            Assert.IsNull(BridgeInfo.VersionWarning);
        }
    }
}
