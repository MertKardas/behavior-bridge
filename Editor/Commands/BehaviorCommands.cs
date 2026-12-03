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

        [CliGroupCommand(Group, "Koşullu node'lara eklenebilecek koşul tipleri (custom koşullar dahil) ve alanları.", Effect = CommandEffect.ReadOnly)]
        static ExitCode ListConditionTypes(CommandContext cmd) => Run(cmd, GraphOps.ListConditionTypes);

        [CliGroupCommand(Group, "Yeni Behavior graph asset'i (Start node + Blackboard ile).", Effect = CommandEffect.Additive)]
        static ExitCode CreateGraph(CommandContext cmd, [CliArg("path", "Yeni asset yolu, ör. Assets/AI/Enemy.asset")] string path) =>
            Run(cmd, () => GraphOps.CreateGraph(path));

        [CliGroupCommand(Group, "Node ekle (görünen ad ya da tam tip adı); --parent verilirse onun çıkış portuna bağlanır.", Effect = CommandEffect.Additive)]
        static ExitCode AddNode(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("type", "Node tipi: list_node_types'taki ad ya da tam tip adı")] string type,
            [CliArg("parent", "Altına bağlanacak node'un id'si")] string parent = null) =>
            Run(cmd, () => GraphOps.AddNode(path, type, parent));

        [CliGroupCommand(Group, "Node'u ve bağlantılarını sil (Start silinemez).", Effect = CommandEffect.Destructive)]
        static ExitCode DeleteNode(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("node", "Silinecek node'un id'si")] string node) =>
            Run(cmd, () => { GraphOps.DeleteNode(path, node); return GraphOps.ReadGraph(path); });

        [CliGroupCommand(Group, "İki node'u bağla: from'un çıkış portu -> to'nun giriş portu.", Effect = CommandEffect.Idempotent)]
        static ExitCode Connect(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("from", "Kaynak node id")] string from,
            [CliArg("to", "Hedef node id")] string to,
            [CliArg("from-port", "Kaynak çıkış portu")] string fromPort = "OutputPort",
            [CliArg("to-port", "Hedef giriş portu")] string toPort = "InputPort") =>
            Run(cmd, () => { GraphOps.Connect(path, from, to, fromPort, toPort); return GraphOps.ReadGraph(path); });

        [CliGroupCommand(Group, "İki node arasındaki bağlantıyı kaldır.", Effect = CommandEffect.Destructive)]
        static ExitCode Disconnect(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("from", "Kaynak node id")] string from,
            [CliArg("to", "Hedef node id")] string to,
            [CliArg("from-port", "Kaynak çıkış portu")] string fromPort = "OutputPort",
            [CliArg("to-port", "Hedef giriş portu")] string toPort = "InputPort") =>
            Run(cmd, () => { GraphOps.Disconnect(path, from, to, fromPort, toPort); return GraphOps.ReadGraph(path); });

        [CliGroupCommand(Group, "Blackboard değişkeni ekle. Tipler: int, float, bool, string, Vector2, Vector3, GameObject, Transform ya da bir enum'un tam adı.", Effect = CommandEffect.Additive)]
        static ExitCode AddVariable(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("name", "Değişken adı")] string name,
            [CliArg("type", "Değişken tipi")] string type,
            [CliArg("value", "Başlangıç değeri; vektörler \"x,y[,z]\", nesneler asset yolu")] string value = null) =>
            Run(cmd, () => GraphOps.AddVariable(path, name, type, value));

        [CliGroupCommand(Group, "Blackboard değişkenini sil (bir alana bağlıysa reddedilir).", Effect = CommandEffect.Destructive)]
        static ExitCode RemoveVariable(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("variable", "Değişkenin id'si")] string variable) =>
            Run(cmd, () => { GraphOps.RemoveVariable(path, variable); return GraphOps.ReadBlackboard(path); });

        [CliGroupCommand(Group, "Node alanına sabit değer yaz (--value) ya da Blackboard değişkeni bağla (--variable).", Effect = CommandEffect.Idempotent)]
        static ExitCode SetField(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("node", "Node id")] string node,
            [CliArg("field", "Alan adı (read_graph / list_node_types'taki)")] string field,
            [CliArg("value", "Sabit değer; vektörler \"x,y[,z]\", nesneler asset yolu")] string value = null,
            [CliArg("variable", "Bağlanacak Blackboard değişkeninin id'si")] string variable = null,
            [CliArg("condition", "Verilirse node'un bu sıradaki koşulunun alanı yazılır (0'dan sayılır)")] int condition = -1) =>
            Run(cmd, () => GraphOps.SetField(path, node, field, value, variable, condition < 0 ? null : condition));

        [CliGroupCommand(Group, "Koşullu node'a (Conditional Guard, Conditional Branch, Abort/Restart...) koşul ekle; alanlarını set_field --condition ile yaz.", Effect = CommandEffect.Additive)]
        static ExitCode AddCondition(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("node", "Koşullu node'un id'si")] string node,
            [CliArg("type", "Koşul tipi: list_condition_types'taki ad ya da tam tip adı")] string type) =>
            Run(cmd, () => GraphOps.AddCondition(path, node, type));

        [CliGroupCommand(Group, "Koşullu node'dan bir koşulu sil.", Effect = CommandEffect.Destructive)]
        static ExitCode RemoveCondition(CommandContext cmd,
            [CliArg("path", "Graph asset yolu")] string path,
            [CliArg("node", "Koşullu node'un id'si")] string node,
            [CliArg("condition", "Silinecek koşulun sırası (0'dan sayılır)")] int condition) =>
            Run(cmd, () => GraphOps.RemoveCondition(path, node, condition));
    }
}
