# VarusValgusLabTool — Claude Instructions

Portfolio project: real-time 2D knee valgus/varus analysis during squats,
using the Android front camera + BlazePose (Unity Inference Engine).
Unity 6000.6, URP, UI Toolkit, Input System. Target platform: Android.

## Session protocol
- At session start: read Docs/ROADMAP.md, summarize current status and next step, wait for approval.
- At milestone end: update ROADMAP.md (status, decisions, notes) in the same commit.

## Workflow
- NEVER modify files, packages or settings without explicit approval. Propose first, wait for OK.
- Talk to the owner in Spanish; write code, comments and docs in English.
- Work one milestone at a time; keep changes small and reviewable.
- Explain what and why: the owner must be able to defend every decision in an interview.
- Never commit or push without being asked. Use Conventional Commits (feat:, fix:, test:, docs:, refactor:, chore:).
- After code changes, check the Unity console for errors (Unity MCP / Pipeline) before reporting done.

## Architecture rules
- Dependency direction: App → (UI, Pose, Capture) → Core. Never the reverse.
- Core is pure C#: `noEngineReferences: true`, use System.Numerics. No UnityEngine types.
- Layer boundaries are interfaces (ICameraSource, IPoseEstimator). Wiring happens only in App (composition root).
- No singletons, no FindObjectOfType/GameObject.Find. MonoBehaviours get dependencies via [SerializeField] or the composition root.
- No magic numbers: thresholds live in ScriptableObjects under Assets/_Project/Settings, each with a source/justification comment.

## Domain conventions
- Landmarks: normalized image coordinates (0..1), origin top-left, x right, y down — after un-mirroring.
- Angles and distances are computed in isotropic space: convert with `ImageSpace.ToIsotropic` (x × width/height) first. Never measure geometry directly on normalized coordinates.
- Left/Right always means the SUBJECT's anatomical side, never screen side.
- Angles in degrees in public APIs. FPPA sign: valgus = positive, varus = negative.
- Distances are normalized by hip width (scale-invariant).
- Frames with landmark visibility below threshold are not evaluated.
- The app is a screening/demo tool, NOT a medical device — keep the disclaimer.

## Code style
- Namespaces: VarusValgus.<Layer>. One public type per file.
- Private fields `_camelCase`; `[SerializeField] private` instead of public fields.
- XML docs on public Core APIs; formulas referenced in Docs/metrics.md.

## Performance (per-frame hot path)
- No allocations in Update/per-frame code (no LINQ, no new arrays/lists).
- Dispose Tensors and Workers; use async GPU readback, never block the main thread.
- Target: 30 fps on a mid-range Android device.

## Testing
- Every Core formula has EditMode tests, including hand-calculated cases and edge cases
  (collinear points, zero hip width, low confidence).
- Pipeline tests use the recorded clips in Assets/_Project/Media/TestClips (deterministic).
- Tests must pass before proposing a commit.

## Unity / Git specifics
- Do not edit .meta files manually; do not touch ProjectSettings without approval.
- .onnx, video and image files go through Git LFS. Never commit Library/, Temp/, Logs/, UserSettings/.
- Update Docs/architecture.md when the architecture changes.
