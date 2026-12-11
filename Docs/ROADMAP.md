# Roadmap — VarusValgusLabTool

## Current status
- **Last completed:** Step 1 — Core biomechanics + tests (commits b733ba7 → this commit)
- **In progress:** —
- **Next action:** Step 2 — Capture: `ICameraSource`, `VideoFileSource`, main scene
- **Blockers / notes:**
  - Unity console clean (0 errors, 0 warnings) as of 2026-12-10.
  - `Assets/Scenes/SampleScene.unity` is still the template scene; replace it with `_Project/Scenes/Main.unity` in Step 2.
  - Folders contain `.gitkeep` placeholders; delete each one when the folder gets real content.

## Decisions log
| Date | Decision | Reason |
|---|---|---|
| 2026-12-10 | Android only | Owner's device; iOS needs a Mac |
| 2026-12-10 | BlazePose via Unity Inference Engine 2.6.1 | 33 landmarks + visibility, heel/foot points, official Unity sample, no native plugins |
| 2026-12-10 | UI Toolkit (+ Painter2D for skeleton) | Modern Unity UI system |
| 2026-12-10 | Git + GitHub (LFS for models/media) | Recruiter visibility |
| 2026-12-10 | Session export postponed to Step 9 | Focus on core first |
| 2026-12-10 | Graphics APIs: Vulkan + GLES3 fallback | GPU inference; compatibility |
| 2026-12-10 | Unused built-in modules removed, incl. uGUI (kept: uielements, video, imageconversion, androidjni, jsonserialize, imgui, unitywebrequest) | Smaller build, cleaner project; UI Toolkit only |
| 2026-12-10 | Code/docs in English, conversation in Spanish | International portfolio |
| 2026-12-10 | Model-agnostic `BodyLandmark` enum (12 points) in Core; Pose layer maps BlazePose indices onto it | Core stays independent of the pose model |
| 2026-12-10 | `PoseFrame` is a reusable class with a preallocated array; `Landmark` is a 2D readonly struct | Zero per-frame allocations; frontal-plane analysis only, model depth unreliable |
| 2026-12-11 | FPPA defined as a keypoint-based 2D approximation of the mechanical axis (not HKA, not AFT); thresholds applied to ΔFPPA vs standing calibration | BlazePose hip keypoint ≠ femoral head centre or ASIS; MediaPipe absolute valgus biased ~19° vs Vicon but change agrees (Asaeda 2024). See Docs/metrics.md |
| 2026-12-11 | Geometry computed in isotropic space (x × width/height); `PoseFrame` carries `AspectRatio` | Normalized x/y have different scales on non-square images (on 9:16 portrait a true 10° FPPA would read ≈17.4°) |
| 2026-12-11 | KASR is the primary separation metric; knee separation / hip width is secondary; Euclidean distances; thresholds on change from calibration | Knee separation alone is dominated by hip angle and stance width (Sigward 2011); KASR accounts for foot position (Mizner 2012); no consensus KASR cut-off |
| 2026-12-11 | 1€ filter on landmarks (isotropic space, speed scaled by 1 / landmark bounding-box size), gated by visibility with reset after a max gap; no parameter defaults in Core | Adaptive jitter/lag trade-off (Casiez 2012); size scaling as in MediaPipe makes β distance-independent; parameters tuned in Step 4 settings |

## Steps

### Step 0 — Project setup ✅
Git + LFS, unused packages removed, Inference Engine added, Android player
settings (IL2CPP, ARM64, portrait, API 26+), CLAUDE.md, README, ROADMAP.

### Step 1 — Core biomechanics + tests ✅
**Goal:** pure C# domain logic, fully unit-tested, independent of Unity.
- [x] Folder structure under `Assets/_Project` (commit 8a2ae00).
- [x] `VarusValgus.Core` asmdef (`noEngineReferences: true`) and `VarusValgus.Core.Tests.EditMode` asmdef + smoke test `AssemblySetupTests` (commit 4bf5bc6).
- [x] Landmark/pose data types (`Landmark`, `BodyLandmark`, `PoseFrame`, `LegSide`) + `PoseFrameTests`.
- [x] FPPA (femur vs tibia angle) with valgus(+)/varus(−) sign per leg — `FppaCalculator` + `FppaCalculatorTests`.
- [x] Hip/knee/ankle distances, KASR, normalization by hip width — `SeparationMetrics` + `SeparationMetricsTests`.
- [x] One Euro Filter; confidence gating — `OneEuroFilter`, `PoseFrameFilter` + tests.
- [x] Docs/metrics.md with formulas, sign convention and references (FPPA, separation, filtering).

**Done when:** all EditMode tests pass (hand-calculated + edge cases).

### Step 2 — Capture
**Goal:** frames from camera or video behind `ICameraSource`.
- `VideoFileSource` (VideoPlayer) for Editor development and tests.
- `WebCamSource` (front camera), handling rotation and mirroring.
- Main scene + UI Toolkit document showing the feed full-screen.

**Done when:** test clip and webcam both display correctly in Editor.

### Step 3 — BlazePose integration
**Goal:** landmarks from frames behind `IPoseEstimator`.
- Import BlazePose detector + landmarker ONNX + anchors (LFS).
- Two-stage pipeline (detection → ROI → landmarks), GPUCompute backend, async readback.
- Debug overlay drawing raw landmarks.

**Done when:** landmarks track the subject on the test clip; no per-frame allocations; tensors disposed.

### Step 4 — Live metrics pipeline
**Goal:** end-to-end real-time metrics on screen.
- Preprocessing: model coords → normalized image coords, un-mirroring, One Euro filtering.
- Composition root in App wiring Capture → Pose → Core → UI.
- Skeleton overlay (hip-knee-ankle) colored by status; live FPPA per knee; metrics panel.
- Thresholds ScriptableObject in `_Project/Settings`.

**Done when:** live overlay works on test clip and webcam in Editor.

### Step 5 — Squat session
**Goal:** understand the movement, not just single frames.
- State machine: Setup → Calibration → Ready → Descending → Bottom → Ascending → Summary.
- Standing calibration (baseline FPPA, reference hip height).
- Rep counting; worst FPPA per rep; evaluation at max depth.

**Done when:** reps and per-rep results are correct on test clips (PlayMode test).

### Step 6 — Feedback & setup checks
**Goal:** actionable, non-flickering guidance.
- Rule engine with hysteresis/minimum duration ("Left knee caving in", …).
- Setup checks: full body in frame, phone vertical (gravity sensor), subject facing camera (hip-width check), distance.
- Disclaimer screen (not a medical device).

**Done when:** alerts behave correctly on clips with good/bad form.

### Step 7 — Android build & performance
**Goal:** runs well on a real device.
- Camera permission flow, build & deploy to device.
- Profile: target 30 fps on mid-range; fallback to inference every other frame + interpolation.

**Done when:** stable 30 fps (or documented trade-off) on owner's phone.

### Step 8 — Portfolio polish
- README with demo GIF, architecture diagram, feature list.
- Docs/architecture.md, Docs/metrics.md, Docs/ai-usage.md.
- License (MIT), GitHub topics, release APK.

### Step 9 — Session export (later)
- Export per-rep metrics and time series to JSON/CSV.
