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

        [CliGroupCommand(Group, "Behavior Bridge ve Behavior paket sürümleri.", Effect = CommandEffect.ReadOnly)]
        static ExitCode Status(CommandContext cmd) => Run(cmd, () => new
        {
            tested = BridgeInfo.TestedBehaviorVersion,
            installed = BridgeInfo.InstalledBehaviorVersion,
            warning = BridgeInfo.VersionWarning,
        });

        [CliGroupCommand(Group, "Projedeki Behavior graph asset'lerinin yolları.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ListGraphs(CommandContext cmd) => Run(cmd, GraphOps.ListGraphs);

        [CliGroupCommand(Group, "Bir graph'ın node'ları, alanları, bağlantıları ve Blackboard'u (JSON).", Effect = CommandEffect.ReadOnly)]
        static ExitCode ReadGraph(CommandContext cmd, [CliArg("path", "Graph asset yolu, ör. Assets/AI/Enemy.asset")] string path) =>
            Run(cmd, () => GraphOps.ReadGraph(path));

        [CliGroupCommand(Group, "Bir graph'ın Blackboard değişkenleri.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ReadBlackboard(CommandContext cmd, [CliArg("path", "Graph asset yolu")] string path) =>
            Run(cmd, () => GraphOps.ReadBlackboard(path));

        [CliGroupCommand(Group, "Eklenebilecek node tipleri (custom node'lar dahil) ve alanları.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ListNodeTypes(CommandContext cmd) => Run(cmd, GraphOps.ListNodeTypes);

        [CliGroupCommand(Group, "Yeni Behavior graph asset'i (Start node + Blackboard ile).", Effect = CommandEffect.Additive)]
        static ExitCode CreateGraph(CommandContext cmd, [CliArg("path", "Yeni asset yolu, ör. Assets/AI/Enemy.asset")] string path) =>
            Run(cmd, () => GraphOps.CreateGraph(path));
    }
}
