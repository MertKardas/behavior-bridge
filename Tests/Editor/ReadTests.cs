using System.Linq;
using NUnit.Framework;
using Unity.Behavior;
using UnityEditor;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class ReadTests
    {
        string m_Path;

        [SetUp] public void SetUp() => m_Path = TestGraphs.Create("Read");
        [TearDown] public void TearDown() => TestGraphs.Cleanup();

        [Test]
        public void ReadGraph_NewGraph_HasStartNodeWithIds()
        {
            var graph = GraphOps.ReadGraph(m_Path);

            Assert.AreEqual(m_Path, graph.path);
            Assert.IsNotEmpty(graph.nodes);
            Assert.IsTrue(graph.nodes.All(n => !string.IsNullOrEmpty(n.id)));
            Assert.IsTrue(graph.nodes.Any(n => n.type == "Unity.Behavior.Start"));
        }

        [Test]
        public void ReadGraph_UnknownPath_Throws()
        {
            Assert.Throws<BridgeException>(() => GraphOps.ReadGraph("Assets/Nope.asset"));
        }

        [Test]
        public void ReadGraph_NoPath_SaysPathIsRequired()
        {
            var e = Assert.Throws<BridgeException>(() => GraphOps.ReadGraph(""));
            StringAssert.Contains("--path", e.Message);
        }

        [Test]
        public void ListGraphs_ContainsTestGraph()
        {
            CollectionAssert.Contains(GraphOps.ListGraphs(), m_Path);
        }

        [Test]
        public void ListNodeTypes_ContainsWaitWithSecondsToWait()
        {
            var wait = GraphOps.ListNodeTypes().Single(t => t.name == "Wait (Seconds)");

            Assert.AreEqual("Unity.Behavior.WaitAction", wait.type);
            Assert.IsTrue(wait.fields.Any(f => f.name == "SecondsToWait" && f.type == "System.Single"));
        }

        [Test]
        public void ListNodeTypes_HidesTestFixtures()
        {
            Assert.IsFalse(GraphOps.ListNodeTypes().Any(t => t.category == "Tests"));
        }

        [Test]
        public void ReadGraph_RuntimeGraph_ResolvesToBehaviorGraphSubAsset()
        {
            var runtime = GraphOps.ReadGraph(m_Path).runtimeGraph;
            // fileId is signed, as in the asset YAML; GlobalObjectId spells it unsigned.

            Assert.IsTrue(GlobalObjectId.TryParse($"GlobalObjectId_V1-3-{runtime.guid}-{unchecked((ulong)runtime.fileId)}-0", out var id));
            Assert.IsInstanceOf<BehaviorGraph>(GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id));
        }

        [Test]
        public void ReadBlackboard_NewGraph_HasSelf()
        {
            Assert.IsTrue(GraphOps.ReadBlackboard(m_Path).Any(v => v.name == "Self"));
        }
    }
}
