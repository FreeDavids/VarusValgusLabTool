using System;
using System.Numerics;

namespace VarusValgus.Core
{
    /// <summary>
    /// Computes the keypoint-based Frontal Plane Projection Angle (FPPA) of one leg.
    /// </summary>
    /// <remarks>
    /// The FPPA is a 2D approximation of the mechanical hip–knee–ankle axis. It is neither
    /// the radiographic HKA nor the anatomical femorotibial angle. See Docs/metrics.md §1.
    /// </remarks>
    public static class FppaCalculator
    {
        // Numerical tolerance, not a tunable threshold: a segment shorter than a
        // millionth of the image has no defined direction.
        private const float MinSegmentLength = 1e-6f;

        private const float RadiansToDegrees = 180f / MathF.PI;

        /// <summary>
        /// Signed FPPA in degrees: 0 for a straight leg, positive for valgus (knee medial
        /// to the hip–ankle line), negative for varus. See Docs/metrics.md §1.2–1.3.
        /// </summary>
        /// <param name="hip">Hip position in normalized, un-mirrored image coordinates.</param>
        /// <param name="knee">Knee position in normalized, un-mirrored image coordinates.</param>
        /// <param name="ankle">Ankle position in normalized, un-mirrored image coordinates.</param>
        /// <param name="side">Subject's anatomical side of the leg. Assumes the subject faces the camera.</param>
        /// <returns>
        /// The angle in degrees, or <see cref="float.NaN"/> when the femur or tibia is
        /// degenerate (shorter than the numerical tolerance) or any input is NaN.
        /// </returns>
        public static float Calculate(Vector2 hip, Vector2 knee, Vector2 ankle, LegSide side)
        {
            Vector2 femur = knee - hip;
            Vector2 tibia = ankle - knee;

            if (!(femur.Length() >= MinSegmentLength) || !(tibia.Length() >= MinSegmentLength))
            {
                // The negated comparison also catches NaN inputs.
                return float.NaN;
            }

            float cross = femur.X * tibia.Y - femur.Y * tibia.X;
            float dot = Vector2.Dot(femur, tibia);
            float magnitude = MathF.Atan2(MathF.Abs(cross), dot) * RadiansToDegrees;

            // Image y points down and the subject faces the camera, so a medial (valgus)
            // knee gives a negative cross product on the left leg and a positive one on
            // the right leg.
            float valgusCross = side == LegSide.Left ? -cross : cross;
            return valgusCross < 0f ? -magnitude : magnitude;
        }
    }
}
