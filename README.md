# VarusValgusLabTool

Real-time 2D analysis of **knee valgus / varus** during a bodyweight squat, running on an Android phone's front camera.

> ⚠️ Screening / demo tool. Not a medical device.

## What it does
- Tracks hips, knees and ankles in real time with **BlazePose** running on-device through **Unity Inference Engine**.
- Computes the **Frontal Plane Projection Angle (FPPA)** of each knee (femur vs. tibia), with valgus/varus sign.
- Measures hip, knee and ankle separation, normalized by hip width (scale-invariant).
- Detects squat phases and repetitions, and shows live alerts and corrections over the camera feed.

## Tech stack
Unity 6000.6 · URP · UI Toolkit · Input System · Unity Inference Engine · Android

## Architecture
Layered pipeline: Capture → Pose inference → Preprocessing → Biomechanics (pure C#, unit-tested) → Squat session → Feedback → UI.
See [Docs/architecture.md](Docs/architecture.md) *(coming soon)*.

## Status
🚧 Work in progress — see roadmap below.

- [x] 0. Project setup
- [ ] 1. Core biomechanics + tests
- [ ] 2. Camera / video capture
- [ ] 3. BlazePose integration
- [ ] 4. Live metrics overlay
- [ ] 5. Squat state machine & calibration
- [ ] 6. Feedback & setup checks
- [ ] 7. Android build & performance
- [ ] 8. Documentation & demo
- [ ] 9. Session export (JSON/CSV)

## AI assistance
This project was developed with an AI coding assistant (Claude Code) as a pair-programmer.
Design decisions, review and validation are my own. Details in `Docs/ai-usage.md` *(coming soon)*.
