using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Behavior;
using UnityEditor;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class ConditionTests
    {
        const string Guard = "Conditional Guard (Action)";
        const string Comparison = "Variable Comparison";
        string m_Path;
        string m_GuardId;

        [SetUp]
        public void SetUp()
        {
            m_Path = TestGraphs.Create("Conditions");
            var start = GraphOps.ReadGraph(m_Path).nodes.Single(n => n.type == "Unity.Behavior.Start").id;
            m_GuardId = GraphOps.AddNode(m_Path, Guard, start).id;
        }

        [TearDown] public void TearDown() => TestGraphs.Cleanup();

        ConditionDto Condition(int index = 0) =>
            GraphOps.ReadGraph(m_Path).nodes.Single(n => n.id == m_GuardId).conditions[index];

        static FieldDto Field(ConditionDto c, string name) => c.fields.Single(f => f.name == name);

        [Test]
        public void ListConditionTypes_ContainsVariableComparison()
        {
            var comparison = GraphOps.ListConditionTypes().Single(t => t.name == Comparison);

            Assert.AreEqual("Unity.Behavior.VariableComparisonCondition", comparison.type);
            CollectionAssert.IsSupersetOf(comparison.fields.Select(f => f.name), new[] { "Variable", "Operator", "ComparisonValue" });
        }

        [Test]
        public void AddCondition_ShowsInReadGraph_WithDefaultOperator()
        {
            var node = GraphOps.AddCondition(m_Path, m_GuardId, Comparison);

            Assert.AreEqual(1, node.conditions.Count);
            Assert.AreEqual("Unity.Behavior.VariableComparisonCondition", Condition().type);
            Assert.AreEqual("Equal", Field(Condition(), "Operator").value);
        }

        [Test]
        public void AddCondition_NonConditionalNode_LeavesGraphUnchanged()
        {
            var wait = GraphOps.AddNode(m_Path, "Wait (Seconds)").id;
            var before = File.ReadAllBytes(m_Path);

            Assert.Throws<BridgeException>(() => GraphOps.AddCondition(m_Path, wait, Comparison));

            CollectionAssert.AreEqual(before, File.ReadAllBytes(m_Path));
        }

        [Test]
        public void AddCondition_UnknownType_Throws()
        {
            Assert.Throws<BridgeException>(() => GraphOps.AddCondition(m_Path, m_GuardId, "No Such Condition"));
        }

        [Test]
        public void SetField_ConditionFields_ReachRuntimeGraph()
        {
            var range = GraphOps.AddVariable(m_Path, "Range", "float", "3");
            GraphOps.AddCondition(m_Path, m_GuardId, Comparison);

            GraphOps.SetField(m_Path, m_GuardId, "Variable", variableId: range.id, condition: 0);
            GraphOps.SetField(m_Path, m_GuardId, "Operator", value: "Greater", condition: 0);
            GraphOps.SetField(m_Path, m_GuardId, "ComparisonValue", value: "2.5", condition: 0);

            var c = Condition();
            Assert.AreEqual(range.id, Field(c, "Variable").variableId);
            Assert.AreEqual("Greater", Field(c, "Operator").value);
            Assert.AreEqual("2.5", Field(c, "ComparisonValue").value);

            var runtime = AssetDatabase.LoadAllAssetsAtPath(m_Path).OfType<BehaviorGraph>().Single();
            var guard = (ConditionalGuardAction)((Modifier)runtime.RootGraph.Root).Child;
            var condition = (VariableComparisonCondition)guard.Conditions.Single();
            Assert.AreEqual("Range", condition.Variable.Name);
            Assert.AreEqual(ConditionOperator.Greater, condition.Operator.Value);
            Assert.AreEqual(2.5f, condition.ComparisonValue.ObjectValue);
        }

        [Test]
        public void SetField_ComparisonValueBeforeVariable_Throws()
        {
            GraphOps.AddCondition(m_Path, m_GuardId, Comparison);

            var e = Assert.Throws<BridgeException>(() =>
                GraphOps.SetField(m_Path, m_GuardId, "ComparisonValue", value: "1", condition: 0));
            StringAssert.Contains("Variable", e.Message);
        }

        [Test]
        public void SetField_RelinkVariableToOtherType_ResetsComparisonValue()
        {
            var range = GraphOps.AddVariable(m_Path, "Range", "float", "3");
            var alive = GraphOps.AddVariable(m_Path, "Alive", "bool");
            GraphOps.AddCondition(m_Path, m_GuardId, Comparison);
            GraphOps.SetField(m_Path, m_GuardId, "Variable", variableId: range.id, condition: 0);
            GraphOps.SetField(m_Path, m_GuardId, "ComparisonValue", value: "2.5", condition: 0);

            GraphOps.SetField(m_Path, m_GuardId, "Variable", variableId: alive.id, condition: 0);

            var value = Condition().fields.Where(f => f.name == "ComparisonValue").ToList();
            Assert.AreEqual(1, value.Count);
            Assert.AreEqual("System.Boolean", value[0].type);
        }

        [Test]
        public void SetField_ConditionIndexOutOfRange_Throws()
        {
            Assert.Throws<BridgeException>(() =>
                GraphOps.SetField(m_Path, m_GuardId, "Operator", value: "Greater", condition: 0));
        }

        [Test]
        public void RemoveCondition_Removes()
        {
            GraphOps.AddCondition(m_Path, m_GuardId, Comparison);

            var node = GraphOps.RemoveCondition(m_Path, m_GuardId, 0);

            Assert.IsEmpty(node.conditions);
        }

        [Test]
        public void RemoveVariable_UsedByCondition_Throws()
        {
            var range = GraphOps.AddVariable(m_Path, "Range", "float", "3");
            GraphOps.AddCondition(m_Path, m_GuardId, Comparison);
            GraphOps.SetField(m_Path, m_GuardId, "Variable", variableId: range.id, condition: 0);

            Assert.Throws<BridgeException>(() => GraphOps.RemoveVariable(m_Path, range.id));
        }
    }
}
