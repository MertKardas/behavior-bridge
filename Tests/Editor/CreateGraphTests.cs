using System.Linq;
using NUnit.Framework;
using Unity.Behavior;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class CreateGraphTests
    {
        [TearDown] public void TearDown() => TestGraphs.Cleanup();

        [Test]
        public void CreateGraph_HasSingleStartNodeAndRuntimeGraph()
        {
            var path = TestGraphs.Create("Created");

            var dto = GraphOps.ReadGraph(path);

            Assert.AreEqual(1, dto.nodes.Count(n => n.type == "Unity.Behavior.Start"));
            Assert.IsNotNull(BehaviorAuthoringGraph.GetOrCreateGraph(TestGraphs.Load(path)));
        }

        [Test]
        public void CreateGraph_ExistingPath_Throws()
        {
            var path = TestGraphs.Create("Existing");
            var e = Assert.Throws<BridgeException>(() => GraphOps.CreateGraph(path));
            StringAssert.Contains("already exists", e.Message);
        }

        [Test]
        public void CreateGraph_OutsideAssets_Throws()
        {
            Assert.Throws<BridgeException>(() => GraphOps.CreateGraph("Packages/x.asset"));
            Assert.Throws<BridgeException>(() => GraphOps.CreateGraph("Assets/x.txt"));
            Assert.Throws<BridgeException>(() => GraphOps.CreateGraph("Assets/NoSuchFolder/x.asset"));
        }
    }
}
