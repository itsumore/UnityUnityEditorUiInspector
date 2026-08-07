# Product Requirements Document

## 1. Product

**Name:** Unity Editor UI Inspector  
**Version:** 0.1.0  
**Owner:** Codex  
**Status:** Proof of concept for controlled validation

## 2. Purpose

Provide an AI agent with a structured view of the currently available Unity Editor interface so it can understand and select controls in arbitrary Unity extensions. The primary targets are custom plugin EditorWindows and Inspector/property panels containing custom buttons, toggles, fields, choices, sliders, foldouts, and scroll areas. The product exists to reduce dependence on screenshots, OCR, image matching, and brittle absolute mouse coordinates.

## 3. Users and jobs

The main user is an AI automation layer operating Unity on behalf of a developer or technical artist. It needs to answer questions such as “which plugin control is the sign-in button?”, “where is the custom build option?”, and “which property field is editable?” using names, types, source hints, and rectangles.

## 4. Goals

- Discover existing visible EditorWindows without opening or selecting plugin windows.
- Represent UI Toolkit trees and IMGUI draw instructions in JSON.
- Infer actionable control kinds and provide deterministic selectors within one scan.
- Include screen rectangles for a downstream input adapter when a physical click is required.
- Redact text field values and avoid changing project state during inspection.

## 5. Non-goals

- A universal click executor or an AI planning model.
- Persistent handles to IMGUI controls across repaints.
- Guaranteed support for every Unity version or internal debugger API.
- Replacing accessibility APIs, semantic plugin integrations, or image recognition in cases where no structural metadata exists.
- Inspecting or modifying runtime game UI.

## 6. Success measures

On the validation project and a real VRC SDK project, a scan completes without opening plugin UI and produces a JSON artifact containing window metadata, actionable controls, rectangles, and source hints. A downstream agent can identify a known control by selector without screenshot analysis.

## 7. Constraints and risks

Unity's IMGUI debugger is internal and version-sensitive. IMGUI controls are draw-call snapshots; a selector can become stale after layout changes. Hidden dock tabs may expose UI Toolkit metadata but cannot provide a reliable IMGUI frame until visible. These limitations must be surfaced in every artifact and validation report.
