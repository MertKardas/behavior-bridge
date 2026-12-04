# Changelog

## [0.2.0] - 2026-12-04

First public release.

### Commands

- Read: `status`, `list_graphs`, `read_graph`, `read_blackboard`, `list_node_types`, `list_condition_types`.
- Write: `create_graph`, `add_node`, `delete_node`, `connect`, `disconnect`, `add_variable`, `remove_variable`, `set_field`, `add_condition`, `remove_condition`.
- `read_graph` returns each node's conditions and the runtime graph reference (`guid`, `fileId`) that `BehaviorGraphAgent.m_Graph` needs.

### Safety

- Every write validates its input first and leaves the graph untouched on error.
- Writes are refused in Play Mode and while the graph has unsaved edits in the Behavior window.
- One Undo step per write; the runtime graph is rebuilt and the asset saved.
- `add_node` and `connect` place a new child right of its siblings, because Behavior runs siblings in left-to-right order.

### Claude Code

- `behavior-bridge` plugin with a skill that teaches the workflow, conditions, custom nodes and running the graph.
