using System;
using Unity.Behavior;
using UnityEditor;

namespace Sharkadius.BehaviorBridge
{
    /// <summary>Public facade over Behavior's internal authoring API. Every write goes through <see cref="Write"/>.</summary>
    public static partial class GraphOps
    {
        internal static BehaviorAuthoringGraph Load(string assetPath)
        {
            var graph = string.IsNullOrEmpty(assetPath) ? null : AssetDatabase.LoadAssetAtPath<BehaviorAuthoringGraph>(assetPath);
            if (graph == null) throw new BridgeException($"Behavior graph bulunamadı: {assetPath}");
            return graph;
        }

        /// <summary>Guards, then validate (read-only, throws on bad input), then mutate, then rebuild and save.</summary>
        internal static void Write(string assetPath, string undoLabel,
            Action<BehaviorAuthoringGraph> validate, Action<BehaviorAuthoringGraph> mutate)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BridgeException("Play Mode'da graph düzenlenemez.");

            var graph = Load(assetPath);
            if (graph.HasOutstandingChanges)
                throw new BridgeException("Graph'ta kaydedilmemiş değişiklik var; önce Behavior penceresinde kaydet ya da geri al.");

            validate?.Invoke(graph);
            graph.MarkUndo(undoLabel);
            mutate(graph);
            graph.RebuildAndSave();
        }
    }
}
