using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class NodeTests
    {
        const string Wait = "Wait (Seconds)";
        string m_Path;
        string m_StartId;

        [SetUp]
        public void SetUp()
        {
            m_Path = TestGraphs.Create("Nodes");
            m_StartId = GraphOps.ReadGraph(m_Path).nodes.Single(n => n.type == "Unity.Behavior.Start").id;
        }

        [TearDown] public void TearDown() => TestGraphs.Cleanup();

        NodeDto Node(string id) => GraphOps.ReadGraph(m_Path).nodes.SingleOrDefault(n => n.id == id);
        static bool Links(NodeDto from, NodeDto to) =>
            from.ports.Any(p => !p.input && p.connections.Any(c => c.StartsWith(to.id + ":")));

        [Test]
        public void AddNode_UnderStart_IsConnected()
        {
            var added = GraphOps.AddNode(m_Path, Wait, m_StartId);

            Assert.AreEqual("Unity.Behavior.WaitAction", added.type);
            Assert.IsTrue(Links(Node(m_StartId), Node(added.id)));
        }

        // Behavior orders a parent's children by x when it builds the runtime graph.
        [Test]
        public void AddNode_Siblings_GoLeftToRightInInsertionOrder()
        {
            var seq = GraphOps.AddNode(m_Path, "Sequence", m_StartId);

            var a = GraphOps.AddNode(m_Path, Wait, seq.id);
            var b = GraphOps.AddNode(m_Path, Wait, seq.id);
            var c = GraphOps.AddNode(m_Path, Wait, seq.id);

            Assert.Less(a.x, b.x);
            Assert.Less(b.x, c.x);
        }

        [Test]
        public void Connect_NewChild_GoesRightOfSiblings()
        {
            var seq = GraphOps.AddNode(m_Path, "Sequence", m_StartId);
            var first = GraphOps.AddNode(m_Path, Wait, seq.id);
            var floating = GraphOps.AddNode(m_Path, Wait);

            GraphOps.Connect(m_Path, seq.id, floating.id);

            Assert.Less(first.x, Node(floating.id).x);
        }

        [Test]
        public void AddNode_ByFullTypeName_Works()
        {
            Assert.AreEqual("Unity.Behavior.WaitAction", GraphOps.AddNode(m_Path, "Unity.Behavior.WaitAction").type);
        }

        [Test]
        public void AddNode_UnknownType_Throws()
        {
            Assert.Throws<BridgeException>(() => GraphOps.AddNode(m_Path, "No Such Node"));
        }

        [Test]
        public void AddNode_AmbiguousName_Throws()
        {
            var e = Assert.Throws<BridgeException>(() => GraphOps.AddNode(m_Path, "Bridge Test Duplicate"));
            StringAssert.Contains("FixturesA.DuplicateNode", e.Message);
            StringAssert.Contains("FixturesB.DuplicateNode", e.Message);
        }

        [Test]
        public void DeleteNode_RemovesNodeAndEdges()
        {
            var added = GraphOps.AddNode(m_Path, Wait, m_StartId);

            GraphOps.DeleteNode(m_Path, added.id);

            Assert.IsNull(Node(added.id));
            Assert.IsTrue(Node(m_StartId).ports.All(p => p.connections.Count == 0));
        }

        [Test]
        public void DeleteNode_Start_Throws()
        {
            Assert.Throws<BridgeException>(() => GraphOps.DeleteNode(m_Path, m_StartId));
            Assert.IsNotNull(Node(m_StartId));
        }

        [Test]
        public void Connect_Then_Disconnect_RoundTrip()
        {
            var floating = GraphOps.AddNode(m_Path, Wait);

            GraphOps.Connect(m_Path, m_StartId, floating.id);
            Assert.IsTrue(Links(Node(m_StartId), Node(floating.id)));

            GraphOps.Disconnect(m_Path, m_StartId, floating.id);
            Assert.IsFalse(Links(Node(m_StartId), Node(floating.id)));
        }

        [Test]
        public void Connect_CreatingCycle_Throws()
        {
            var a = GraphOps.AddNode(m_Path, "Sequence", m_StartId);
            var b = GraphOps.AddNode(m_Path, "Sequence", a.id);

            var e = Assert.Throws<BridgeException>(() => GraphOps.Connect(m_Path, b.id, a.id));

            StringAssert.Contains("cycle", e.Message);
            Assert.IsFalse(Links(Node(b.id), Node(a.id)));
        }

        [Test]
        public void Connect_UnknownTarget_LeavesGraphUnchanged()
        {
            var before = File.ReadAllBytes(m_Path);

            Assert.Throws<BridgeException>(() => GraphOps.Connect(m_Path, m_StartId, "00000000000000000000000000000000"));

            CollectionAssert.AreEqual(before, File.ReadAllBytes(m_Path));
        }

        [Test]
        public void Connect_UnknownPort_Throws()
        {
            var floating = GraphOps.AddNode(m_Path, Wait);
            Assert.Throws<BridgeException>(() => GraphOps.Connect(m_Path, m_StartId, floating.id, fromPort: "Nope"));
        }
    }
}
