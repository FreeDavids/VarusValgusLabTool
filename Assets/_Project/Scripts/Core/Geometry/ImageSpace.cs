using System;
using System.Numerics;

namespace VarusValgus.Core
{
    /// <summary>
    /// Helpers for converting normalized image coordinates into an isotropic space where
    /// angles and distances are geometrically correct.
    /// </summary>
    /// <remarks>
    /// Normalized coordinates divide x by the image width and y by the image height, so on a
    /// non-square image one unit of x and one unit of y are different physical lengths.
    /// Scaling x by the aspect ratio (width / height) expresses both axes in image heights.
    /// See Docs/metrics.md, "Coordinate conventions".
    /// </remarks>
    public static class ImageSpace
    {
        /// <summary>
        /// Numerical tolerance for segment lengths in isotropic units (image heights). Not a
        /// tunable threshold: a segment shorter than a millionth of the image has no defined
        /// direction or usable length.
        /// </summary>
        public const float MinLength = 1e-6f;

        /// <summary>True when <paramref name="aspectRatio"/> is a finite, positive number.</summary>
        public static bool IsValidAspectRatio(float aspectRatio)
        {
            return aspectRatio > 0f && !float.IsInfinity(aspectRatio);
        }

        /// <summary>
        /// Converts a normalized image point into isotropic units (image heights) by scaling x
        /// by <paramref name="aspectRatio"/>.
        /// </summary>
        /// <param name="normalized">Point in normalized image coordinates (0..1).</param>
        /// <param name="aspectRatio">Image width divided by image height.</param>
        public static Vector2 ToIsotropic(Vector2 normalized, float aspectRatio)
        {
            return new Vector2(normalized.X * aspectRatio, normalized.Y);
        }
    }
}
