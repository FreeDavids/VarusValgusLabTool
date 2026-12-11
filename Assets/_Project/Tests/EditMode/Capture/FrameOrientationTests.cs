using System;
using NUnit.Framework;
using UnityEngine;

namespace VarusValgus.Capture.Tests
{
    /// <summary>
    /// UV convention: origin bottom-left, v up. "Top-left" of an image is UV (0, 1).
    /// Each case states which source corner must appear in which output corner.
    /// </summary>
    public class FrameOrientationTests
    {
        private const float Tolerance = 1e-6f;

        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);

        private static void AssertUv(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, "u");
            Assert.AreEqual(expected.y, actual.y, Tolerance, "v");
        }

        [Test]
        public void Identity_SamplesSameUv()
        {
            var orientation = new FrameOrientation(0, false, false);

            AssertUv(new Vector2(0.2f, 0.7f), orientation.SourceUv(new Vector2(0.2f, 0.7f)));
        }

        [Test]
        public void Rotate90Clockwise_SourceTopLeftAppearsTopRight()
        {
            var orientation = new FrameOrientation(90, false, false);

            AssertUv(TopLeft, orientation.SourceUv(TopRight));
            AssertUv(BottomLeft, orientation.SourceUv(TopLeft));
            AssertUv(BottomRight, orientation.SourceUv(BottomLeft));
        }

        [Test]
        public void Rotate180_SwapsOppositeCorners()
        {
            var orientation = new FrameOrientation(180, false, false);

            AssertUv(new Vector2(0.8f, 0.3f), orientation.SourceUv(new Vector2(0.2f, 0.7f)));
        }

        [Test]
        public void Rotate270Clockwise_SourceTopRightAppearsTopLeft()
        {
            var orientation = new FrameOrientation(270, false, false);

            AssertUv(TopRight, orientation.SourceUv(TopLeft));
            AssertUv(TopLeft, orientation.SourceUv(BottomLeft));
        }

        [Test]
        public void MirrorX_FlipsHorizontally()
        {
            var orientation = new FrameOrientation(0, true, false);

            AssertUv(new Vector2(0.8f, 0.7f), orientation.SourceUv(new Vector2(0.2f, 0.7f)));
        }

        [Test]
        public void FlipY_FlipsSourceVertically()
        {
            var orientation = new FrameOrientation(0, false, true);

            AssertUv(new Vector2(0.2f, 0.3f), orientation.SourceUv(new Vector2(0.2f, 0.7f)));
        }

        [Test]
        public void MirrorIsAppliedAfterRotation()
        {
            // Rotate 90° clockwise, then mirror the upright frame: the source top-left corner,
            // which rotation puts at the top-right, ends up at the top-left.
            var orientation = new FrameOrientation(90, true, false);

            AssertUv(TopLeft, orientation.SourceUv(TopLeft));
        }

        [TestCase(-90, 270)]
        [TestCase(450, 90)]
        [TestCase(360, 0)]
        public void Rotation_IsNormalized(int input, int expected)
        {
            Assert.AreEqual(expected, new FrameOrientation(input, false, false).RotationDegrees);
        }

        [TestCase(45)]
        [TestCase(-10)]
        public void RotationNotMultipleOf90_Throws(int rotation)
        {
            Assert.Throws<ArgumentException>(() => new FrameOrientation(rotation, false, false));
        }

        [TestCase(0, 1280, 720)]
        [TestCase(90, 720, 1280)]
        [TestCase(180, 1280, 720)]
        [TestCase(270, 720, 1280)]
        public void OutputSize_SwapsForQuarterTurns(int rotation, int expectedWidth, int expectedHeight)
        {
            Vector2Int size = new FrameOrientation(rotation, false, false).GetOutputSize(1280, 720);

            Assert.AreEqual(new Vector2Int(expectedWidth, expectedHeight), size);
        }

        [Test]
        public void UvTransform_MatchesSourceUv_ForAllCombinations()
        {
            var samples = new[] { BottomLeft, TopRight, new Vector2(0.2f, 0.7f), new Vector2(0.9f, 0.1f) };

            foreach (int rotation in new[] { 0, 90, 180, 270 })
            {
                foreach (bool mirrorX in new[] { false, true })
                {
                    foreach (bool flipY in new[] { false, true })
                    {
                        var orientation = new FrameOrientation(rotation, mirrorX, flipY);
                        orientation.GetUvTransform(out Vector4 row0, out Vector4 row1);

                        foreach (Vector2 uv in samples)
                        {
                            var fromTransform = new Vector2(
                                row0.x * uv.x + row0.y * uv.y + row0.z,
                                row1.x * uv.x + row1.y * uv.y + row1.z);
                            AssertUv(orientation.SourceUv(uv), fromTransform);
                        }
                    }
                }
            }
        }
    }
}
