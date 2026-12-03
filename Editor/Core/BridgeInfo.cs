using Unity.Behavior;

namespace Sharkadius.BehaviorBridge
{
    public static class BridgeInfo
    {
        public const string TestedBehaviorVersion = "1.0.17";

        // BehaviorAuthoringGraph is internal: this line compiling proves the asmref grants internal access.
        public static string InstalledBehaviorVersion =>
            UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(BehaviorAuthoringGraph).Assembly)?.version;

        public static string VersionWarning =>
            InstalledBehaviorVersion == TestedBehaviorVersion
                ? null
                : $"com.unity.behavior {InstalledBehaviorVersion} is installed; Behavior Bridge was tested with {TestedBehaviorVersion}.";
    }
}
