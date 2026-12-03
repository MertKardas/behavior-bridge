using System.IO;
using Unity.Behavior;
using UnityEditor;
using UnityEngine;

namespace Sharkadius.BehaviorBridge
{
    public static partial class GraphOps
    {
        /// <summary>Same start state as Create > Behavior > Behavior Graph: ValidateAsset adds the Blackboard and Start node.</summary>
        public static GraphDto CreateGraph(string assetPath)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BridgeException("Graphs cannot be created in Play Mode.");
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith("Assets/") || !assetPath.EndsWith(".asset"))
                throw new BridgeException($"The path must start with 'Assets/' and end with '.asset': {assetPath}");
            var folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
                throw new BridgeException($"Folder not found: {folder}");
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null || File.Exists(assetPath))
                throw new BridgeException($"Something already exists at this path: {assetPath}");

            var graph = ScriptableObject.CreateInstance<BehaviorAuthoringGraph>();
            AssetDatabase.CreateAsset(graph, assetPath);
            graph.ValidateAsset();
            graph.RebuildAndSave();
            return ReadGraph(assetPath);
        }
    }
}
