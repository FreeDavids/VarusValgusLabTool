using System.Numerics;

namespace VarusValgus.Core
{
    /// <summary>
    /// Bilateral separation metrics in the frontal plane: hip width, knee and ankle
    /// separation normalized by hip width, and the knee-to-ankle separation ratio (KASR).
    /// </summary>
    /// <remarks>
    /// All inputs are normalized, un-mirrored image coordinates; distances are Euclidean and
    /// measured in isotropic space (see <see cref="ImageSpace"/>). These metrics are bilateral:
    /// they cannot tell which knee moves medially; per-leg feedback uses
    /// <see cref="FppaCalculator"/>. See Docs/metrics.md §2.
    /// </remarks>
    public static class SeparationMetrics
    {
        /// <summary>
        /// Distance between the hip keypoints, in image heights. Denominator of every
        /// hip-width normalization. See Docs/metrics.md §2.2.
        /// </summary>
        /// <returns>The distance, or <see cref="float.NaN"/> if the aspect ratio is invalid or any input is NaN.</returns>
        public static float HipWidth(Vector2 leftHip, Vector2 rightHip, float aspectRatio)
        {
            return Distance(leftHip, rightHip, aspectRatio);
        }

        /// <summary>
        /// Knee separation divided by hip width (dimensionless). Secondary metric: it is
        /// strongly influenced by hip frontal-plane angle and stance width. See Docs/metrics.md §2.3.
        /// </summary>
        /// <returns>The ratio, or <see cref="float.NaN"/> when the hip width is below <see cref="ImageSpace.MinLength"/>.</returns>
        public static float NormalizedKneeSeparation(
            Vector2 leftHip, Vector2 rightHip, Vector2 leftKnee, Vector2 rightKnee, float aspectRatio)
        {
            return Ratio(Distance(leftKnee, rightKnee, aspectRatio), Distance(leftHip, rightHip, aspectRatio));
        }

        /// <summary>
        /// Ankle separation divided by hip width (dimensionless): normalized stance width.
        /// See Docs/metrics.md §2.3.
        /// </summary>
        /// <returns>The ratio, or <see cref="float.NaN"/> when the hip width is below <see cref="ImageSpace.MinLength"/>.</returns>
        public static float NormalizedAnkleSeparation(
            Vector2 leftHip, Vector2 rightHip, Vector2 leftAnkle, Vector2 rightAnkle, float aspectRatio)
        {
            return Ratio(Distance(leftAnkle, rightAnkle, aspectRatio), Distance(leftHip, rightHip, aspectRatio));
        }

        /// <summary>
        /// Knee-to-ankle separation ratio: knee separation divided by ankle separation.
        /// 1 = knees over ankles, &lt; 1 = knees medial to ankles (valgus pattern),
        /// &gt; 1 = knees lateral. Scale-invariant by construction. See Docs/metrics.md §2.4.
        /// </summary>
        /// <returns>The ratio, or <see cref="float.NaN"/> when the ankle separation is below <see cref="ImageSpace.MinLength"/>.</returns>
        public static float Kasr(
            Vector2 leftKnee, Vector2 rightKnee, Vector2 leftAnkle, Vector2 rightAnkle, float aspectRatio)
        {
            return Ratio(Distance(leftKnee, rightKnee, aspectRatio), Distance(leftAnkle, rightAnkle, aspectRatio));
        }

        private static float Distance(Vector2 a, Vector2 b, float aspectRatio)
        {
            if (!ImageSpace.IsValidAspectRatio(aspectRatio))
            {
                return float.NaN;
            }

            return Vector2.Distance(ImageSpace.ToIsotropic(a, aspectRatio), ImageSpace.ToIsotropic(b, aspectRatio));
        }

        private static float Ratio(float numerator, float denominator)
        {
            // The negated comparison also catches a NaN denominator; a NaN numerator propagates.
            return denominator >= ImageSpace.MinLength ? numerator / denominator : float.NaN;
        }
    }
}
