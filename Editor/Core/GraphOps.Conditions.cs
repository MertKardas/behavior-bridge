using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using NodeRegistry = Unity.Behavior.NodeRegistry;

namespace Sharkadius.BehaviorBridge
{
    public static partial class GraphOps
    {
        public static List<NodeTypeDto> ListConditionTypes() =>
            ConditionInfos()
                .Select(i => new NodeTypeDto
                {
                    name = i.Name,
                    type = i.Type.FullName,
                    category = i.Category,
                    description = i.Story,
                    fields = i.Variables.Select(v => new FieldDto { name = v.Name, type = UnwrapType(v.Type.Type)?.FullName }).ToList(),
                })
                .ToList();

        /// <summary>Appends a condition to a conditional node (Conditional Guard, Conditional Branch, abort/restart...).</summary>
        public static NodeDto AddCondition(string path, string nodeId, string type)
        {
            BehaviorGraphNodeModel node = null;
            ConditionInfo info = null;
            Write(path, $"Add condition {type}",
                g =>
                {
                    node = FindConditionalNode(g, nodeId);
                    info = ResolveType(ConditionInfos(), i => i.Name, i => i.Type, type, "koşul", "list_condition_types");
                },
                g =>
                {
                    var condition = new ConditionModel(node, (Condition)Activator.CreateInstance(info.Type), info);
                    // The Behavior window creates the operator field when it first draws the condition; without it the runtime operator is null.
                    foreach (var field in info.Type.GetFields(k_InstanceFields).Where(f => f.GetCustomAttribute<ComparisonAttribute>() != null))
                        condition.CreateOperatorField(field.Name);
                    ((IConditionalNodeModel)node).ConditionModels.Add(condition);
                });

            return ToDto(FindNode(Load(path), nodeId));
        }

        public static NodeDto RemoveCondition(string path, string nodeId, int index)
        {
            BehaviorGraphNodeModel node = null;
            ConditionModel condition = null;
            Write(path, "Remove condition",
                g =>
                {
                    node = FindConditionalNode(g, nodeId);
                    condition = FindCondition(g, nodeId, index);
                },
                g => ((IConditionalNodeModel)node).ConditionModels.Remove(condition));

            return ToDto(FindNode(Load(path), nodeId));
        }

        const BindingFlags k_InstanceFields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        static IEnumerable<ConditionInfo> ConditionInfos() =>
            NodeRegistry.Instance.m_TypeIDToConditionInfo.Values.Where(i => i.Type != null);

        static BehaviorGraphNodeModel FindConditionalNode(GraphAsset graph, string nodeId) =>
            FindNode(graph, nodeId) is BehaviorGraphNodeModel node and IConditionalNodeModel
                ? node
                : throw new BridgeException($"Node {nodeId} koşul almıyor. Koşul alan node'lar: Conditional Guard, Conditional Branch, Abort/Restart, Repeat While.");

        internal static ConditionModel FindCondition(GraphAsset graph, string nodeId, int index)
        {
            var conditions = ((IConditionalNodeModel)FindConditionalNode(graph, nodeId)).ConditionModels;
            return index >= 0 && index < conditions.Count
                ? conditions[index]
                : throw new BridgeException($"Node {nodeId} üzerinde {index} numaralı koşul yok; {conditions.Count} koşul var (0'dan sayılır).");
        }

        static ComparisonAttribute FindComparison(ConditionModel condition, Func<ComparisonAttribute, bool> match) =>
            condition?.ConditionType.Type?.GetFields(k_InstanceFields)
                .Select(f => f.GetCustomAttribute<ComparisonAttribute>())
                .FirstOrDefault(a => a != null && match(a));

        /// <summary>An any-type field (plain BlackboardVariable) holds a literal of the type of the variable it is compared with.</summary>
        static Type ComparedType(ConditionModel condition, string field)
        {
            var comparison = FindComparison(condition, a => a.ComparisonValue == field);
            var compared = comparison == null ? null : condition.Fields.FirstOrDefault(f => f.FieldName == comparison.Variable)?.LinkedVariable;
            return compared?.Type ?? throw new BridgeException(comparison == null
                ? $"{field} alanı her tipi alır; sabit değer yazılamaz, --variable ile bağla."
                : $"{field} alanının tipi {comparison.Variable} alanına bağlı değişkenden gelir; önce {comparison.Variable} alanına --variable ile bir değişken bağla.");
        }

        static void SetConditionField(ConditionModel condition, string field, Type type, VariableModel variable, object value)
        {
            // GetOrCreateField adds a second field when the stored one has another type, so drop it first.
            var existing = condition.Fields.FirstOrDefault(f => f.FieldName == field);
            if (existing?.LocalValue != null && !type.IsAssignableFrom(existing.LocalValue.Type))
                condition.RemoveField(field);

            condition.SetField(field, variable, type); // null variable unlinks before a literal is written
            if (variable == null)
            {
                condition.SetField<object>(field, value);
                return;
            }

            // Like the Behavior window: relinking a comparison's variable resets the compared value to the new type.
            var comparison = FindComparison(condition, a => a.Variable == field);
            if (comparison?.ComparisonValue is { } valueField && !condition.HasField(valueField, variable.Type))
            {
                condition.RemoveField(valueField);
                condition.GetOrCreateField(valueField, variable.Type);
            }
        }
    }
}
