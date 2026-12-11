using System.Numerics;
using NUnit.Framework;

namespace VarusValgus.Core.Tests
{
    /// <summary>
    /// Hand-calculated cases for <see cref="FppaCalculator"/>. Coordinates are normalized,
    /// un-mirrored image coordinates (y down) with the subject facing the camera, so the
    /// subject's left leg is on the right of the image (larger x). See Docs/metrics.md §1.
    /// </summary>
    public class FppaCalculatorTests
    {
        private const float Tolerance = 1e-3f;

        // Square image: normalized and isotropic coordinates coincide.
        private const float Square = 1f;

        // sin(10°) and cos(10°), hand-calculated.
        private const float Sin10 = 0.173648f;
        private const float Cos10 = 0.984808f;

        [TestCase(LegSide.Left)]
        [TestCase(LegSide.Right)]
        public void StraightVerticalLeg_IsZero(LegSide side)
        {
            float fppa = FppaCalculator.Calculate(
                new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.8f), side, Square);

            Assert.AreEqual(0f, fppa, Tolerance);
        }

        [Test]
        public void CollinearButInclinedLeg_IsZero()
        {
            float fppa = FppaCalculator.Calculate(
                new Vector2(0.4f, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.6f, 0.8f), LegSide.Left, Square);

            Assert.AreEqual(0f, fppa, Tolerance);
        }

        [Test]
        public void LeftLeg_AnkleRotatedLaterallyBy10Degrees_IsPlus10Valgus()
        {
            // Vertical femur; the tibia points 10° towards larger x (lateral for the left leg),
            // so the knee is medial to the hip–ankle line.
            var knee = new Vector2(0.6f, 0.6f);
            var ankle = knee + 0.2f * new Vector2(Sin10, Cos10);

            float fppa = FppaCalculator.Calculate(new Vector2(0.6f, 0.4f), knee, ankle, LegSide.Left, Square);

            Assert.AreEqual(10f, fppa, Tolerance);
        }

        [Test]
        public void RightLeg_AnkleRotatedLaterallyBy10Degrees_IsPlus10Valgus()
        {
            // Mirror of the previous case: lateral for the right leg is towards smaller x.
            var knee = new Vector2(0.4f, 0.6f);
            var ankle = knee + 0.2f * new Vector2(-Sin10, Cos10);

            float fppa = FppaCalculator.Calculate(new Vector2(0.4f, 0.4f), knee, ankle, LegSide.Right, Square);

            Assert.AreEqual(10f, fppa, Tolerance);
        }

        [Test]
        public void SameGeometry_OppositeSide_FlipsSign()
        {
            var hip = new Vector2(0.6f, 0.4f);
            var knee = new Vector2(0.6f, 0.6f);
            var ankle = new Vector2(0.7f, 0.7f); // tibia at 45°

            Assert.AreEqual(45f, FppaCalculator.Calculate(hip, knee, ankle, LegSide.Left, Square), Tolerance);
            Assert.AreEqual(-45f, FppaCalculator.Calculate(hip, knee, ankle, LegSide.Right, Square), Tolerance);
        }

        [Test]
        public void SymmetricKnockKnees_BothLegsPositive()
        {
            // Each segment deviates atan(0.05 / 0.2) = 14.036° from vertical; total 28.072°.
            const float expected = 28.0725f;

            float left = FppaCalculator.Calculate(
                new Vector2(0.60f, 0.4f), new Vector2(0.55f, 0.6f), new Vector2(0.60f, 0.8f), LegSide.Left, Square);
            float right = FppaCalculator.Calculate(
                new Vector2(0.40f, 0.4f), new Vector2(0.45f, 0.6f), new Vector2(0.40f, 0.8f), LegSide.Right, Square);

            Assert.AreEqual(expected, left, Tolerance);
            Assert.AreEqual(expected, right, Tolerance);
        }

        [Test]
        public void SymmetricBowLegs_BothLegsNegative()
        {
            const float expected = -28.0725f;

            float left = FppaCalculator.Calculate(
                new Vector2(0.60f, 0.4f), new Vector2(0.65f, 0.6f), new Vector2(0.60f, 0.8f), LegSide.Left, Square);
            float right = FppaCalculator.Calculate(
                new Vector2(0.40f, 0.4f), new Vector2(0.35f, 0.6f), new Vector2(0.40f, 0.8f), LegSide.Right, Square);

            Assert.AreEqual(expected, left, Tolerance);
            Assert.AreEqual(expected, right, Tolerance);
        }

        [Test]
        public void ScaleAndTranslation_DoNotChangeAngle()
        {
            var hip = new Vector2(0.60f, 0.4f);
            var knee = new Vector2(0.55f, 0.6f);
            var ankle = new Vector2(0.60f, 0.8f);
            var offset = new Vector2(-0.2f, 0.05f);
            const float scale = 0.5f;

            float original = FppaCalculator.Calculate(hip, knee, ankle, LegSide.Left, Square);
            float transformed = FppaCalculator.Calculate(
                hip * scale + offset, knee * scale + offset, ankle * scale + offset, LegSide.Left, Square);

            Assert.AreEqual(original, transformed, Tolerance);
        }

        [Test]
        public void HipEqualsKnee_IsNaN()
        {
            var point = new Vector2(0.5f, 0.6f);

            Assert.IsNaN(FppaCalculator.Calculate(point, point, new Vector2(0.5f, 0.8f), LegSide.Left, Square));
        }

        [Test]
        public void KneeEqualsAnkle_IsNaN()
        {
            var point = new Vector2(0.5f, 0.6f);

            Assert.IsNaN(FppaCalculator.Calculate(new Vector2(0.5f, 0.4f), point, point, LegSide.Right, Square));
        }

        [Test]
        public void NaNInput_IsNaN()
        {
            Assert.IsNaN(FppaCalculator.Calculate(
                new Vector2(float.NaN, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.8f), LegSide.Left, Square));
        }

        [Test]
        public void PortraitImage_CorrectsAspectRatio()
        {
            // 9:16 portrait. Tibia offset in normalized units: (0.16, 0.09).
            // Isotropic: x = 0.16 × 9/16 = 0.09 → tibia (0.09, 0.09) → exactly 45°.
            // Without the correction it would read atan(0.16 / 0.09) = 60.64°.
            var knee = new Vector2(0.5f, 0.5f);

            float fppa = FppaCalculator.Calculate(
                new Vector2(0.5f, 0.3f), knee, knee + new Vector2(0.16f, 0.09f), LegSide.Left, 9f / 16f);

            Assert.AreEqual(45f, fppa, Tolerance);
        }

        [Test]
        public void LandscapeImage_CorrectsAspectRatio()
        {
            // 16:9 landscape. Tibia offset in normalized units: (0.09, 0.16).
            // Isotropic: x = 0.09 × 16/9 = 0.16 → tibia (0.16, 0.16) → exactly 45°.
            var knee = new Vector2(0.5f, 0.5f);

            float fppa = FppaCalculator.Calculate(
                new Vector2(0.5f, 0.3f), knee, knee + new Vector2(0.09f, 0.16f), LegSide.Left, 16f / 9f);

            Assert.AreEqual(45f, fppa, Tolerance);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidAspectRatio_IsNaN(float aspectRatio)
        {
            Assert.IsNaN(FppaCalculator.Calculate(
                new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.8f), LegSide.Left, aspectRatio));
        }
    }
}
