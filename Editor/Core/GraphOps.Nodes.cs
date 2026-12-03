using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEngine;
using NodeRegistry = Unity.Behavior.NodeRegistry;

namespace Sharkadius.BehaviorBridge
{
    public static partial class GraphOps
    {
        const float k_RowHeight = 150f;
        const float k_ColumnWidth = 300f;

        /// <summary>Adds a node by display name or full type name; with parentId, hangs it under the parent's output port.</summary>
        public static NodeDto AddNode(string path, string type, string parentId = null)
        {
            NodeInfo info = null;
            NodeModel parent = null;
            PortModel parentPort = null;
            string newId = null;

            Write(path, $"Add node {type}",
                g =>
                {
                    info = ResolveNodeType(type);
                    if (string.IsNullOrEmpty(parentId)) return;
                    parent = FindNode(g, parentId);
                    parentPort = FindPort(parent, PortModel.k_OutputPortName, input: false);
                },
                g =>
                {
                    var position = parent != null
                        ? new Vector2(RightOfChildren(parentPort), parent.Position.y + k_RowHeight)
                        : new Vector2(g.Nodes.Min(n => n.Position.x), g.Nodes.Max(n => n.Position.y) + k_RowHeight);
                    var node = g.CreateNode(info.ModelType.Type, position, parentPort, new object[] { info })
                        ?? throw new BridgeException($"The node could not be created: {info.Type.FullName}");
                    newId = node.ID.ToString();
                });

            return ToDto(FindNode(Load(path), newId));
        }

        public static void DeleteNode(string path, string nodeId)
        {
            NodeModel node = null;
            Write(path, "Delete node",
                g =>
                {
                    node = FindNode(g, nodeId);
                    if (node is StartNodeModel) throw new BridgeException("Start node silinemez.");
                },
                g => g.DeleteNode(node));
        }

        public static void Connect(string path, string fromId, string toId,
            string fromPort = PortModel.k_OutputPortName, string toPort = PortModel.k_InputPortName)
        {
            PortModel from = null, to = null;
            Write(path, "Connect nodes",
                g =>
                {
                    (from, to) = FindEdgePorts(g, fromId, toId, fromPort, toPort);
                    if (Reaches(to.NodeModel, from.NodeModel))
                        throw new BridgeException($"{toId} is already an ancestor of {fromId}; this connection would make a cycle.");
                },
                g =>
                {
                    if (from.Connections.Count > 0 && to.NodeModel.Position.x < RightOfChildren(from))
                        to.NodeModel.Position = new Vector2(RightOfChildren(from), to.NodeModel.Position.y);
                    g.ConnectEdge(from, to);
                });
        }

        // Behavior orders a port's children by x when it builds the runtime graph (GraphAssetProcessor.GetSortedConnections,
        // an unstable sort), so a new child goes right of its siblings: insertion order is execution order.
        static float RightOfChildren(PortModel port) =>
            port.Connections.Count == 0
                ? port.NodeModel.Position.x
                : port.Connections.Max(c => c.NodeModel.Position.x) + k_ColumnWidth;

        public static void Disconnect(string path, string fromId, string toId,
            string fromPort = PortModel.k_OutputPortName, string toPort = PortModel.k_InputPortName)
        {
            PortModel from = null, to = null;
            Write(path, "Disconnect nodes",
                g =>
                {
                    (from, to) = FindEdgePorts(g, fromId, toId, fromPort, toPort);
                    if (!from.Connections.Contains(to)) throw new BridgeException($"{fromId} and {toId} are not connected.");
                },
                g => g.DeleteEdge(from, to));
        }

        internal static NodeInfo ResolveNodeType(string type) =>
            ResolveType(NodeRegistry.NodeInfos.Where(i => i.Type != null), i => i.Name, i => i.Type, type, "node", "list_node_types");

        /// <summary>Finds a type by display name (case-insensitive) or full type name; a shared display name is ambiguous.</summary>
        static T ResolveType<T>(IEnumerable<T> infos, Func<T, string> name, Func<T, Type> typeOf, string type, string kind, string listCommand)
        {
            var all = infos.ToList();
            var byName = all.Where(i => string.Equals(name(i), type, StringComparison.OrdinalIgnoreCase)).ToList();
            if (byName.Count > 1)
                throw new BridgeException($"Ambiguous {kind} type '{type}': {string.Join(", ", byName.Select(i => typeOf(i).FullName))}; use the full type name.");
            if (byName.Count == 1) return byName[0];
            var byType = all.FirstOrDefault(i => typeOf(i).FullName == type);
            return byType != null
                ? byType
                : throw new BridgeException($"Unknown {kind} type '{type}'. For valid names: unity command behavior {listCommand}");
        }

        internal static NodeModel FindNode(GraphAsset graph, string nodeId) =>
            graph.Nodes.FirstOrDefault(n => n.ID.ToString() == nodeId)
            ?? throw new BridgeException($"Node not found: {nodeId}");

        static PortModel FindPort(NodeModel node, string portName, bool input) =>
            node.AllPortModels.FirstOrDefault(p => p.Name == portName && p.IsInputPort == input)
            ?? throw new BridgeException(
                $"Node {node.ID} has no {(input ? "input" : "output")} port '{portName}'. Ports: " +
                string.Join(", ", node.AllPortModels.Select(p => $"{p.Name} ({(p.IsInputPort ? "input" : "output")})")));

        static bool Reaches(NodeModel start, NodeModel target)
        {
            var seen = new HashSet<NodeModel>();
            var stack = new Stack<NodeModel>(new[] { start });
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (node == target) return true;
                if (!seen.Add(node)) continue;
                foreach (var next in node.NextNodeModels) stack.Push(next);
            }
            return false;
        }

        static (PortModel from, PortModel to) FindEdgePorts(GraphAsset g, string fromId, string toId, string fromPort, string toPort)
        {
            if (fromId == toId) throw new BridgeException("A node cannot be connected to itself.");
            var from = FindPort(FindNode(g, fromId), fromPort, input: false);
            var to = FindPort(FindNode(g, toId), toPort, input: true);
            if (from.IsFloating || to.IsFloating) throw new BridgeException("Floating ports cannot be connected directly.");
            return (from, to);
        }
    }
}
