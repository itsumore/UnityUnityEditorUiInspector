# Validation Report

## Environment

- Unity: 2022.3.22f1
- Target package: `com.codex.unity-editor-ui-inspector` 0.1.0
- Reference integration: VRC SDK 3.10.4 in the source validation project

## Results

The source prototype was exercised in Unity with VRC SDK loaded. One passive scan found 7 EditorWindows, 5 currently visible windows, 25 UI Toolkit elements, 177 IMGUI draw instructions, and 51 candidate controls. Without a VRC-specific adapter it identified UI Toolkit controls in Authentication, Builder, Content Manager, and Settings, plus IMGUI text inputs and Sign In/Sign up controls. A representative selector was `VRC.SDKBase.Editor|AccountWindowGUI|Button|Sign In|0`, with screen rectangle `(602.33, 332, 320, 18)` and a source frame at `VRCSdkControlPanelAccount.cs:229`.

## Verification performed for this repository

- [x] Unity 2022.3.22f1 batchmode import and compilation of the standalone validation project.
- [x] Package assembly generated at `Library/ScriptAssemblies/Codex.UnityEditorUiInspector.Editor.dll` with no `error CS` or compilation-failure entries.
- [ ] Menu window smoke test in the standalone validation project. This still requires an interactive editor session.
- [x] Source integration behavior documented from the VRC SDK run above.

## Known limitations

- IMGUI data is a draw-call snapshot and has no persistent control object.
- Unity internal debugger reflection can break on editor upgrades.
- Hidden dock tabs have structural metadata only; their IMGUI capture is skipped.
- Selector stability is limited to a single scan and layout state.
