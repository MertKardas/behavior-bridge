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
    }
}
