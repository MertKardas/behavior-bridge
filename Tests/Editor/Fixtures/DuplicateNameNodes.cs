using System;
using Unity.Behavior;
using Unity.Properties;
using Action = Unity.Behavior.Action;

// Two node types sharing one display name, so add_node by name must be ambiguous.
namespace Sharkadius.BehaviorBridge.Tests.FixturesA
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Bridge Test Duplicate", category: "Tests", id: "5b0a3b1e0c6a4f7e9d2a6c1b8e4f0a11")]
    internal partial class DuplicateNode : Action { }
}

namespace Sharkadius.BehaviorBridge.Tests.FixturesB
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Bridge Test Duplicate", category: "Tests", id: "5b0a3b1e0c6a4f7e9d2a6c1b8e4f0a22")]
    internal partial class DuplicateNode : Action { }
}
