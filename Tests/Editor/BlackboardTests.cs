using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Behavior;
using NodeRegistry = Unity.Behavior.NodeRegistry;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class BlackboardTests
    {
        string m_Path;

        [SetUp] public void SetUp() => m_Path = TestGraphs.Create("Blackboard");
        [TearDown] public void TearDown() => TestGraphs.Cleanup();

        [Test]
        public void AddVariable_Int_AppearsInReadBlackboardAndOnDisk()
        {
            var added = GraphOps.AddVariable(m_Path, "Health", "int", "3");

            var read = GraphOps.ReadBlackboard(m_Path).Single(v => v.id == added.id);
            Assert.AreEqual("Health", read.name);
            Assert.AreEqual("System.Int32", read.type);
            Assert.AreEqual("3", read.value);
            StringAssert.Contains("Health", File.ReadAllText(m_Path));
        }

        [Test]
        public void AddVariable_Vector3AndEnum_Parse()
        {
            Assert.AreEqual("1,2,3.5", GraphOps.AddVariable(m_Path, "Target", "Vector3", "1,2,3.5").value);
            Assert.AreEqual("Running", GraphOps.AddVariable(m_Path, "State", "Unity.Behavior.Node+Status", "running").value);
        }

        [Test]
        public void AddVariable_Vector_ReadValueRoundTrips()
        {
            var read = GraphOps.AddVariable(m_Path, "Precise", "Vector2", "0.125,-3").value;
            Assert.AreEqual("0.125,-3", read);
            Assert.AreEqual(read, GraphOps.AddVariable(m_Path, "Copy", "Vector2", read).value);
        }

        [Test]
        public void AddVariable_DuplicateName_Throws()
        {
            GraphOps.AddVariable(m_Path, "Speed", "float");
            Assert.Throws<BridgeException>(() => GraphOps.AddVariable(m_Path, "speed", "float"));
        }

        [Test]
        public void AddVariable_UnsupportedType_Throws()
        {
            Assert.Throws<BridgeException>(() => GraphOps.AddVariable(m_Path, "X", "System.DateTime"));
        }

        [Test]
        public void AddVariable_BadValue_Throws()
        {
            var e = Assert.Throws<BridgeException>(() => GraphOps.AddVariable(m_Path, "X", "int", "abc"));
            StringAssert.Contains("abc", e.Message);
            Assert.IsFalse(GraphOps.ReadBlackboard(m_Path).Any(v => v.name == "X"));
        }

        [Test]
        public void RemoveVariable_Unlinked_Removes()
        {
            var added = GraphOps.AddVariable(m_Path, "Temp", "bool");

            GraphOps.RemoveVariable(m_Path, added.id);

            Assert.IsFalse(GraphOps.ReadBlackboard(m_Path).Any(v => v.id == added.id));
        }

        [Test]
        public void RemoveVariable_Self_Throws()
        {
            var self = GraphOps.ReadBlackboard(m_Path).Single(v => v.id == BehaviorGraph.k_GraphSelfOwnerID.ToString());
            Assert.Throws<BridgeException>(() => GraphOps.RemoveVariable(m_Path, self.id));
        }

        [Test]
        public void RemoveVariable_LinkedInCondition_Throws()
        {
            var variable = GraphOps.AddVariable(m_Path, "Alert", "bool", "true");
            var info = NodeRegistry.NodeInfos.First(i => typeof(IConditionalNodeModel).IsAssignableFrom(i.ModelType.Type));
            var guard = GraphOps.AddNode(m_Path, info.Type.FullName);
            var graph = TestGraphs.Load(m_Path);
            var node = (IConditionalNodeModel)graph.Nodes.Single(n => n.ID.ToString() == guard.id);
            var condition = new ConditionModel();
            condition.m_FieldValues.Add(new BehaviorGraphNodeModel.FieldModel
            {
                FieldName = "Value",
                LinkedVariable = graph.Blackboard.Variables.Single(v => v.ID.ToString() == variable.id),
            });
            node.ConditionModels.Add(condition);

            var e = Assert.Throws<BridgeException>(() => GraphOps.RemoveVariable(m_Path, variable.id));

            StringAssert.Contains(guard.id, e.Message);
        }

        [Test]
        public void RemoveVariable_LinkedToField_ThrowsAndListsNodes()
        {
            var variable = GraphOps.AddVariable(m_Path, "Delay", "float", "1");
            var wait = GraphOps.AddNode(m_Path, "Wait (Seconds)");
            var graph = TestGraphs.Load(m_Path);
            var model = (BehaviorGraphNodeModel)graph.Nodes.Single(n => n.ID.ToString() == wait.id);
            var varModel = graph.Blackboard.Variables.Single(v => v.ID.ToString() == variable.id);
            model.SetField("SecondsToWait", varModel, typeof(float));
            graph.RebuildAndSave();

            var e = Assert.Throws<BridgeException>(() => GraphOps.RemoveVariable(m_Path, variable.id));

            StringAssert.Contains(wait.id, e.Message);
            Assert.IsTrue(GraphOps.ReadBlackboard(m_Path).Any(v => v.id == variable.id));
        }
    }
}
