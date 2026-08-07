# Requirements

## Functional requirements

| ID | Requirement | Priority |
|---|---|---|
| FR-01 | Enumerate loaded EditorWindow instances and record title, type, assembly, visibility, focus, and window rectangle. | Must |
| FR-02 | Exclude the inspector's own window from results. | Must |
| FR-03 | Traverse each window's UI Toolkit tree and record path, type, name, text, tooltip, classes, state, and bounds. | Must |
| FR-04 | Capture IMGUI draw instructions for an actually visible window when Unity's debugger helper is available. | Must |
| FR-05 | Infer at least Button, Toggle, TextInput, Slider, Scrollbar, Choice, Foldout, and ScrollView where evidence exists. | Must |
| FR-06 | Produce a deterministic selector containing source hint, kind, text, and occurrence within the scan. | Must |
| FR-07 | Record local and screen rectangles, converting window-relative coordinates to editor screen coordinates. | Must |
| FR-08 | Redact text/password field values in the serialized result. | Must |
| FR-09 | Write the latest successful result to `Library/EditorUiInspector/latest-scan.json`. | Must |
| FR-10 | Expose a public asynchronous scan entry point and completion callback. | Should |
| FR-11 | Never open plugin windows, switch dock tabs, click controls, or alter project content during a scan. | Must |

## Quality requirements

- Scan failure must be represented as a result with a bounded diagnostic rather than leaving the editor update loop subscribed.
- Internal API failures must be isolated per window where possible.
- JSON must be readable by an external process without Unity assemblies.
- Documentation must state version assumptions, stale-selector behavior, and privacy limitations.

## Acceptance mapping

Detailed observable checks are in [acceptance.md](acceptance.md). Implementation work is tracked in [tasks.md](tasks.md).
