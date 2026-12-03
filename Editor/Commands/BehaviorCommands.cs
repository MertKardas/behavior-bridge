using System;
using Unity.Pipeline.Commands;

namespace Sharkadius.BehaviorBridge
{
    static class BehaviorCommands
    {
        const string Group = "behavior";

        static ExitCode Run(CommandContext cmd, Func<object> op)
        {
            try
            {
                var result = op();
                if (BridgeInfo.VersionWarning is { } warning) cmd.Log.Warning(warning);
                cmd.Result.Write(result);
                return ExitCode.Success;
            }
            catch (BridgeException e)
            {
                cmd.Log.Error(e.Message);
                return ExitCode.InvalidUsage;
            }
        }

        [CliGroupCommand(Group, "Behavior Bridge's tested and the installed com.unity.behavior versions.", Effect = CommandEffect.ReadOnly)]
        static ExitCode Status(CommandContext cmd) => Run(cmd, () => BridgeInfo.VersionWarning is { } warning
            ? new { tested = BridgeInfo.TestedBehaviorVersion, installed = BridgeInfo.InstalledBehaviorVersion, warning }
            : (object)new { tested = BridgeInfo.TestedBehaviorVersion, installed = BridgeInfo.InstalledBehaviorVersion });

        [CliGroupCommand(Group, "Asset paths of the project's Behavior graphs.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ListGraphs(CommandContext cmd) => Run(cmd, () =>
        {
            var graphs = GraphOps.ListGraphs();
            // An empty list prints nothing; say so on stderr (Info is hidden by default) so the result stays a list of paths.
            if (graphs.Count == 0) cmd.Log.Warning("No Behavior graphs in this project. Create one with: unity command behavior create_graph --path Assets/.../Name.asset");
            return graphs;
        });

        [CliGroupCommand(Group, "A graph's nodes, fields, conditions, connections, Blackboard and runtime graph reference.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ReadGraph(CommandContext cmd,
            [CliArg("path", "Graph asset path, e.g. Assets/AI/Enemy.asset", Required = true)] string path) =>
            Run(cmd, () => GraphOps.ReadGraph(path));

        [CliGroupCommand(Group, "A graph's Blackboard variables.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ReadBlackboard(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path) =>
            Run(cmd, () => GraphOps.ReadBlackboard(path));

        [CliGroupCommand(Group, "Node types you can add, custom nodes included, with their fields.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ListNodeTypes(CommandContext cmd) => Run(cmd, GraphOps.ListNodeTypes);

        [CliGroupCommand(Group, "Condition types for conditional nodes, custom conditions included, with their fields.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ListConditionTypes(CommandContext cmd) => Run(cmd, GraphOps.ListConditionTypes);

        [CliGroupCommand(Group, "New Behavior graph asset, with an On Start node and a Blackboard.", Effect = CommandEffect.Additive)]
        static ExitCode CreateGraph(CommandContext cmd,
            [CliArg("path", "New asset path, e.g. Assets/AI/Enemy.asset; the folder must exist", Required = true)] string path) =>
            Run(cmd, () => GraphOps.CreateGraph(path));

        [CliGroupCommand(Group, "Add a node by display name or full type name; with --parent it is connected under that node, right of its siblings.", Effect = CommandEffect.Additive)]
        static ExitCode AddNode(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("type", "Node type: a name from list_node_types or a full type name", Required = true)] string type,
            [CliArg("parent", "Id of the node to connect it under")] string parent = null) =>
            Run(cmd, () => GraphOps.AddNode(path, type, parent));

        [CliGroupCommand(Group, "Delete a node and its connections (not the Start node).", Effect = CommandEffect.Destructive)]
        static ExitCode DeleteNode(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("node", "Id of the node to delete", Required = true)] string node) =>
            Run(cmd, () => { GraphOps.DeleteNode(path, node); return GraphOps.ReadGraph(path); });

        [CliGroupCommand(Group, "Connect two nodes: from's output port -> to's input port. The new child goes right of its siblings.", Effect = CommandEffect.Idempotent)]
        static ExitCode Connect(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("from", "Parent node id", Required = true)] string from,
            [CliArg("to", "Child node id", Required = true)] string to,
            [CliArg("from-port", "Output port of the parent")] string fromPort = "OutputPort",
            [CliArg("to-port", "Input port of the child")] string toPort = "InputPort") =>
            Run(cmd, () => { GraphOps.Connect(path, from, to, fromPort, toPort); return GraphOps.ReadGraph(path); });

        [CliGroupCommand(Group, "Remove the connection between two nodes.", Effect = CommandEffect.Destructive)]
        static ExitCode Disconnect(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("from", "Parent node id", Required = true)] string from,
            [CliArg("to", "Child node id", Required = true)] string to,
            [CliArg("from-port", "Output port of the parent")] string fromPort = "OutputPort",
            [CliArg("to-port", "Input port of the child")] string toPort = "InputPort") =>
            Run(cmd, () => { GraphOps.Disconnect(path, from, to, fromPort, toPort); return GraphOps.ReadGraph(path); });

        [CliGroupCommand(Group, "Add a Blackboard variable. Types: int, float, bool, string, Vector2, Vector3, GameObject, Transform, or an enum's full type name.", Effect = CommandEffect.Additive)]
        static ExitCode AddVariable(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("name", "Variable name", Required = true)] string name,
            [CliArg("type", "Variable type", Required = true)] string type,
            [CliArg("value", "Initial value; vectors \"x,y[,z]\", objects as an asset path")] string value = null) =>
            Run(cmd, () => GraphOps.AddVariable(path, name, type, value));

        [CliGroupCommand(Group, "Remove a Blackboard variable (refused while a node or condition field uses it).", Effect = CommandEffect.Destructive)]
        static ExitCode RemoveVariable(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("variable", "Variable id", Required = true)] string variable) =>
            Run(cmd, () => { GraphOps.RemoveVariable(path, variable); return GraphOps.ReadBlackboard(path); });

        [CliGroupCommand(Group, "Write a literal to a node field (--value) or link a Blackboard variable to it (--variable); with --condition, a field of that condition.", Effect = CommandEffect.Idempotent)]
        static ExitCode SetField(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("node", "Node id", Required = true)] string node,
            [CliArg("field", "Field name, as read_graph / list_node_types / list_condition_types show it", Required = true)] string field,
            [CliArg("value", "Literal; vectors \"x,y[,z]\", objects as an asset path")] string value = null,
            [CliArg("variable", "Id of the Blackboard variable to link")] string variable = null,
            [CliArg("condition", "Index of the node's condition whose field to write (from 0)")] int condition = -1) =>
            Run(cmd, () => GraphOps.SetField(path, node, field, value, variable, condition < 0 ? null : condition));

        [CliGroupCommand(Group, "Add a condition to a conditional node (Conditional Guard, Conditional Branch, Abort/Restart...); fill its fields with set_field --condition.", Effect = CommandEffect.Additive)]
        static ExitCode AddCondition(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("node", "Id of the conditional node", Required = true)] string node,
            [CliArg("type", "Condition type: a name from list_condition_types or a full type name", Required = true)] string type) =>
            Run(cmd, () => GraphOps.AddCondition(path, node, type));

        [CliGroupCommand(Group, "Remove a condition from a conditional node.", Effect = CommandEffect.Destructive)]
        static ExitCode RemoveCondition(CommandContext cmd,
            [CliArg("path", "Graph asset path", Required = true)] string path,
            [CliArg("node", "Id of the conditional node", Required = true)] string node,
            [CliArg("condition", "Index of the condition to remove (from 0)", Required = true)] int condition) =>
            Run(cmd, () => GraphOps.RemoveCondition(path, node, condition));
    }
}
