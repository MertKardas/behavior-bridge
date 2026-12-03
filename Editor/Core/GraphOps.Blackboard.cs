using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.Behavior;
using Unity.Behavior.GraphFramework;
using UnityEditor;
using UnityEngine;

namespace Sharkadius.BehaviorBridge
{
    public static partial class GraphOps
    {
        // shortcut: fixed list of variable types (plus any enum); add a type here when a user needs it.
        static readonly Dictionary<string, Type> k_ValueTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["int"] = typeof(int), ["float"] = typeof(float), ["bool"] = typeof(bool), ["string"] = typeof(string),
            ["Vector2"] = typeof(Vector2), ["Vector3"] = typeof(Vector3),
            ["GameObject"] = typeof(GameObject), ["Transform"] = typeof(Transform),
        };

        public static VariableDto AddVariable(string path, string name, string type, string value = null)
        {
            Type valueType = null;
            object parsed = null;
            VariableModel variable = null;

            Write(path, $"Add variable {name}",
                g =>
                {
                    if (string.IsNullOrWhiteSpace(name)) throw new BridgeException("The variable name cannot be empty.");
                    if (g.Blackboard.Variables.Any(v => string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase)))
                        throw new BridgeException($"A variable with this name already exists: {name}");
                    valueType = ResolveValueType(type);
                    parsed = value == null ? null : ParseValue(valueType, value);
                },
                g =>
                {
                    variable = (VariableModel)Activator.CreateInstance(typeof(TypedVariableModel<>).MakeGenericType(valueType));
                    variable.Name = name;
                    if (parsed != null) variable.ObjectValue = parsed;
                    else if (valueType.IsEnum) variable.ObjectValue = Enum.GetValues(valueType).GetValue(0);
                    g.Blackboard.MarkUndo($"Add variable {name}");
                    g.Blackboard.Variables.Add(variable);
                    g.Blackboard.SetAssetDirty();
                    g.Blackboard.InvokeBlackboardChanged(BlackboardAsset.BlackboardChangedType.VariableAdded);
                });

            return ToDtos(Load(path).Blackboard).Single(v => v.id == variable.ID.ToString());
        }

        public static void RemoveVariable(string path, string variableId)
        {
            VariableModel variable = null;
            Write(path, "Remove variable",
                g =>
                {
                    variable = FindVariable(g, variableId);
                    if (variable.ID == BehaviorGraph.k_GraphSelfOwnerID)
                        throw new BridgeException($"The graph owner variable ({variable.Name}) cannot be removed.");
                    var users = g.Nodes.OfType<BehaviorGraphNodeModel>()
                        .Where(n => n.Fields.Any(f => f.LinkedVariable?.ID == variable.ID)
                            || n is IConditionalNodeModel c && c.ConditionModels.Any(m => m.Fields.Any(f => f.LinkedVariable?.ID == variable.ID)))
                        .Select(n => n.ID.ToString())
                        .ToList();
                    if (users.Count > 0)
                        throw new BridgeException($"Variable {variable.Name} is used by these nodes: {string.Join(", ", users)}");
                },
                g =>
                {
                    g.Blackboard.MarkUndo($"Remove variable {variable.Name}");
                    g.Blackboard.Variables.Remove(variable);
                    g.Blackboard.SetAssetDirty();
                    g.Blackboard.InvokeBlackboardChanged(BlackboardAsset.BlackboardChangedType.VariableDeleted);
                });
        }

        internal static VariableModel FindVariable(GraphAsset graph, string variableId) =>
            graph.Blackboard.Variables.FirstOrDefault(v => v.ID.ToString() == variableId)
            ?? throw new BridgeException($"Blackboard variable not found: {variableId}");

        static Type ResolveValueType(string type)
        {
            if (type != null && k_ValueTypes.TryGetValue(type, out var known)) return known;
            var match = k_ValueTypes.Values.FirstOrDefault(t => t.FullName == type)
                ?? TypeCache.GetTypesDerivedFrom<Enum>().FirstOrDefault(t => t.FullName == type);
            return match ?? throw new BridgeException(
                $"Unsupported variable type '{type}'. Supported: {string.Join(", ", k_ValueTypes.Keys)} and an enum's full type name.");
        }

        /// <summary>Parses CLI text into a value of type t. Object references are asset paths (graphs cannot hold scene objects).</summary>
        internal static object ParseValue(Type t, string s)
        {
            try
            {
                if (t == typeof(string)) return s;
                if (t.IsEnum) return Enum.Parse(t, s, ignoreCase: true);
                if (t == typeof(Vector2) || t == typeof(Vector3))
                {
                    var parts = s.Split(',').Select(p => float.Parse(p.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
                    if (t == typeof(Vector2) && parts.Length == 2) return new Vector2(parts[0], parts[1]);
                    if (t == typeof(Vector3) && parts.Length == 3) return new Vector3(parts[0], parts[1], parts[2]);
                    throw new FormatException();
                }
                if (typeof(UnityEngine.Object).IsAssignableFrom(t))
                {
                    var asset = t == typeof(Transform)
                        ? AssetDatabase.LoadAssetAtPath<GameObject>(s)?.transform
                        : AssetDatabase.LoadAssetAtPath(s, t);
                    return asset != null ? asset : throw new FormatException();
                }
                if (t == typeof(float)) return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
                if (t == typeof(double)) return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
                if (t.IsPrimitive) return Convert.ChangeType(s, t, CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException or ArgumentException)
            {
                throw new BridgeException($"'{s}' cannot be converted to {t.Name}.");
            }
            throw new BridgeException($"Values of type {t.FullName} cannot be written.");
        }
    }
}
