using System;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using NodeRegistry = Unity.Behavior.NodeRegistry;

namespace Sharkadius.BehaviorBridge
{
    public static partial class GraphOps
    {
        /// <summary>
        /// Sets a node field, or with condition the field of the node's condition at that index, to a literal (value)
        /// or links it to a Blackboard variable (variableId). Exactly one of them.
        /// </summary>
        public static NodeDto SetField(string path, string nodeId, string field, string value = null, string variableId = null, int? condition = null)
        {
            BehaviorGraphNodeModel node = null;
            ConditionModel conditionModel = null;
            Type fieldType = null;
            object parsed = null;
            VariableModel variable = null;

            Write(path, $"Set field {field}",
                g =>
                {
                    if ((value == null) == (variableId == null))
                        throw new BridgeException("--value ya da --variable'dan tam olarak biri verilmeli.");
                    if (condition is { } index) conditionModel = FindCondition(g, nodeId, index);
                    else node = FindNode(g, nodeId) as BehaviorGraphNodeModel ?? throw new BridgeException($"Node {nodeId} alan taşımıyor.");

                    var fields = (conditionModel != null
                        ? NodeRegistry.GetConditionInfoFromTypeID(conditionModel.ConditionTypeID)?.Variables
                        : NodeRegistry.GetInfoFromTypeID(node.NodeTypeID)?.Variables) ?? new();
                    var info = fields.FirstOrDefault(v => v.Name == field)
                        ?? throw new BridgeException($"Alan bulunamadı: {field}. Alanlar: {string.Join(", ", fields.Select(v => v.Name))}");
                    fieldType = UnwrapType(info.Type.Type);
                    var anyType = fieldType == typeof(BlackboardVariable);
                    if (value != null)
                    {
                        if (anyType) fieldType = ComparedType(conditionModel, field);
                        parsed = ParseValue(fieldType, value);
                        return;
                    }
                    variable = FindVariable(g, variableId);
                    if (anyType) fieldType = variable.Type;
                    else if (!fieldType.IsAssignableFrom(variable.Type))
                        throw new BridgeException($"Değişken {variable.Name} ({variable.Type.Name}) {field} alanına ({fieldType.Name}) bağlanamaz.");
                },
                g =>
                {
                    if (conditionModel != null)
                    {
                        SetConditionField(conditionModel, field, fieldType, variable, parsed);
                        return;
                    }
                    node.SetField(field, variable, fieldType); // null variable unlinks before a literal is written
                    if (variable == null) node.SetField<object>(field, parsed);
                });

            return ToDto(FindNode(Load(path), nodeId));
        }
    }
}
