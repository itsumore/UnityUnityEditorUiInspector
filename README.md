# Unity Editor UI Inspector

Unity Editor UI Inspector is a package that exposes visible Unity Editor UI as structured, machine-readable data for AI-assisted workflows. It is designed for third-party Unity plugins, custom EditorWindows, and Inspector/property panels whose controls are difficult to target reliably through screenshots or pixel coordinates.

The inspector passively enumerates existing windows, reads UI Toolkit elements, and captures short-lived IMGUI draw instructions with inferred control types, labels, bounds, and source stack frames. It does not open plugin windows, change dock tabs, click controls, or mutate project content during a scan.

## Project status

This repository contains the 0.1.0 proof-of-concept package and its validation project. The current implementation targets Unity 2022.3 and uses reflection over Unity's internal `GUIViewDebuggerHelper` for IMGUI snapshots. Internal Unity APIs may change between editor versions.

## Install locally

Add the package through Unity Package Manager using the repository's `package` folder as a local package. Open `Window > Analysis > Editor UI Inspector`, then run a scan. Results are written to `Library/EditorUiInspector/latest-scan.json`.

## AI-facing contract

The JSON artifact contains stable-enough selectors, semantic control kinds, display text, enabled/displayed state where available, local and screen rectangles, and source method/file hints. Selectors are identifiers for a scan snapshot, not a promise that a control object remains alive after the repaint that produced it.

## Documentation

- [Product requirements](docs/PRD.md)
- [Requirements](docs/requirements.md)
- [Design](docs/design.md)
- [Tasks](docs/tasks.md)
- [Acceptance criteria](docs/acceptance.md)
- [Constitution](docs/constitution.md)
- [Specification methodology](docs/spec-methodology.md)
- [Validation report](docs/validation-report.md)
- [Change log](docs/change-log.md)

## License

MIT. See [LICENSE](LICENSE).
