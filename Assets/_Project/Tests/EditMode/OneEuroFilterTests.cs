using System;
using NUnit.Framework;

namespace VarusValgus.Core.Tests
{
    /// <summary>
    /// Hand-calculated cases for <see cref="OneEuroFilter"/> (see Docs/metrics.md §3).
    /// At 30 Hz with fc = 1 Hz: τ = 1/(2π) = 0.159155, α = 1 / (1 + τ·30) = 0.173171.
    /// </summary>
    public class OneEuroFilterTests
    {
        private const double Dt = 1.0 / 30.0;
        private const float Tolerance = 1e-5f;

        // α for fc = 1 Hz at 30 Hz.
        private const float Alpha1Hz = 0.173171f;

        [Test]
        public void FirstSample_IsReturnedUnfiltered()
        {
            var filter = new OneEuroFilter(1f, 0f, 1f);

            Assert.AreEqual(0.42f, filter.Filter(0.42f, 0.0));
            Assert.IsTrue(filter.IsInitialized);
        }

        [Test]
        public void ConstantSignal_IsUnchanged()
        {
            var filter = new OneEuroFilter(1f, 0.5f, 1f);

            for (int i = 0; i < 60; i++)
            {
                Assert.AreEqual(0.3f, filter.Filter(0.3f, i * Dt), Tolerance);
            }
        }

        [Test]
        public void BetaZero_BehavesAsLowPassWithHandCalculatedAlpha()
        {
            var filter = new OneEuroFilter(1f, 0f, 1f);
            filter.Filter(0f, 0.0);

            // Step to 1: y1 = α, y2 = 1 − (1 − α)² = 0.316353.
            Assert.AreEqual(Alpha1Hz, filter.Filter(1f, Dt), Tolerance);
            Assert.AreEqual(0.316353f, filter.Filter(1f, 2 * Dt), Tolerance);
        }

        [Test]
        public void BetaPositive_HandCalculatedFirstStep()
        {
            // Step 0 → 1 with β = 1: raw speed = 30, filtered speed = α·30 = 5.195122,
            // cutoff = 1 + 5.195122 = 6.195122 Hz → α = 0.564745.
            var filter = new OneEuroFilter(1f, 1f, 1f);
            filter.Filter(0f, 0.0);

            Assert.AreEqual(0.564745f, filter.Filter(1f, Dt), Tolerance);
        }

        [Test]
        public void Step_ConvergesMonotonicallyWithoutOvershoot()
        {
            var filter = new OneEuroFilter(1f, 0.5f, 1f);
            filter.Filter(0f, 0.0);
            float previous = 0f;

            for (int i = 1; i <= 90; i++)
            {
                float y = filter.Filter(1f, i * Dt);
                Assert.GreaterOrEqual(y, previous);
                Assert.LessOrEqual(y, 1f);
                previous = y;
            }

            Assert.AreEqual(1f, previous, 1e-3f);
        }

        [Test]
        public void HigherBeta_ReducesLag()
        {
            var slow = new OneEuroFilter(1f, 0f, 1f);
            var fast = new OneEuroFilter(1f, 1f, 1f);
            slow.Filter(0f, 0.0);
            fast.Filter(0f, 0.0);

            Assert.Greater(fast.Filter(1f, Dt), slow.Filter(1f, Dt));
        }

        [Test]
        public void ValueScale_IsEquivalentToScalingBeta()
        {
            var scaled = new OneEuroFilter(1f, 1f, 1f);
            var doubledBeta = new OneEuroFilter(1f, 2f, 1f);
            scaled.Filter(0f, 0.0, 2f);
            doubledBeta.Filter(0f, 0.0);

            for (int i = 1; i <= 10; i++)
            {
                Assert.AreEqual(doubledBeta.Filter(1f, i * Dt), scaled.Filter(1f, i * Dt, 2f), Tolerance);
            }
        }

        [Test]
        public void VariableFrameRate_UsesActualElapsedTime()
        {
            // Twice the sampling period: α = 1 / (1 + τ·15) = 0.295218.
            var filter = new OneEuroFilter(1f, 0f, 1f);
            filter.Filter(0f, 0.0);

            Assert.AreEqual(0.295218f, filter.Filter(1f, 2 * Dt), Tolerance);
        }

        [TestCase(0.0)]
        [TestCase(-0.01)]
        public void NonIncreasingTimestamp_IsIgnored(double offset)
        {
            var filter = new OneEuroFilter(1f, 0f, 1f);
            filter.Filter(0f, 1.0);

            Assert.AreEqual(0f, filter.Filter(1f, 1.0 + offset));
            // State unchanged: the next valid sample behaves as the first step.
            Assert.AreEqual(Alpha1Hz, filter.Filter(1f, 1.0 + Dt), Tolerance);
        }

        [Test]
        public void NaNSample_IsIgnored()
        {
            var filter = new OneEuroFilter(1f, 0f, 1f);

            Assert.IsNaN(filter.Filter(float.NaN, 0.0));
            Assert.IsFalse(filter.IsInitialized);

            filter.Filter(0f, 0.0);
            Assert.AreEqual(0f, filter.Filter(float.NaN, Dt));
            Assert.AreEqual(Alpha1Hz, filter.Filter(1f, Dt), Tolerance);
        }

        [Test]
        public void Reset_NextSampleIsUnfiltered()
        {
            var filter = new OneEuroFilter(1f, 0f, 1f);
            filter.Filter(0f, 0.0);
            filter.Filter(0f, Dt);

            filter.Reset();

            Assert.IsFalse(filter.IsInitialized);
            Assert.AreEqual(0.9f, filter.Filter(0.9f, 2 * Dt));
        }

        [TestCase(0f, 0f, 1f)]
        [TestCase(-1f, 0f, 1f)]
        [TestCase(float.NaN, 0f, 1f)]
        [TestCase(1f, -0.1f, 1f)]
        [TestCase(1f, float.NaN, 1f)]
        [TestCase(1f, 0f, 0f)]
        [TestCase(1f, 0f, float.PositiveInfinity)]
        public void InvalidParameters_Throw(float minCutoff, float beta, float derivativeCutoff)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new OneEuroFilter(minCutoff, beta, derivativeCutoff));
        }
    }
}
