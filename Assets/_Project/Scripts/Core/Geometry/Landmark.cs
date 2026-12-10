using System.Numerics;

namespace VarusValgus.Core
{
    /// <summary>
    /// A single 2D body landmark in normalized image coordinates.
    /// </summary>
    /// <remarks>
    /// Coordinates are in the range 0..1 with the origin at the top-left corner,
    /// x pointing right and y pointing down, after un-mirroring the camera image.
    /// Only 2D is stored: the analysis is in the frontal plane and the model's
    /// depth estimate is not reliable enough to be used.
    /// </remarks>
    public readonly struct Landmark
    {
        /// <summary>Position in normalized image coordinates (0..1, top-left origin, y down).</summary>
        public Vector2 Position { get; }

        /// <summary>Model confidence that the landmark is visible, in the range 0..1.</summary>
        public float Visibility { get; }

        /// <summary>Creates a landmark from a normalized position and a visibility score.</summary>
        /// <param name="position">Normalized image coordinates (0..1, top-left origin, y down).</param>
        /// <param name="visibility">Visibility score in the range 0..1.</param>
        public Landmark(Vector2 position, float visibility)
        {
            Position = position;
            Visibility = visibility;
        }
    }
}
