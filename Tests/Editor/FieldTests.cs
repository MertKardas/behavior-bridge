using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class FieldTests
    {
        const string Field = "SecondsToWait";
        string m_Path;
        string m_WaitId;

        [SetUp]
        public void SetUp()
        {
            m_Path = TestGraphs.Create("Fields");
            m_WaitId = GraphOps.AddNode(m_Path, "Wait (Seconds)").id;
        }

        [TearDown] public void TearDown() => TestGraphs.Cleanup();

        FieldDto ReadField() =>
            GraphOps.ReadGraph(m_Path).nodes.Single(n => n.id == m_WaitId).fields.Single(f => f.name == Field);

        [Test]
        public void SetField_Literal_ShowsInReadGraph()
        {
            GraphOps.SetField(m_Path, m_WaitId, Field, value: "2.5");

            Assert.AreEqual("2.5", ReadField().value);
            Assert.IsNull(ReadField().variableId);
        }

        [Test]
        public void SetField_Variable_Links()
        {
            var delay = GraphOps.AddVariable(m_Path, "Delay", "float", "1");

            GraphOps.SetField(m_Path, m_WaitId, Field, variableId: delay.id);

            Assert.AreEqual(delay.id, ReadField().variableId);
        }

        [Test]
        public void SetField_LiteralAfterVariable_Unlinks()
        {
            var delay = GraphOps.AddVariable(m_Path, "Delay", "float", "1");
            GraphOps.SetField(m_Path, m_WaitId, Field, variableId: delay.id);

            GraphOps.SetField(m_Path, m_WaitId, Field, value: "4");

            Assert.IsNull(ReadField().variableId);
            Assert.AreEqual("4", ReadField().value);
        }

        [Test]
        public void SetField_WrongValueType_Throws()
        {
            var before = File.ReadAllBytes(m_Path);

            Assert.Throws<BridgeException>(() => GraphOps.SetField(m_Path, m_WaitId, Field, value: "abc"));

            CollectionAssert.AreEqual(before, File.ReadAllBytes(m_Path));
        }

        [Test]
        public void SetField_CommaDecimal_Throws()
        {
            Assert.Throws<BridgeException>(() => GraphOps.SetField(m_Path, m_WaitId, Field, value: "2,5"));
            Assert.AreNotEqual("25", ReadField().value);
        }

        [Test]
        public void SetField_WrongVariableType_Throws()
        {
            var flag = GraphOps.AddVariable(m_Path, "Flag", "bool");
            Assert.Throws<BridgeException>(() => GraphOps.SetField(m_Path, m_WaitId, Field, variableId: flag.id));
        }

        [Test]
        public void SetField_UnknownField_Throws()
        {
            var e = Assert.Throws<BridgeException>(() => GraphOps.SetField(m_Path, m_WaitId, "Nope", value: "1"));
            StringAssert.Contains(Field, e.Message);
        }

        [Test]
        public void SetField_BothOrNeitherValueAndVariable_Throws()
        {
            var delay = GraphOps.AddVariable(m_Path, "Delay", "float", "1");
            Assert.Throws<BridgeException>(() => GraphOps.SetField(m_Path, m_WaitId, Field, "1", delay.id));
            Assert.Throws<BridgeException>(() => GraphOps.SetField(m_Path, m_WaitId, Field));
        }
    }
}
