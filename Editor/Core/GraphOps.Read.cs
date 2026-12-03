using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;
using NodeRegistry = Unity.Behavior.NodeRegistry;

namespace Sharkadius.BehaviorBridge
{
    public static partial class GraphOps
    {
        public static List<string> ListGraphs() =>
            AssetDatabase.FindAssets($"t:{nameof(BehaviorAuthoringGraph)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .ToList();

        public static GraphDto ReadGraph(string path)
        {
            var graph = Load(path);
            return new GraphDto
            {
                path = path,
                name = graph.name,
                nodes = graph.Nodes.Select(ToDto).ToList(),
                variables = ToDtos(graph.Blackboard),
                runtimeGraph = RuntimeGraphRef(path),
            };
        }

        static ObjectRefDto RuntimeGraphRef(string path)
        {
            var runtime = AssetDatabase.LoadAllAssetsAtPath(path).OfType<BehaviorGraph>().FirstOrDefault();
            return runtime != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(runtime, out var guid, out long fileId)
                ? new ObjectRefDto { guid = guid, fileId = fileId }
                : null;
        }

        public static List<VariableDto> ReadBlackboard(string path) => ToDtos(Load(path).Blackboard);

        public static List<NodeTypeDto> ListNodeTypes() =>
            NodeRegistry.NodeInfos
                .Where(i => !i.HideInSearch && i.Type != null)
                .Select(i => new NodeTypeDto
                {
                    name = i.Name,
                    type = i.Type.FullName,
                    category = i.Category,
                    description = string.IsNullOrEmpty(i.Description) ? i.Story : i.Description, // custom nodes often only have a story
                    fields = i.Variables.Select(v => new FieldDto { name = v.Name, type = UnwrapType(v.Type.Type)?.FullName }).ToList(),
                })
                .ToList();

        internal static NodeDto ToDto(NodeModel node)
        {
            var dto = new NodeDto { id = node.ID.ToString(), x = node.Position.x, y = node.Position.y };
            if (node is BehaviorGraphNodeModel behaviorNode)
            {
                dto.type = behaviorNode.NodeType.Type?.FullName;
                dto.name = NodeRegistry.GetInfoFromTypeID(behaviorNode.NodeTypeID)?.Name ?? dto.type;
                dto.fields = behaviorNode.Fields.Select(ToDto).ToList();
            }
            else
            {
                dto.type = node.GetType().FullName;
                dto.name = node.GetType().Name;
            }

            if (node is IConditionalNodeModel conditional)
                dto.conditions = conditional.ConditionModels.Select(c => new ConditionDto
                {
                    name = NodeRegistry.GetConditionInfoFromTypeID(c.ConditionTypeID)?.Name,
                    type = c.ConditionType.Type?.FullName,
                    fields = c.Fields.Select(ToDto).ToList(),
                }).ToList();

            dto.ports = node.AllPortModels.Select(p => new PortDto
            {
                name = p.Name,
                input = p.IsInputPort,
                connections = p.Connections.Select(c => $"{c.NodeModel.ID}:{c.Name}").ToList(),
            }).ToList();
            return dto;
        }

        static FieldDto ToDto(BehaviorGraphNodeModel.FieldModel f) => new()
        {
            name = f.FieldName,
            type = UnwrapType(f.Type.Type)?.FullName,
            value = f.LinkedVariable == null ? Format(f.LocalValue?.ObjectValue) : null,
            variableId = f.LinkedVariable?.ID.ToString(),
        };

        static List<VariableDto> ToDtos(BlackboardAsset blackboard) =>
            blackboard == null
                ? new List<VariableDto>()
                : blackboard.Variables.Select(v => new VariableDto
                {
                    id = v.ID.ToString(),
                    name = v.Name,
                    type = v.Type.FullName,
                    value = Format(v.ObjectValue),
                }).ToList();

        /// <summary>Unwraps BlackboardVariable&lt;T&gt; to T: callers think in value types, not wrappers.</summary>
        internal static Type UnwrapType(Type type) =>
            type is { IsGenericType: true } && type.GetGenericTypeDefinition() == typeof(BlackboardVariable<>)
                ? type.GetGenericArguments()[0]
                : type;

        static string Join(params float[] components) =>
            string.Join(",", components.Select(c => c.ToString("R", CultureInfo.InvariantCulture)));

        internal static string Format(object value) => value switch
        {
            null => null,
            UnityEngine.Object o when o == null => null,
            UnityEngine.Object o => AssetDatabase.GetAssetPath(o) is { Length: > 0 } assetPath ? assetPath : o.name,
            Vector2 v => Join(v.x, v.y),
            Vector3 v => Join(v.x, v.y, v.z),
            float f => f.ToString("R", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
    }
}
