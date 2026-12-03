using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sharkadius.BehaviorBridge.Tests
{
    public class WriteGuardTests
    {
        string m_Path;

        [SetUp] public void SetUp() => m_Path = TestGraphs.Create("WriteGuard");
        [TearDown] public void TearDown() => TestGraphs.Cleanup();

        [Test]
        public void Write_RefusesWhenGraphHasOutstandingChanges()
        {
            TestGraphs.Load(m_Path).HasOutstandingChanges = true;
            var mutated = false;

            var e = Assert.Throws<BridgeException>(() => GraphOps.Write(m_Path, "test", null, _ => mutated = true));

            StringAssert.Contains("kaydedilmemiş", e.Message);
            Assert.IsFalse(mutated);
        }

        [Test]
        public void Write_ValidateThrows_MutateNotCalled_AssetUnchanged()
        {
            var before = File.ReadAllBytes(m_Path);
            var mutated = false;

            Assert.Throws<BridgeException>(() => GraphOps.Write(m_Path, "test",
                _ => throw new BridgeException("bad input"), _ => mutated = true));

            Assert.IsFalse(mutated);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(m_Path));
        }

        [Test]
        public void Write_Success_SavesAndClearsOutstanding()
        {
            var mutated = false;

            GraphOps.Write(m_Path, "test", null, g =>
            {
                g.Nodes[0].Position += UnityEngine.Vector2.right;
                mutated = true;
            });

            Assert.IsTrue(mutated);
            Assert.IsFalse(TestGraphs.Load(m_Path).HasOutstandingChanges);
        }

        [Test]
        public void Write_MutateThrows_RevertsAndUnlocks()
        {
            var before = TestGraphs.Load(m_Path).Nodes[0].Position;

            Assert.Throws<System.InvalidOperationException>(() => GraphOps.Write(m_Path, "test", null, g =>
            {
                g.Nodes[0].Position += UnityEngine.Vector2.right * 50;
                throw new System.InvalidOperationException("custom node ctor failed");
            }));

            var graph = TestGraphs.Load(m_Path);
            Assert.AreEqual(before, graph.Nodes[0].Position);
            Assert.IsFalse(graph.HasOutstandingChanges);
            Assert.DoesNotThrow(() => GraphOps.Write(m_Path, "next", null, _ => { }));
        }

        [Test]
        public void Write_TwoWrites_OneUndoRevertsOnlyTheLast()
        {
            var first = GraphOps.AddNode(m_Path, "Sequence");
            var second = GraphOps.AddNode(m_Path, "Sequence");

            UnityEditor.Undo.PerformUndo();

            var ids = TestGraphs.Load(m_Path).Nodes.Select(n => n.ID.ToString()).ToList();
            CollectionAssert.Contains(ids, first.id);
            CollectionAssert.DoesNotContain(ids, second.id);
        }

        [Test]
        public void Load_UnknownPath_Throws()
        {
            var e = Assert.Throws<BridgeException>(() => GraphOps.Load("Assets/Nope.asset"));
            StringAssert.Contains("Assets/Nope.asset", e.Message);
        }
    }
}
