using System;

namespace VarusValgus.Core
{
    /// <summary>
    /// 1€ filter (Casiez, Roussel &amp; Vogel, CHI 2012): a first-order low-pass filter whose
    /// cutoff frequency increases with the signal's speed. Low jitter at rest, low lag in motion.
    /// </summary>
    /// <remarks>
    /// Follows the authors' reference implementation, with the sampling period taken from the
    /// timestamps (variable frame rate). See Docs/metrics.md §3.
    /// </remarks>
    public sealed class OneEuroFilter
    {
        private readonly float _minCutoff;
        private readonly float _beta;
        private readonly float _derivativeCutoff;

        private bool _isInitialized;
        private float _value;
        private float _derivative;
        private double _lastTimestamp;

        /// <summary>Creates a filter with the given parameters.</summary>
        /// <param name="minCutoff">Minimum cutoff frequency in Hz (&gt; 0). Lower = less jitter, more lag at rest.</param>
        /// <param name="beta">Cutoff slope (≥ 0). Higher = less lag during fast motion.</param>
        /// <param name="derivativeCutoff">Cutoff frequency in Hz used to smooth the speed estimate (&gt; 0).</param>
        /// <exception cref="ArgumentOutOfRangeException">A parameter is out of range.</exception>
        public OneEuroFilter(float minCutoff, float beta, float derivativeCutoff)
        {
            if (!(minCutoff > 0f) || float.IsInfinity(minCutoff))
            {
                throw new ArgumentOutOfRangeException(nameof(minCutoff), minCutoff, "Must be finite and > 0.");
            }

            if (!(beta >= 0f) || float.IsInfinity(beta))
            {
                throw new ArgumentOutOfRangeException(nameof(beta), beta, "Must be finite and >= 0.");
            }

            if (!(derivativeCutoff > 0f) || float.IsInfinity(derivativeCutoff))
            {
                throw new ArgumentOutOfRangeException(nameof(derivativeCutoff), derivativeCutoff, "Must be finite and > 0.");
            }

            _minCutoff = minCutoff;
            _beta = beta;
            _derivativeCutoff = derivativeCutoff;
        }

        /// <summary>True once the filter has received its first valid sample since creation or <see cref="Reset"/>.</summary>
        public bool IsInitialized => _isInitialized;

        /// <summary>
        /// Filters one sample and returns the filtered value.
        /// </summary>
        /// <param name="value">Raw sample. A NaN sample is ignored (state unchanged).</param>
        /// <param name="timestamp">Sample time in seconds. A non-increasing timestamp is ignored (state unchanged).</param>
        /// <param name="valueScale">
        /// Multiplies the speed used to adapt the cutoff (finite, &gt; 0). Pass 1 / object size to
        /// make <c>beta</c> independent of the subject's size in the image, as MediaPipe does.
        /// </param>
        /// <returns>
        /// The filtered value. The first sample is returned as is. When a sample is ignored the
        /// previous filtered value is returned (NaN if the filter is not initialized).
        /// </returns>
        public float Filter(float value, double timestamp, float valueScale = 1f)
        {
            if (float.IsNaN(value))
            {
                return _isInitialized ? _value : float.NaN;
            }

            if (!_isInitialized)
            {
                _value = value;
                _derivative = 0f;
                _lastTimestamp = timestamp;
                _isInitialized = true;
                return value;
            }

            double elapsed = timestamp - _lastTimestamp;
            if (!(elapsed > 0d))
            {
                return _value;
            }

            float dt = (float)elapsed;
            float rawDerivative = (value - _value) / dt;
            _derivative += Alpha(_derivativeCutoff, dt) * (rawDerivative - _derivative);

            float cutoff = _minCutoff + _beta * MathF.Abs(_derivative) * valueScale;
            _value += Alpha(cutoff, dt) * (value - _value);
            _lastTimestamp = timestamp;
            return _value;
        }

        /// <summary>Clears the state; the next sample is returned unfiltered.</summary>
        public void Reset()
        {
            _isInitialized = false;
        }

        /// <summary>Smoothing factor of an exponential low-pass filter: α = 1 / (1 + τ/Te), τ = 1 / (2π·fc).</summary>
        private static float Alpha(float cutoff, float samplingPeriod)
        {
            float tau = 1f / (2f * MathF.PI * cutoff);
            return 1f / (1f + tau / samplingPeriod);
        }
    }
}
