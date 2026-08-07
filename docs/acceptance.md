# Acceptance Criteria

## A. Package and installation

- Unity 2022.3 imports `package` as a local package without compiler errors.
- The menu item `Window/Analysis/Editor UI Inspector` opens the tool window.

## B. Passive discovery

- Starting a scan does not open a previously closed plugin window.
- Starting a scan does not change the active dock tab or invoke a plugin button callback.
- The inspector window itself is absent from the result.

## C. Structural output

- `latest-scan.json` is valid JSON and includes Unity version, project path, window counts, and per-window metadata.
- UI Toolkit controls include a tree path and local/screen rectangles.
- Visible IMGUI windows include draw instructions or an explicit capture status.
- At least one actionable control has a non-empty kind and deterministic selector.
- Text/password field values are redacted.

## D. AI usability

- A consumer can locate a known control using selector, kind, and text without loading a screenshot.
- After a layout-changing action, a new scan can be requested and produces a fresh artifact.

## E. Failure behavior

- Missing internal debugger members produce `debugger-unavailable` or a bounded per-window failure, not an unhandled editor update exception.
- A scan timeout unsubscribes its update callback and invokes completion exactly once.
