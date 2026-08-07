# Constitution

## Principles

1. **AI-first semantics:** expose structure, meaning, and provenance before pixels.
2. **Passive by default:** observation must not open, select, click, or mutate plugin UI.
3. **Evidence over guesses:** inferred control kinds must remain traceable to UI Toolkit types, styles, or stack frames.
4. **Bounded and privacy-aware data:** redact field values, cap untrusted strings, and document source-path exposure.
5. **Version honesty:** internal Unity APIs are optional capabilities and every compatibility assumption is explicit.
6. **Re-scan after mutation:** snapshots and selectors are ephemeral and must not be presented as persistent handles.

## Change rule

Any change that adds interaction, expands data collection, changes selector semantics, or relies on a new internal Unity API must update requirements, design, acceptance criteria, and the validation report before release.
