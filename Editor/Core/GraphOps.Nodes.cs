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
                        ? parent.Position + new Vector2(0, k_RowHeight)
                        : new Vector2(g.Nodes.Min(n => n.Position.x), g.Nodes.Max(n => n.Position.y) + k_RowHeight);
                    var node = g.CreateNode(info.ModelType.Type, position, parentPort, new object[] { info })
                        ?? throw new BridgeException($"Node oluşturulamadı: {info.Type.FullName}");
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
                        throw new BridgeException($"{toId} zaten {fromId}'nin atası; bu bağlantı döngü oluşturur.");
                },
                g => g.ConnectEdge(from, to));
        }

        public static void Disconnect(string path, string fromId, string toId,
            string fromPort = PortModel.k_OutputPortName, string toPort = PortModel.k_InputPortName)
        {
            PortModel from = null, to = null;
            Write(path, "Disconnect nodes",
                g =>
                {
                    (from, to) = FindEdgePorts(g, fromId, toId, fromPort, toPort);
                    if (!from.Connections.Contains(to)) throw new BridgeException($"{fromId} ile {toId} bağlı değil.");
                },
                g => g.DeleteEdge(from, to));
        }

        internal static NodeInfo ResolveNodeType(string type)
        {
            var infos = NodeRegistry.NodeInfos.Where(i => i.Type != null).ToList();
            var byName = infos.Where(i => string.Equals(i.Name, type, StringComparison.OrdinalIgnoreCase)).ToList();
            if (byName.Count > 1)
                throw new BridgeException($"Belirsiz node tipi '{type}': {string.Join(", ", byName.Select(i => i.Type.FullName))}; tam tip adını kullan.");
            return byName.SingleOrDefault()
                ?? infos.FirstOrDefault(i => i.Type.FullName == type)
                ?? throw new BridgeException($"Bilinmeyen node tipi '{type}'. Geçerli adlar için: unity command behavior list_node_types");
        }

        internal static NodeModel FindNode(GraphAsset graph, string nodeId) =>
            graph.Nodes.FirstOrDefault(n => n.ID.ToString() == nodeId)
            ?? throw new BridgeException($"Node bulunamadı: {nodeId}");

        static PortModel FindPort(NodeModel node, string portName, bool input) =>
            node.AllPortModels.FirstOrDefault(p => p.Name == portName && p.IsInputPort == input)
            ?? throw new BridgeException(
                $"Node {node.ID} üzerinde '{portName}' adlı {(input ? "giriş" : "çıkış")} portu yok. Portlar: " +
                string.Join(", ", node.AllPortModels.Select(p => $"{p.Name} ({(p.IsInputPort ? "giriş" : "çıkış")})")));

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
            if (fromId == toId) throw new BridgeException("Bir node kendisine bağlanamaz.");
            var from = FindPort(FindNode(g, fromId), fromPort, input: false);
            var to = FindPort(FindNode(g, toId), toPort, input: true);
            if (from.IsFloating || to.IsFloating) throw new BridgeException("Floating port'lara doğrudan bağlanılamaz.");
            return (from, to);
        }
    }
}
