---
name: behavior-bridge
description: Read and edit Unity Behavior graphs (com.unity.behavior) in a running Unity Editor - list graphs and node types, add/delete/connect nodes, set node fields, add conditions to Conditional Guard / Branch nodes, manage Blackboard variables. Use when the user asks to build, change, inspect or explain a Behavior Graph / behavior tree / enemy or NPC AI graph in a Unity project that has the com.sharkadius.behavior-bridge package.
---

# Behavior Bridge

Unity Behavior graphs are edited through `unity command behavior <command>` against the open Editor.
Never edit graph `.asset` YAML by hand: it holds serialized references, port back-links and a generated runtime graph.

## Before you start

1. `unity status` must show the project's Editor as `ready`. If not: `unity open <project> --until-ready`.
2. `unity command behavior status` - prints the tested and installed Behavior versions. A `warning` means the installed
   `com.unity.behavior` differs from the tested one: tell the user, then continue carefully.
3. Do not put behavior write commands in a transactional `job batch`: each write saves the asset at once, so a batch rollback cannot undo it on disk. Run them one by one.
4. Writes are refused in Play Mode and when the graph has unsaved edits in the Behavior window - ask the user to save there first.

## Workflow

1. **Discover:** `list_graphs`, then `list_node_types` (names, full type names, fields and their value types).
2. **Read:** `read_graph --path <asset>` - nodes with `id`, `type`, `name`, `fields`, `ports` (connections as `<nodeId>:<port>`),
   `conditions` on conditional nodes, the Blackboard, and `runtimeGraph` (see "Running the graph").
3. **Edit** with the commands below. Use node ids from the last `read_graph`. `add_node`, `set_field`, `add_condition` and
   `remove_condition` return the changed node; `add_variable` the new variable; `delete_node`, `connect` and `disconnect`
   the whole graph; `remove_variable` the Blackboard.
4. **Verify:** `read_graph` again and check the result matches the request. Tell the user what changed.

Add `--json` before `command` (`unity --json command behavior ...`) for machine-readable output.

## Commands

| Command | Flags | Notes |
| --- | --- | --- |
| `status` | | Versions and compatibility warning |
| `list_graphs` | | Asset paths of every Behavior graph |
| `list_node_types` | | Includes the project's custom nodes |
| `list_condition_types` | | Conditions for conditional nodes, custom ones included |
| `read_graph` | `--path` | |
| `read_blackboard` | `--path` | |
| `create_graph` | `--path Assets/.../Name.asset` | Folder must exist; starts with an `On Start` node and a `Self` variable |
| `add_node` | `--path --type [--parent <id>]` | `--type` is a display name (`Wait (Seconds)`) or full type name; with `--parent` it is connected under that node |
| `delete_node` | `--path --node <id>` | The Start node cannot be deleted |
| `connect` / `disconnect` | `--path --from <id> --to <id> [--from-port OutputPort] [--to-port InputPort]` | Parent output -> child input |
| `set_field` | `--path --node <id> --field <name> (--value <v> \| --variable <id>) [--condition <index>]` | Exactly one of value / variable; with `--condition` it writes that condition's field |
| `add_condition` | `--path --node <id> --type <condition>` | Appends a condition to a conditional node |
| `remove_condition` | `--path --node <id> --condition <index>` | |
| `add_variable` | `--path --name --type [--value]` | Types: int, float, bool, string, Vector2, Vector3, GameObject, Transform, or an enum's full name |
| `remove_variable` | `--path --variable <id>` | Refused while a node or condition field uses it, and for `Self` |

Value formats: numbers with `.` as decimal separator; vectors `x,y` or `x,y,z`; enums by member name;
GameObject/Transform as an asset path (graphs cannot reference scene objects).

Children of a node run left to right (Behavior orders them by x). `add_node --parent` and `connect` place a new child
right of its siblings, so add children in execution order.

## Conditions

Conditional Guard, Conditional Branch, Abort/Restart and Repeat While nodes do nothing until they have a condition.
1. `add_condition --node <id> --type "Variable Comparison"` (names from `list_condition_types`). The node's
   `conditions` list in `read_graph` shows it; its index (from 0) is the `--condition` value.
2. Fill its fields with `set_field --condition <index>`. For `Variable Comparison`: link `Variable` first
   (`--variable <id>`), then `Operator` (`Equal`, `NotEqual`, `Greater`, `Lower`, `GreaterOrEqual`, `LowerOrEqual`),
   then `ComparisonValue`, whose type follows the linked variable. A field of type `Unity.Behavior.BlackboardVariable`
   accepts a variable of any type.

Behavior itself switches `Conditional Guard (Action)` to `(Modifier)` and back depending on where it sits; re-read the node type.

## Running the graph

A `BehaviorGraphAgent` runs the runtime graph stored inside the asset, not the asset itself: setting its `m_Graph` from
the asset path leaves it empty. Use the `runtimeGraph` reference from `read_graph`:
`unity command component set_field --target <agent> --field m_Graph --value '{"guid":"<guid>","fileId":<fileId>}'`,
then `component get_fields` to check it is not null.

## Missing node type

If no node in `list_node_types` does what the user needs, write a custom node as C# in the project
(`[Serializable, GeneratePropertyBag]`, `[NodeDescription(name:, story:, category:, id: <new 32-hex guid>)]`, a
`partial class` deriving from `Unity.Behavior.Action` or `Condition`, fields as `[SerializeReference] public BlackboardVariable<T>`),
then `unity recompile` and check `list_node_types` shows it before adding it.

## Errors

A failed command exits non-zero, prints the reason, and leaves the graph unchanged. Common ones:
unknown or ambiguous node type (use the full type name), node/port/variable id not found (re-run `read_graph`),
value cannot be converted to the field type, Play Mode, unsaved changes in the Behavior window.
