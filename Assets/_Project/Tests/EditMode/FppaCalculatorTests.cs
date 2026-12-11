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

        // sin(10°) and cos(10°), hand-calculated.
        private const float Sin10 = 0.173648f;
        private const float Cos10 = 0.984808f;

        [TestCase(LegSide.Left)]
        [TestCase(LegSide.Right)]
        public void StraightVerticalLeg_IsZero(LegSide side)
        {
            float fppa = FppaCalculator.Calculate(
                new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.8f), side);

            Assert.AreEqual(0f, fppa, Tolerance);
        }

        [Test]
        public void CollinearButInclinedLeg_IsZero()
        {
            float fppa = FppaCalculator.Calculate(
                new Vector2(0.4f, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.6f, 0.8f), LegSide.Left);

            Assert.AreEqual(0f, fppa, Tolerance);
        }

        [Test]
        public void LeftLeg_AnkleRotatedLaterallyBy10Degrees_IsPlus10Valgus()
        {
            // Vertical femur; the tibia points 10° towards larger x (lateral for the left leg),
            // so the knee is medial to the hip–ankle line.
            var knee = new Vector2(0.6f, 0.6f);
            var ankle = knee + 0.2f * new Vector2(Sin10, Cos10);

            float fppa = FppaCalculator.Calculate(new Vector2(0.6f, 0.4f), knee, ankle, LegSide.Left);

            Assert.AreEqual(10f, fppa, Tolerance);
        }

        [Test]
        public void RightLeg_AnkleRotatedLaterallyBy10Degrees_IsPlus10Valgus()
        {
            // Mirror of the previous case: lateral for the right leg is towards smaller x.
            var knee = new Vector2(0.4f, 0.6f);
            var ankle = knee + 0.2f * new Vector2(-Sin10, Cos10);

            float fppa = FppaCalculator.Calculate(new Vector2(0.4f, 0.4f), knee, ankle, LegSide.Right);

            Assert.AreEqual(10f, fppa, Tolerance);
        }

        [Test]
        public void SameGeometry_OppositeSide_FlipsSign()
        {
            var hip = new Vector2(0.6f, 0.4f);
            var knee = new Vector2(0.6f, 0.6f);
            var ankle = new Vector2(0.7f, 0.7f); // tibia at 45°

            Assert.AreEqual(45f, FppaCalculator.Calculate(hip, knee, ankle, LegSide.Left), Tolerance);
            Assert.AreEqual(-45f, FppaCalculator.Calculate(hip, knee, ankle, LegSide.Right), Tolerance);
        }

        [Test]
        public void SymmetricKnockKnees_BothLegsPositive()
        {
            // Each segment deviates atan(0.05 / 0.2) = 14.036° from vertical; total 28.072°.
            const float expected = 28.0725f;

            float left = FppaCalculator.Calculate(
                new Vector2(0.60f, 0.4f), new Vector2(0.55f, 0.6f), new Vector2(0.60f, 0.8f), LegSide.Left);
            float right = FppaCalculator.Calculate(
                new Vector2(0.40f, 0.4f), new Vector2(0.45f, 0.6f), new Vector2(0.40f, 0.8f), LegSide.Right);

            Assert.AreEqual(expected, left, Tolerance);
            Assert.AreEqual(expected, right, Tolerance);
        }

        [Test]
        public void SymmetricBowLegs_BothLegsNegative()
        {
            const float expected = -28.0725f;

            float left = FppaCalculator.Calculate(
                new Vector2(0.60f, 0.4f), new Vector2(0.65f, 0.6f), new Vector2(0.60f, 0.8f), LegSide.Left);
            float right = FppaCalculator.Calculate(
                new Vector2(0.40f, 0.4f), new Vector2(0.35f, 0.6f), new Vector2(0.40f, 0.8f), LegSide.Right);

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

            float original = FppaCalculator.Calculate(hip, knee, ankle, LegSide.Left);
            float transformed = FppaCalculator.Calculate(
                hip * scale + offset, knee * scale + offset, ankle * scale + offset, LegSide.Left);

            Assert.AreEqual(original, transformed, Tolerance);
        }

        [Test]
        public void HipEqualsKnee_IsNaN()
        {
            var point = new Vector2(0.5f, 0.6f);

            Assert.IsNaN(FppaCalculator.Calculate(point, point, new Vector2(0.5f, 0.8f), LegSide.Left));
        }

        [Test]
        public void KneeEqualsAnkle_IsNaN()
        {
            var point = new Vector2(0.5f, 0.6f);

            Assert.IsNaN(FppaCalculator.Calculate(new Vector2(0.5f, 0.4f), point, point, LegSide.Right));
        }

        [Test]
        public void NaNInput_IsNaN()
        {
            Assert.IsNaN(FppaCalculator.Calculate(
                new Vector2(float.NaN, 0.4f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.8f), LegSide.Left));
        }
    }
}
