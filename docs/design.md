# Design

## Architecture

```text
EditorUiInspectorWindow
          |
          v
    EditorUiScanner.Start
          |
          +--> Resources.FindObjectsOfTypeAll<EditorWindow>
          +--> EditorUiCapture.CaptureUiToolkit
          +--> GUIViewDebuggerHelper (reflection)
          v
   EditorUiScanResult model
          |
          +--> callback for AI bridge
          +--> Library/EditorUiInspector/latest-scan.json
```

## Scan lifecycle

1. Snapshot loaded EditorWindows and filter out the inspector window and windows without a parent view.
2. Capture UI Toolkit immediately from each window's root visual element.
3. For the actual visible view, start the internal IMGUI debugger, request a repaint, wait briefly, and read draw instructions.
4. Stop the debugger, classify controls, create occurrence-qualified selectors, and continue to the next window.
5. Serialize the aggregate result and invoke the completion callback.

## Data model

`EditorUiWindowSnapshot` owns UI Toolkit elements, IMGUI instructions, and the normalized `EditorUiControl[]` index. Every control has a source (`UIToolkit` or `IMGUI`), kind, selector, optional text, state knowledge, local rectangle, and screen rectangle. IMGUI controls additionally carry source assembly/method/file/line when Unity exposes stack frames.

## Selector strategy

Selectors are intentionally human-readable and deterministic inside one scan. A typical IMGUI selector is:

```text
VRC.SDKBase.Editor|AccountWindowGUI|Button|Sign In|0
```

Selectors are not persistent IDs. Consumers should rescan after actions that may change layout, selection, docking, or window contents.

## Safety and privacy

The scanner only reads loaded editor objects and debugger output. It never invokes plugin callbacks. Text and tooltips are bounded; values rendered by text/password field styles are replaced with `<redacted-field-value>`. Source paths may still reveal local filesystem structure and should be treated as diagnostic data.

## Compatibility

The package declares Unity 2022.3. UI Toolkit uses public APIs. IMGUI capture relies on reflection over editor-internal types and degrades to `debugger-unavailable` when those members are absent or changed.
