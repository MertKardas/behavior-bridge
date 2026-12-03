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

            // One undo group per write: without it consecutive writes collapse into one Ctrl+Z.
            // MarkUndo's own label is kept, Behavior's undo handler parses it to rebuild and save.
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            graph.MarkUndo(undoLabel);
            try
            {
                mutate(graph);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                graph.HasOutstandingChanges = false;
                throw;
            }
            Undo.CollapseUndoOperations(group);
            graph.RebuildAndSave();
        }
    }
}
