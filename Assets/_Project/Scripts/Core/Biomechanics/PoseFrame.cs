using System;

namespace VarusValgus.Core
{
    /// <summary>
    /// The set of <see cref="BodyLandmark"/> positions for one video frame.
    /// </summary>
    /// <remarks>
    /// Designed to be allocated once and reused every frame: the landmark storage is
    /// created in the constructor and only overwritten afterwards, so the per-frame
    /// hot path does not allocate.
    /// </remarks>
    public sealed class PoseFrame
    {
        /// <summary>Number of values in <see cref="BodyLandmark"/>.</summary>
        public const int LandmarkCount = 12;

        private readonly Landmark[] _landmarks = new Landmark[LandmarkCount];
        private float _aspectRatio;

        /// <summary>Creates an empty frame for an image with the given aspect ratio.</summary>
        /// <param name="aspectRatio">Image width divided by image height.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="aspectRatio"/> is not finite and positive.</exception>
        public PoseFrame(float aspectRatio)
        {
            AspectRatio = aspectRatio;
        }

        /// <summary>Capture time of the frame, in seconds. Used by time-based filters.</summary>
        public double Timestamp { get; set; }

        /// <summary>
        /// Image width divided by image height. Needed to measure angles and distances
        /// correctly, because normalized x and y have different scales on non-square images.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is not finite and positive.</exception>
        public float AspectRatio
        {
            get => _aspectRatio;
            set
            {
                if (!ImageSpace.IsValidAspectRatio(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Aspect ratio must be finite and positive.");
                }

                _aspectRatio = value;
            }
        }

        /// <summary>Returns the stored landmark.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="id"/> is not a defined landmark.</exception>
        public Landmark Get(BodyLandmark id)
        {
            return _landmarks[ToIndex(id)];
        }

        /// <summary>Overwrites the stored landmark.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="id"/> is not a defined landmark.</exception>
        public void Set(BodyLandmark id, Landmark landmark)
        {
            _landmarks[ToIndex(id)] = landmark;
        }

        /// <summary>
        /// True when the landmark's visibility is greater than or equal to <paramref name="threshold"/>.
        /// </summary>
        /// <param name="id">Landmark to check.</param>
        /// <param name="threshold">Minimum visibility (0..1), taken from the thresholds settings.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="id"/> is not a defined landmark.</exception>
        public bool IsVisible(BodyLandmark id, float threshold)
        {
            return _landmarks[ToIndex(id)].Visibility >= threshold;
        }

        private static int ToIndex(BodyLandmark id)
        {
            int index = (int)id;
            if ((uint)index >= LandmarkCount)
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "Undefined body landmark.");
            }

            return index;
        }
    }
}
