using System;
using System.Numerics;

namespace VarusValgus.Core
{
    /// <summary>
    /// Smooths the landmarks of successive <see cref="PoseFrame"/>s in place with one
    /// <see cref="OneEuroFilter"/> per landmark axis, gated by landmark visibility.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Filtering runs in isotropic space (see <see cref="ImageSpace"/>), so both axes behave the same.</item>
    /// <item>The speed is scaled by 1 / object size (largest side of the visible landmarks' bounding
    /// box), so the response does not depend on the subject's distance to the camera.</item>
    /// <item>A landmark below the visibility threshold is left untouched and does not update its filter.
    /// If it stays invisible longer than the maximum gap, its filter is reset.</item>
    /// <item>A change of aspect ratio resets all filters.</item>
    /// </list>
    /// All state is allocated in the constructor; <see cref="Apply"/> does not allocate.
    /// See Docs/metrics.md §3.
    /// </remarks>
    public sealed class PoseFrameFilter
    {
        private readonly OneEuroFilter[] _xFilters = new OneEuroFilter[PoseFrame.LandmarkCount];
        private readonly OneEuroFilter[] _yFilters = new OneEuroFilter[PoseFrame.LandmarkCount];
        private readonly double[] _lastUpdateTimestamps = new double[PoseFrame.LandmarkCount];
        private readonly float _visibilityThreshold;
        private readonly double _maxGapSeconds;
        private float _aspectRatio = float.NaN;

        /// <summary>Creates the filter bank.</summary>
        /// <param name="minCutoff">1€ minimum cutoff in Hz (&gt; 0).</param>
        /// <param name="beta">1€ cutoff slope (≥ 0), in units of object sizes per second.</param>
        /// <param name="derivativeCutoff">1€ derivative cutoff in Hz (&gt; 0).</param>
        /// <param name="visibilityThreshold">Minimum visibility (0..1) for a landmark to update its filter.</param>
        /// <param name="maxGapSeconds">Longest invisible period (≥ 0) after which a landmark's filter is reset.</param>
        /// <exception cref="ArgumentOutOfRangeException">A parameter is out of range.</exception>
        public PoseFrameFilter(
            float minCutoff, float beta, float derivativeCutoff, float visibilityThreshold, double maxGapSeconds)
        {
            if (!(maxGapSeconds >= 0d) || double.IsInfinity(maxGapSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(maxGapSeconds), maxGapSeconds, "Must be finite and >= 0.");
            }

            for (int i = 0; i < PoseFrame.LandmarkCount; i++)
            {
                _xFilters[i] = new OneEuroFilter(minCutoff, beta, derivativeCutoff);
                _yFilters[i] = new OneEuroFilter(minCutoff, beta, derivativeCutoff);
            }

            _visibilityThreshold = visibilityThreshold;
            _maxGapSeconds = maxGapSeconds;
        }

        /// <summary>
        /// Replaces the positions of the visible landmarks of <paramref name="frame"/> with
        /// their filtered values. Visibility values are not modified.
        /// </summary>
        /// <remarks>
        /// If fewer than two distinct visible landmarks define an object size, the frame is left
        /// unchanged (as MediaPipe does below its minimum object scale).
        /// </remarks>
        public void Apply(PoseFrame frame)
        {
            if (frame == null)
            {
                throw new ArgumentNullException(nameof(frame));
            }

            float aspectRatio = frame.AspectRatio;
            if (aspectRatio != _aspectRatio)
            {
                Reset();
                _aspectRatio = aspectRatio;
            }

            float objectSize = ComputeObjectSize(frame, aspectRatio);
            if (!(objectSize >= ImageSpace.MinLength))
            {
                return;
            }

            float valueScale = 1f / objectSize;
            double timestamp = frame.Timestamp;

            for (int i = 0; i < PoseFrame.LandmarkCount; i++)
            {
                var id = (BodyLandmark)i;
                Landmark landmark = frame.Get(id);
                if (!IsUsable(landmark))
                {
                    continue;
                }

                OneEuroFilter xFilter = _xFilters[i];
                OneEuroFilter yFilter = _yFilters[i];

                if (xFilter.IsInitialized && timestamp - _lastUpdateTimestamps[i] > _maxGapSeconds)
                {
                    xFilter.Reset();
                    yFilter.Reset();
                }

                if (!xFilter.IsInitialized || timestamp > _lastUpdateTimestamps[i])
                {
                    _lastUpdateTimestamps[i] = timestamp;
                }

                Vector2 iso = ImageSpace.ToIsotropic(landmark.Position, aspectRatio);
                float x = xFilter.Filter(iso.X, timestamp, valueScale);
                float y = yFilter.Filter(iso.Y, timestamp, valueScale);

                frame.Set(id, new Landmark(new Vector2(x / aspectRatio, y), landmark.Visibility));
            }
        }

        /// <summary>Clears all filter state.</summary>
        public void Reset()
        {
            for (int i = 0; i < PoseFrame.LandmarkCount; i++)
            {
                _xFilters[i].Reset();
                _yFilters[i].Reset();
            }
        }

        private bool IsUsable(Landmark landmark)
        {
            return landmark.Visibility >= _visibilityThreshold
                && !float.IsNaN(landmark.Position.X)
                && !float.IsNaN(landmark.Position.Y);
        }

        private float ComputeObjectSize(PoseFrame frame, float aspectRatio)
        {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            bool any = false;

            for (int i = 0; i < PoseFrame.LandmarkCount; i++)
            {
                Landmark landmark = frame.Get((BodyLandmark)i);
                if (!IsUsable(landmark))
                {
                    continue;
                }

                Vector2 iso = ImageSpace.ToIsotropic(landmark.Position, aspectRatio);
                minX = MathF.Min(minX, iso.X);
                minY = MathF.Min(minY, iso.Y);
                maxX = MathF.Max(maxX, iso.X);
                maxY = MathF.Max(maxY, iso.Y);
                any = true;
            }

            return any ? MathF.Max(maxX - minX, maxY - minY) : 0f;
        }
    }
}
