using System.Numerics;
using NUnit.Framework;

namespace VarusValgus.Core.Tests
{
    /// <summary>
    /// Hand-calculated cases for <see cref="SeparationMetrics"/>. Subject faces the camera, so
    /// the subject's left side is on the right of the image (larger x). See Docs/metrics.md §2.
    /// </summary>
    public class SeparationMetricsTests
    {
        private const float Tolerance = 1e-5f;
        private const float Square = 1f;

        private static readonly Vector2 LeftHip = new Vector2(0.6f, 0.5f);
        private static readonly Vector2 RightHip = new Vector2(0.4f, 0.5f);

        [Test]
        public void HipWidth_HorizontalHips_IsXDistance()
        {
            Assert.AreEqual(0.2f, SeparationMetrics.HipWidth(LeftHip, RightHip, Square), Tolerance);
        }

        [Test]
        public void HipWidth_IsEuclideanInIsotropicSpace()
        {
            // Aspect 0.5: isotropic dx = 0.2 × 0.5 = 0.1, dy = 0.1 → √0.02 = 0.141421.
            float width = SeparationMetrics.HipWidth(
                new Vector2(0.6f, 0.5f), new Vector2(0.4f, 0.6f), 0.5f);

            Assert.AreEqual(0.141421f, width, Tolerance);
        }

        [Test]
        public void NormalizedKneeSeparation_HandCalculated()
        {
            // Knees 0.16 apart, hips 0.2 apart → 0.8.
            float result = SeparationMetrics.NormalizedKneeSeparation(
                LeftHip, RightHip, new Vector2(0.58f, 0.7f), new Vector2(0.42f, 0.7f), Square);

            Assert.AreEqual(0.8f, result, Tolerance);
        }

        [Test]
        public void NormalizedAnkleSeparation_HandCalculated()
        {
            // Ankles 0.3 apart, hips 0.2 apart → 1.5 (wide stance).
            float result = SeparationMetrics.NormalizedAnkleSeparation(
                LeftHip, RightHip, new Vector2(0.65f, 0.9f), new Vector2(0.35f, 0.9f), Square);

            Assert.AreEqual(1.5f, result, Tolerance);
        }

        [Test]
        public void Kasr_KneesOverAnkles_IsOne()
        {
            float kasr = SeparationMetrics.Kasr(
                new Vector2(0.6f, 0.7f), new Vector2(0.4f, 0.7f),
                new Vector2(0.6f, 0.9f), new Vector2(0.4f, 0.9f), Square);

            Assert.AreEqual(1f, kasr, Tolerance);
        }

        [Test]
        public void Kasr_KneesMedial_IsBelowOne()
        {
            // Knees 0.16 apart, ankles 0.2 apart → 0.8.
            float kasr = SeparationMetrics.Kasr(
                new Vector2(0.58f, 0.7f), new Vector2(0.42f, 0.7f),
                new Vector2(0.6f, 0.9f), new Vector2(0.4f, 0.9f), Square);

            Assert.AreEqual(0.8f, kasr, Tolerance);
        }

        [Test]
        public void Kasr_KneesLateral_IsAboveOne()
        {
            // Knees 0.3 apart, ankles 0.2 apart → 1.5.
            float kasr = SeparationMetrics.Kasr(
                new Vector2(0.65f, 0.7f), new Vector2(0.35f, 0.7f),
                new Vector2(0.6f, 0.9f), new Vector2(0.4f, 0.9f), Square);

            Assert.AreEqual(1.5f, kasr, Tolerance);
        }

        [Test]
        public void Ratios_AreInvariantToScaleAndTranslation()
        {
            var lKnee = new Vector2(0.58f, 0.7f);
            var rKnee = new Vector2(0.42f, 0.7f);
            var lAnkle = new Vector2(0.62f, 0.9f);
            var rAnkle = new Vector2(0.38f, 0.9f);
            var offset = new Vector2(0.1f, -0.2f);
            const float scale = 0.5f;

            Vector2 T(Vector2 p) => p * scale + offset;

            Assert.AreEqual(
                SeparationMetrics.Kasr(lKnee, rKnee, lAnkle, rAnkle, Square),
                SeparationMetrics.Kasr(T(lKnee), T(rKnee), T(lAnkle), T(rAnkle), Square),
                Tolerance);
            Assert.AreEqual(
                SeparationMetrics.NormalizedKneeSeparation(LeftHip, RightHip, lKnee, rKnee, Square),
                SeparationMetrics.NormalizedKneeSeparation(T(LeftHip), T(RightHip), T(lKnee), T(rKnee), Square),
                Tolerance);
        }

        [Test]
        public void ZeroHipWidth_IsNaN()
        {
            var hip = new Vector2(0.5f, 0.5f);

            Assert.IsNaN(SeparationMetrics.NormalizedKneeSeparation(
                hip, hip, new Vector2(0.58f, 0.7f), new Vector2(0.42f, 0.7f), Square));
            Assert.IsNaN(SeparationMetrics.NormalizedAnkleSeparation(
                hip, hip, new Vector2(0.6f, 0.9f), new Vector2(0.4f, 0.9f), Square));
        }

        [Test]
        public void ZeroAnkleSeparation_IsNaN()
        {
            var ankle = new Vector2(0.5f, 0.9f);

            Assert.IsNaN(SeparationMetrics.Kasr(
                new Vector2(0.58f, 0.7f), new Vector2(0.42f, 0.7f), ankle, ankle, Square));
        }

        [Test]
        public void ZeroKneeSeparation_IsZero()
        {
            // Knees touching is a valid (extreme) pose, not a degenerate one.
            var knee = new Vector2(0.5f, 0.7f);

            Assert.AreEqual(0f, SeparationMetrics.Kasr(
                knee, knee, new Vector2(0.6f, 0.9f), new Vector2(0.4f, 0.9f), Square));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidAspectRatio_IsNaN(float aspectRatio)
        {
            Assert.IsNaN(SeparationMetrics.HipWidth(LeftHip, RightHip, aspectRatio));
            Assert.IsNaN(SeparationMetrics.Kasr(
                new Vector2(0.6f, 0.7f), new Vector2(0.4f, 0.7f),
                new Vector2(0.6f, 0.9f), new Vector2(0.4f, 0.9f), aspectRatio));
        }

        [Test]
        public void NaNInput_IsNaN()
        {
            Assert.IsNaN(SeparationMetrics.Kasr(
                new Vector2(float.NaN, 0.7f), new Vector2(0.4f, 0.7f),
                new Vector2(0.6f, 0.9f), new Vector2(0.4f, 0.9f), Square));
        }
    }
}
