# Behavior Bridge

Lets AI agents such as Claude Code read and edit [Unity Behavior](https://docs.unity3d.com/Packages/com.unity.behavior@latest) graphs in a running Unity Editor.
It adds a `behavior` command group to Unity's `com.unity.pipeline` package, so an agent works with `unity command behavior ...` and never edits graph YAML by hand.

## Requirements

| | Version |
| --- | --- |
| Unity | 6.0 or later (developed on 6000.5.9f1) |
| `com.unity.behavior` | 1.x, **tested with 1.0.17** |
| `com.unity.pipeline` | 1.0.0 |
| `unity` CLI | Unity's command-line tool (installed from its beta channel at the time of writing) |

Behavior Bridge calls Behavior's internal authoring API. Another Behavior version may break it: every command then prints a warning naming both versions.

## Install

1. Install the `unity` CLI (Windows PowerShell):
   ```powershell
   $env:UNITY_CLI_CHANNEL='beta'; irm https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.ps1 | iex
   ```
   macOS / Linux: `curl -fsSL https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.sh | UNITY_CLI_CHANNEL=beta bash`
2. Add the pipeline package to your project: `unity pipeline install --project-path <project>`.
3. Add this package to `Packages/manifest.json`:
   ```json
   "com.sharkadius.behavior-bridge": "https://github.com/MertKardas/behavior-bridge.git"
   ```
4. For Claude Code, add the Sharkadius marketplace once, then install the plugin with the skill that teaches the workflow:
   ```
   /plugin marketplace add MertKardas/skills
   /plugin install behavior-bridge@sharkadius
   ```
5. Open the project, then check: `unity command behavior status`.

## Commands

All run against the open Editor: `unity command behavior <command> [--flags]`. Add `--json` after `unity` for JSON output.

| Command | Flags | Does |
| --- | --- | --- |
| `status` | | Tested and installed Behavior versions |
| `list_graphs` | | Asset paths of all Behavior graphs |
| `list_node_types` | | Node types you can add, custom nodes included, with their fields |
| `list_condition_types` | | Condition types for conditional nodes, with their fields |
| `read_graph` | `--path` | Nodes (ids, types, field values, connections, conditions), Blackboard, and the runtime graph reference to assign to a `BehaviorGraphAgent` |
| `read_blackboard` | `--path` | Blackboard variables |
| `create_graph` | `--path` | New graph with an `On Start` node and a `Self` variable |
| `add_node` | `--path --type [--parent]` | Adds a node, optionally under a parent (right of its siblings: children run left to right) |
| `delete_node` | `--path --node` | Deletes a node and its connections |
| `connect` / `disconnect` | `--path --from --to [--from-port] [--to-port]` | Adds or removes an edge |
| `set_field` | `--path --node --field (--value \| --variable) [--condition]` | Writes a literal or links a Blackboard variable, on the node or one of its conditions |
| `add_condition` / `remove_condition` | `--path --node --type` / `--path --node --condition` | Conditions of Conditional Guard, Branch, Abort/Restart and Repeat While nodes |
| `add_variable` / `remove_variable` | `--path --name --type [--value]` / `--path --variable` | Blackboard variables |

### Safety

- Every write checks all its input first; on any error the graph is left untouched and the command exits non-zero.
- Writes are refused in Play Mode and while the graph has unsaved edits in the Behavior window.
- Every write is recorded in Unity's Undo history (Ctrl+Z in the Editor), rebuilds the runtime graph and saves the asset.

## Development

The repository root is the package root. Developer docs live in `Docs~/` and the Claude Code skill in `Skills~/`, folders Unity does not import.

- `Editor/Core` compiles into `Unity.Behavior.Authoring` through an assembly reference (`.asmref`), which gives it Behavior's internal API.
- `Editor/Commands` (`Sharkadius.BehaviorBridge.Editor`) holds the pipeline commands.
- Tests: add the package to a project's `testables`, then `unity command test run --mode editor --filter-type Assembly --filter Unity.Behavior.Tests.EditMode`. The test assembly uses that name because Behavior grants it internal access.

## License

MIT, see [LICENSE.md](LICENSE.md). Unity, `com.unity.behavior` and `com.unity.pipeline` are Unity Technologies' and are covered by the Unity Terms of Service; this repository contains none of their code.
