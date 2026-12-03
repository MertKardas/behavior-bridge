using Unity.Behavior;
using UnityEditor;

namespace Sharkadius.BehaviorBridge.Tests
{
    /// <summary>Creates throwaway graphs under Assets/BehaviorBridgeTests_Temp and deletes them.</summary>
    internal static class TestGraphs
    {
        public const string Folder = "Assets/BehaviorBridgeTests_Temp";

        public static string Create(string name)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "BehaviorBridgeTests_Temp");
            var path = $"{Folder}/{name}.asset";
            GraphOps.CreateGraph(path);
            return path;
        }

        public static BehaviorAuthoringGraph Load(string path) => AssetDatabase.LoadAssetAtPath<BehaviorAuthoringGraph>(path);

        public static void Cleanup() => AssetDatabase.DeleteAsset(Folder);
    }
}
