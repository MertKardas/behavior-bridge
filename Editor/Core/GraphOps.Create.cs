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
                throw new BridgeException("Play Mode'da graph oluşturulamaz.");
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith("Assets/") || !assetPath.EndsWith(".asset"))
                throw new BridgeException($"Yol 'Assets/' ile başlamalı ve '.asset' ile bitmeli: {assetPath}");
            var folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
                throw new BridgeException($"Klasör yok: {folder}");
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null || File.Exists(assetPath))
                throw new BridgeException($"Bu yolda zaten var: {assetPath}");

            var graph = ScriptableObject.CreateInstance<BehaviorAuthoringGraph>();
            AssetDatabase.CreateAsset(graph, assetPath);
            graph.ValidateAsset();
            graph.RebuildAndSave();
            return ReadGraph(assetPath);
        }
    }
}
