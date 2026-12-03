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
            if (string.IsNullOrEmpty(assetPath)) throw new BridgeException("--path is required: the graph's asset path, e.g. Assets/AI/Enemy.asset.");
            var graph = AssetDatabase.LoadAssetAtPath<BehaviorAuthoringGraph>(assetPath);
            if (graph == null) throw new BridgeException($"Behavior graph not found: {assetPath}");
            return graph;
        }

        /// <summary>Guards, then validate (read-only, throws on bad input), then mutate, then rebuild and save.</summary>
        internal static void Write(string assetPath, string undoLabel,
            Action<BehaviorAuthoringGraph> validate, Action<BehaviorAuthoringGraph> mutate)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BridgeException("Graphs cannot be edited in Play Mode.");

            var graph = Load(assetPath);
            if (graph.HasOutstandingChanges)
                throw new BridgeException("The graph has unsaved changes; save or discard them in the Behavior window first.");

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
