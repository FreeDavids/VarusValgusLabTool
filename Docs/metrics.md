# Metrics — definitions, formulas and references

This document defines every biomechanical metric computed in `VarusValgus.Core`.
Each formula here has matching EditMode tests.

> **Disclaimer:** VarusValgusLabTool is a screening/demo tool, **not a medical device**.
> None of the values below are diagnostic.

## Coordinate conventions

- Landmarks are 2D, in **normalized image coordinates** (0..1), origin top-left,
  x right, y down, **after un-mirroring** the front-camera image.
- The subject faces the camera. In an un-mirrored image the subject's **left**
  leg therefore appears on the **right** side of the image (larger x).
- Left/Right always refer to the **subject's anatomical side**.
- Angles are in **degrees**.

### Aspect-ratio correction (isotropic space)

Normalized coordinates divide x by the image **width** and y by the image
**height**. On a non-square image (e.g. 9:16 portrait) one unit of x and one
unit of y are different physical lengths, so angles and distances measured
directly on normalized coordinates are distorted. Example: on a 9:16 image a
true 45° angle with equal horizontal and vertical offsets reads as
atan(16/9) ≈ 60.6°.

All geometry is therefore computed in **isotropic space**, expressed in image
heights:

```
iso = (x · aspectRatio, y)        aspectRatio = imageWidth / imageHeight
```

Implemented by `ImageSpace.ToIsotropic`; the aspect ratio travels with each
frame in `PoseFrame.AspectRatio`. Segments shorter than `ImageSpace.MinLength`
(1e-6 image heights, a numerical tolerance) are treated as degenerate.

---

## 1. Frontal Plane Projection Angle (FPPA)

### 1.1 What we measure, and what we do not

Two radiographic angles describe frontal-plane knee alignment:

| Angle | Defined by | Typical value |
|---|---|---|
| **Mechanical HKA** | Femoral head centre → knee centre → ankle centre | ≈ 180° (straight line) |
| **Anatomical femorotibial angle (aTFA / AFT)** | Femoral shaft axis vs tibial shaft axis | ≈ 173–175° lateral angle |

They differ because the femoral anatomical (shaft) axis is offset from the
femoral mechanical axis by about 6° (±1°) [R5, R6].

**Our metric is neither of them.** It is a **keypoint-based FPPA, a 2D
approximation of the mechanical axis**:

- The pose model gives joint-centre estimates (hip, knee, ankle), not bone
  contours, so a shaft axis — and therefore the AFT — cannot be measured.
- The BlazePose "hip" keypoint is a learned, surface-based estimate of an
  internal point. Its exact anatomical definition is not published, and no
  study was found that validates it against a marker-based hip joint centre.
  Other pose models show systematic hip/knee joint-centre offsets of
  ~30–50 mm versus marker-based capture [R7].
- It is a 2D **projection** of a **dynamic** posture. During a squat it mixes
  hip adduction, femoral rotation and knee abduction; it is not a static
  skeletal alignment. Even marker-based 2D FPPA explains only part of 3D knee
  valgus [R1, R3].

### 1.2 Formula

Given the hip `H`, knee `K` and ankle `A` of one leg, in isotropic space
(see "Aspect-ratio correction"):

```
femur = K − H
tibia = A − K

cross = femur.x · tibia.y − femur.y · tibia.x     (2D cross product, z-component)
dot   = femur · tibia

|FPPA| = atan2(|cross|, dot)                        (0° = straight leg)
```

`atan2(|cross|, dot)` is used instead of `acos(dot / (|femur|·|tibia|))`
because it is numerically stable near 0° and 180° and needs no normalisation.

The FPPA is the deviation of the knee from the straight hip–ankle line
("deviation from 180°"): `FPPA = 180° − ∠HKA_interior`. Some studies (e.g. [R4])
report the interior angle instead.

### 1.3 Sign convention: valgus positive, varus negative

- **Valgus (+):** the knee lies **medial** to the hip–ankle line (towards the
  body midline, "knee caving in").
- **Varus (−):** the knee lies **lateral** to the hip–ankle line.

In image coordinates (y down), with the subject facing the camera:

| Leg | Midline direction in image | `cross` when valgus | FPPA |
|---|---|---|---|
| Left (subject) | towards smaller x | negative | `−sign(cross) · |FPPA|` |
| Right (subject) | towards larger x | positive | `+sign(cross) · |FPPA|` |

When `cross = 0` (collinear points) the leg is straight and FPPA = 0°.

> ⚠️ The literature does not agree on a sign. Gwynne & Curran [R3] report
> valgus as **negative**. Always check the sign before comparing our values
> with published ones.

### 1.4 Edge cases

| Case | Result | Reason |
|---|---|---|
| Collinear hip, knee, ankle | 0° | No deviation from the line. |
| Femur or tibia length < `ImageSpace.MinLength` (isotropic units) | `NaN` | The angle is undefined; the frame is not evaluable. `NaN` instead of an exception because this runs on the per-frame hot path. |
| Any input is `NaN` | `NaN` | Propagates naturally. |
| Aspect ratio not finite and positive | `NaN` | Geometry cannot be corrected. |
| Landmark visibility below threshold | not evaluated | Gated by the caller with `PoseFrame.IsVisible`. |

### 1.5 Use relative values (ΔFPPA), not absolute ones

```
ΔFPPA = FPPA(frame) − FPPA(standing calibration)
```

Thresholds and feedback are applied to **ΔFPPA**; the absolute FPPA is shown
only as an indicative value. Reasons:

1. **Known absolute bias of MediaPipe/BlazePose.** Against Vicon, MediaPipe Pose
   overestimated the absolute frontal-plane knee angle by ~19° (Bland–Altman
   bias −19.28°), while the **change** from a reference instant agreed well
   (bias 0.18°, error < 5°, r = 0.55–0.76). The authors recommend measuring
   "as a change from a certain time point" [R4].
2. **Our hip keypoint differs from the published marker sets** (ASIS [R2, R3],
   femoral head centre [R5]). Absolute published values would carry an unknown
   systematic offset; subtracting the standing baseline cancels most of it.
3. **Individual alignment.** A subject's standing alignment is not 0°; ΔFPPA
   measures how much the knee moves during the squat, independent of their
   constitutional alignment.

Calibration is implemented in Step 5 (squat session).

---

## 2. Separation metrics (bilateral)

### 2.1 Overview

Three dimensionless metrics describe how far apart the knees and ankles are,
independent of the subject's distance to the camera. All distances are
**Euclidean, in isotropic space** (image heights).

| Metric | Formula | Role |
|---|---|---|
| Hip width | `‖Lhip − Rhip‖` | Normalization denominator |
| Normalized knee separation | `‖Lknee − Rknee‖ / hipWidth` | Secondary |
| Normalized ankle separation (stance width) | `‖Lankle − Rankle‖ / hipWidth` | Context for the above |
| **KASR** | `‖Lknee − Rknee‖ / ‖Lankle − Rankle‖` | **Primary separation metric** |

These metrics are **bilateral**: they cannot tell which knee moves medially.
Per-leg feedback relies on the FPPA (§1).

### 2.2 Hip width

The BlazePose hip keypoints are **not** the greater trochanters used in the
literature [R9]; they are probably more medial, so our hip width is not
comparable to a published intertrochanteric distance. It is used only as an
internal scale reference.

**Euclidean vs horizontal distance.** The literature measures mediolateral
(horizontal) separation. We use the Euclidean distance because it is invariant
to camera roll (a slightly tilted phone); for a level, symmetric subject both
are equal. Phone tilt is checked separately in Step 6.

### 2.3 Normalized knee and ankle separation

Knee separation normalized by intertrochanteric distance predicts knee
abduction during a drop land, but it is **strongly related to the hip
frontal-plane angle and to stance width**, so it must not be read as knee
abduction on its own [R9]. It is computed and shown as a secondary value,
always together with the normalized ankle separation (stance width).

### 2.4 Knee-to-Ankle Separation Ratio (KASR)

```
KASR = kneeSeparation / ankleSeparation
```

- `KASR = 1`: knees directly above the ankles.
- `KASR < 1`: knees medial to the ankles (valgus pattern).
- `KASR > 1`: knees lateral to the ankles.

KASR accounts for foot position, which plain knee separation does not. During a
drop vertical jump it explained more variance of 3D knee abduction angle
(r² ≈ 0.35) and knee abduction moment (r² ≈ 0.39) than the FPPA (r² ≈ 0.15),
in female athletes [R8].

**No consensus cut-off exists.** Published mean values differ widely between
tasks, populations and landmark choices (e.g. ~0.76 in one drop-jump sample;
1.07–1.10 in football players measured at the patella and great toes [R10]).
As with the FPPA, thresholds are applied to the **change from the standing
calibration** (Step 5), not to the absolute value.

### 2.5 Edge cases

| Case | Result | Reason |
|---|---|---|
| Hip width < `ImageSpace.MinLength` | `NaN` (normalized separations) | Denominator undefined; typically the subject is side-on. |
| Ankle separation < `ImageSpace.MinLength` | `NaN` (KASR) | Denominator undefined (feet together or overlapping). |
| Knee separation = 0 | `KASR = 0` | Valid extreme pose (knees touching), not degenerate. |
| Aspect ratio invalid or any input `NaN` | `NaN` | Geometry cannot be computed. |

Crossed knees cannot be distinguished from separated knees, because distances
are unsigned. A subject turned side-on shrinks the apparent hip width; detecting
that is a setup check (Step 6).

---

## 3. Temporal filtering (1€ filter) and confidence gating

### 3.1 Why the 1€ filter

Raw landmarks jitter from frame to frame. A fixed low-pass filter trades jitter
against lag. The 1€ filter [R11] adapts its cutoff to the signal speed: a low
cutoff at rest (little jitter while the subject holds a position), a higher one
in motion (little lag while descending or ascending). MediaPipe uses the same
filter for its pose landmarks [R12].

### 3.2 Algorithm (per scalar signal)

For each sample `x` at time `t`, with `Te = t − t_prev` (actual elapsed time,
so variable frame rates are handled):

```
α(fc)   = 1 / (1 + τ/Te),   τ = 1 / (2π·fc)

dx      = (x − x̂_prev) / Te                     raw speed
dx̂     = dx̂_prev + α(dcutoff) · (dx − dx̂_prev)  smoothed speed
fc      = minCutoff + β · |dx̂| · valueScale
x̂      = x̂_prev + α(fc) · (x − x̂_prev)
```

- First sample: returned unfiltered, speed initialised to 0 (as in the
  reference implementation [R11]).
- Non-increasing timestamp or `NaN` sample: ignored, state unchanged.

### 3.3 Applying it to pose frames (`PoseFrameFilter`)

- One filter per landmark axis (12 landmarks × 2 axes), applied to the
  positions **before** any metric is computed, so FPPA and KASR come from the
  same smoothed skeleton.
- Filtering runs in **isotropic space** (see "Aspect-ratio correction"), so
  both axes share the same speed units.
- **Size normalization:** `valueScale = 1 / objectSize`, where `objectSize`
  is the largest side of the bounding box of the visible landmarks. The speed is
  then measured in object sizes per second, so `β` does not depend on how far
  the subject stands from the camera. MediaPipe does the same with the largest
  side of its region of interest [R12]. Fewer than two distinct visible
  landmarks: the frame is left unchanged.
- **Confidence gating:** a landmark below the visibility threshold is left
  untouched and does **not** update its filter (bad data never enters the
  state). If it stays invisible longer than `maxGapSeconds`, its filter is
  reset so a stale value is not dragged in.
- A change of aspect ratio (e.g. camera rotation) resets all filters.
- Visibility values are not smoothed (MediaPipe applies a separate EMA to them;
  not needed while gating uses a simple threshold).

### 3.4 Parameters

Core has **no default values**: `minCutoff`, `β`, `dcutoff`, the visibility
threshold and `maxGapSeconds` come from the thresholds ScriptableObject
(Step 4), where each value is justified. Starting points:

| Source | minCutoff | β | dcutoff | Notes |
|---|---|---|---|---|
| Authors' tuning procedure [R11] | 1 Hz | 0 | 1 Hz | Lower minCutoff until jitter at rest is acceptable, then raise β until lag in fast motion is acceptable. |
| MediaPipe pose landmarks [R12] | 0.05 Hz | 80 | 1 Hz | Values scaled by 1 / ROI size. Our object size is the landmark bounding box (smaller than MediaPipe's padded ROI), so β is not directly transferable. |

Final values are to be tuned on the test clips (Step 4).

---

## References

- **[R1]** Willson JD, Davis IS. *Utility of the frontal plane projection angle in
  females with patellofemoral pain.* J Orthop Sports Phys Ther. 2008.
  doi:10.2519/jospt.2008.2706
- **[R2]** Munro A, Herrington L, Carolan M. *Reliability of 2-dimensional video
  assessment of frontal-plane dynamic knee valgus during common athletic
  screening tasks.* J Sport Rehabil. 2012;21(1):7–11.
- **[R3]** Gwynne CR, Curran SA. *Quantifying frontal plane knee motion during
  single limb squats: reliability and validity of 2-dimensional measures.*
  Int J Sports Phys Ther. 2014;9(7):898–906. PMC4275194.
  Markers: ASIS, midpoint of femoral condyles, midpoint of malleoli; valgus negative.
- **[R4]** Asaeda M, Onishi T, Ito H, Miyahara S, Mikami Y. *Reliability and validity
  of knee valgus angle calculation at single-leg drop landing by posture
  estimation using machine learning.* Heliyon. 2024;10(17):e36338.
  doi:10.1016/j.heliyon.2024.e36338
- **[R5]** Review of lower-limb alignment: femoral mechanical axis at 6° ± 1° to the
  anatomical axis; aTFA 173–175°. https://pmc.ncbi.nlm.nih.gov/articles/PMC8246117
- **[R6]** Long-leg radiograph study: mean anatomical–mechanical femoral offset 6.4°
  (SD 0.8, range 4.8–8.7°). https://pmc.ncbi.nlm.nih.gov/articles/PMC4287011
- **[R7]** Needham L et al. *The accuracy of several pose estimation methods for 3D
  joint centre localisation.* Sci Rep. 2021. PMC8526586.
  (OpenPose, AlphaPose, DeepLabCut — not BlazePose.)
- **[R8]** Mizner RL, et al. *Comparison of 2-dimensional measurement techniques
  for predicting knee angle and moment during a drop vertical jump.* 2012.
  (Primary source not read in full; figures from abstract and secondary reports.)
- **[R9]** Sigward SM, et al. *Knee separation distance and lower
  extremity kinematics during a drop land: implications for clinical screening.*
  J Athl Train. 2011;46(5):471. PMID 22488133.
  Markers: greater trochanters, lateral femoral epicondyles, lateral malleoli.
- **[R10]** Football players' drop-jump study reporting KASR by sex (patella
  centre / great toes). Knee Surg Sports Traumatol Arthrosc. 2019.
  doi:10.1007/s00167-019-05747-1
- **[R11]** Casiez G, Roussel N, Vogel D. *1€ Filter: A Simple Speed-based
  Low-pass Filter for Noisy Input in Interactive Systems.* CHI '12, pp. 2527–2530.
  doi:10.1145/2207676.2208639. Reference implementation:
  https://github.com/casiez/OneEuroFilter
- **[R12]** MediaPipe pose landmark filtering configuration
  (`mediapipe/modules/pose_landmark/pose_landmark_filtering.pbtxt`) and
  `LandmarksSmoothingCalculatorOptions`
  (`mediapipe/calculators/util/landmarks_smoothing_calculator.proto`),
  https://github.com/google-ai-edge/mediapipe
