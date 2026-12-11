using System;
using System.Numerics;
using NUnit.Framework;

namespace VarusValgus.Core.Tests
{
    public class PoseFrameFilterTests
    {
        private const double Dt = 1.0 / 30.0;
        private const float VisibilityThreshold = 0.5f;
        private const double MaxGapSeconds = 0.5;

        private static readonly Vector2 KneeA = new Vector2(0.60f, 0.65f);
        private static readonly Vector2 KneeB = new Vector2(0.65f, 0.65f);

        private static PoseFrameFilter CreateFilter(float beta = 0f)
        {
            return new PoseFrameFilter(1f, beta, 1f, VisibilityThreshold, MaxGapSeconds);
        }

        /// <summary>
        /// A standing pose (subject's left on image right). Bounding box: x 0.4–0.6, y 0.2–0.88,
        /// so the object size is 0.68 on a square image.
        /// </summary>
        private static PoseFrame CreateFrame(double timestamp, float aspectRatio = 1f, float scale = 1f)
        {
            var frame = new PoseFrame(aspectRatio) { Timestamp = timestamp };
            Set(frame, BodyLandmark.LeftShoulder, 0.6f, 0.20f, scale);
            Set(frame, BodyLandmark.RightShoulder, 0.4f, 0.20f, scale);
            Set(frame, BodyLandmark.LeftHip, 0.6f, 0.45f, scale);
            Set(frame, BodyLandmark.RightHip, 0.4f, 0.45f, scale);
            Set(frame, BodyLandmark.LeftKnee, KneeA.X, KneeA.Y, scale);
            Set(frame, BodyLandmark.RightKnee, 0.4f, 0.65f, scale);
            Set(frame, BodyLandmark.LeftAnkle, 0.6f, 0.85f, scale);
            Set(frame, BodyLandmark.RightAnkle, 0.4f, 0.85f, scale);
            Set(frame, BodyLandmark.LeftHeel, 0.6f, 0.87f, scale);
            Set(frame, BodyLandmark.RightHeel, 0.4f, 0.87f, scale);
            Set(frame, BodyLandmark.LeftFootIndex, 0.6f, 0.88f, scale);
            Set(frame, BodyLandmark.RightFootIndex, 0.4f, 0.88f, scale);
            return frame;
        }

        private static void Set(PoseFrame frame, BodyLandmark id, float x, float y, float scale, float visibility = 1f)
        {
            frame.Set(id, new Landmark(new Vector2(x, y) * scale, visibility));
        }

        private static void SetKnee(PoseFrame frame, Vector2 position, float visibility = 1f, float scale = 1f)
        {
            Set(frame, BodyLandmark.LeftKnee, position.X, position.Y, scale, visibility);
        }

        [TestCase(1f)]
        [TestCase(9f / 16f)]
        public void StaticPose_IsUnchanged(float aspectRatio)
        {
            var filter = CreateFilter(beta: 1f);

            for (int i = 0; i < 30; i++)
            {
                PoseFrame frame = CreateFrame(i * Dt, aspectRatio);
                filter.Apply(frame);

                Vector2 knee = frame.Get(BodyLandmark.LeftKnee).Position;
                Assert.AreEqual(KneeA.X, knee.X, 1e-6f);
                Assert.AreEqual(KneeA.Y, knee.Y, 1e-6f);
            }
        }

        [Test]
        public void MovingLandmark_IsSmoothed()
        {
            var filter = CreateFilter();
            filter.Apply(CreateFrame(0.0));

            PoseFrame frame = CreateFrame(Dt);
            SetKnee(frame, KneeB);
            filter.Apply(frame);

            float x = frame.Get(BodyLandmark.LeftKnee).Position.X;
            Assert.Greater(x, KneeA.X);
            Assert.Less(x, KneeB.X);
        }

        [Test]
        public void InvisibleLandmark_IsUntouchedAndDoesNotUpdateFilter()
        {
            var filter = CreateFilter();
            filter.Apply(CreateFrame(0.0));

            PoseFrame hidden = CreateFrame(Dt);
            SetKnee(hidden, KneeB, visibility: 0.1f);
            filter.Apply(hidden);

            Assert.AreEqual(KneeB, hidden.Get(BodyLandmark.LeftKnee).Position);
            Assert.AreEqual(0.1f, hidden.Get(BodyLandmark.LeftKnee).Visibility);

            // Back at A within the gap: the filter state is still A, so the output is exactly A.
            PoseFrame visible = CreateFrame(2 * Dt);
            filter.Apply(visible);

            Assert.AreEqual(KneeA.X, visible.Get(BodyLandmark.LeftKnee).Position.X, 1e-6f);
        }

        [Test]
        public void GapLongerThanMax_ResetsLandmarkFilter()
        {
            var filter = CreateFilter();
            filter.Apply(CreateFrame(0.0));

            PoseFrame frame = CreateFrame(MaxGapSeconds + 0.1);
            SetKnee(frame, KneeB);
            filter.Apply(frame);

            Assert.AreEqual(KneeB.X, frame.Get(BodyLandmark.LeftKnee).Position.X, 1e-6f);
        }

        [Test]
        public void AspectRatioChange_ResetsAllFilters()
        {
            var filter = CreateFilter();
            filter.Apply(CreateFrame(0.0, aspectRatio: 1f));

            PoseFrame frame = CreateFrame(Dt, aspectRatio: 0.5f);
            SetKnee(frame, KneeB);
            filter.Apply(frame);

            Assert.AreEqual(KneeB.X, frame.Get(BodyLandmark.LeftKnee).Position.X, 1e-6f);
        }

        [Test]
        public void Smoothing_IsIndependentOfSubjectSizeInImage()
        {
            // The same movement at half the size must progress by the same fraction,
            // because the speed is normalized by the object size.
            float Progress(float scale)
            {
                var filter = CreateFilter(beta: 1f);
                filter.Apply(CreateFrame(0.0, scale: scale));

                PoseFrame frame = CreateFrame(Dt, scale: scale);
                SetKnee(frame, KneeB, scale: scale);
                filter.Apply(frame);

                float x = frame.Get(BodyLandmark.LeftKnee).Position.X;
                return (x - KneeA.X * scale) / ((KneeB.X - KneeA.X) * scale);
            }

            Assert.AreEqual(Progress(1f), Progress(0.5f), 1e-4f);
        }

        [Test]
        public void FewerThanTwoVisibleLandmarks_LeavesFrameUnchanged()
        {
            var filter = CreateFilter();

            PoseFrame first = CreateFrame(0.0);
            HideAllButLeftKnee(first);
            filter.Apply(first);

            PoseFrame second = CreateFrame(Dt);
            HideAllButLeftKnee(second);
            SetKnee(second, KneeB);
            filter.Apply(second);

            Assert.AreEqual(KneeB, second.Get(BodyLandmark.LeftKnee).Position);
        }

        [Test]
        public void NullFrame_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CreateFilter().Apply(null));
        }

        [Test]
        public void NegativeMaxGap_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseFrameFilter(1f, 0f, 1f, VisibilityThreshold, -1.0));
        }

        private static void HideAllButLeftKnee(PoseFrame frame)
        {
            for (int i = 0; i < PoseFrame.LandmarkCount; i++)
            {
                var id = (BodyLandmark)i;
                if (id != BodyLandmark.LeftKnee)
                {
                    frame.Set(id, new Landmark(frame.Get(id).Position, 0f));
                }
            }
        }
    }
}
