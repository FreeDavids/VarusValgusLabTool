using System;
using System.Numerics;
using NUnit.Framework;

namespace VarusValgus.Core.Tests
{
    public class PoseFrameTests
    {
        [Test]
        public void LandmarkCount_MatchesBodyLandmarkEnum()
        {
            Assert.AreEqual(Enum.GetValues(typeof(BodyLandmark)).Length, PoseFrame.LandmarkCount);
        }

        [Test]
        public void BodyLandmark_ValuesAreContiguousFromZero()
        {
            var values = (int[])Enum.GetValues(typeof(BodyLandmark));
            Array.Sort(values);
            for (int i = 0; i < values.Length; i++)
            {
                Assert.AreEqual(i, values[i]);
            }
        }

        [Test]
        public void Set_ThenGet_ReturnsSameLandmark()
        {
            var frame = new PoseFrame(1f);
            var landmark = new Landmark(new Vector2(0.25f, 0.75f), 0.9f);

            frame.Set(BodyLandmark.LeftKnee, landmark);
            Landmark result = frame.Get(BodyLandmark.LeftKnee);

            Assert.AreEqual(new Vector2(0.25f, 0.75f), result.Position);
            Assert.AreEqual(0.9f, result.Visibility);
        }

        [Test]
        public void Set_DoesNotAffectOtherLandmarks()
        {
            var frame = new PoseFrame(1f);

            frame.Set(BodyLandmark.LeftKnee, new Landmark(new Vector2(0.5f, 0.5f), 1f));

            Assert.AreEqual(Vector2.Zero, frame.Get(BodyLandmark.RightKnee).Position);
            Assert.AreEqual(0f, frame.Get(BodyLandmark.RightKnee).Visibility);
        }

        [Test]
        public void Set_OverwritesPreviousValue()
        {
            var frame = new PoseFrame(1f);

            frame.Set(BodyLandmark.RightAnkle, new Landmark(new Vector2(0.1f, 0.1f), 0.2f));
            frame.Set(BodyLandmark.RightAnkle, new Landmark(new Vector2(0.3f, 0.4f), 0.8f));

            Assert.AreEqual(new Vector2(0.3f, 0.4f), frame.Get(BodyLandmark.RightAnkle).Position);
            Assert.AreEqual(0.8f, frame.Get(BodyLandmark.RightAnkle).Visibility);
        }

        [TestCase(0.49f, false)]
        [TestCase(0.5f, true)]
        [TestCase(0.51f, true)]
        public void IsVisible_ComparesAgainstThresholdInclusively(float visibility, bool expected)
        {
            var frame = new PoseFrame(1f);
            frame.Set(BodyLandmark.LeftHip, new Landmark(new Vector2(0.5f, 0.5f), visibility));

            Assert.AreEqual(expected, frame.IsVisible(BodyLandmark.LeftHip, 0.5f));
        }

        [Test]
        public void NewFrame_LandmarksAreNotVisibleForPositiveThreshold()
        {
            var frame = new PoseFrame(1f);

            Assert.IsFalse(frame.IsVisible(BodyLandmark.LeftHip, 0.01f));
        }

        [TestCase(-1)]
        [TestCase(PoseFrame.LandmarkCount)]
        public void UndefinedLandmark_Throws(int rawId)
        {
            var frame = new PoseFrame(1f);
            var id = (BodyLandmark)rawId;

            Assert.Throws<ArgumentOutOfRangeException>(() => frame.Get(id));
            Assert.Throws<ArgumentOutOfRangeException>(() => frame.Set(id, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => frame.IsVisible(id, 0.5f));
        }

        [Test]
        public void Timestamp_RoundTrips()
        {
            var frame = new PoseFrame(1f) { Timestamp = 12.345 };

            Assert.AreEqual(12.345, frame.Timestamp);
        }

        [Test]
        public void AspectRatio_FromConstructor_IsStored()
        {
            var frame = new PoseFrame(9f / 16f);

            Assert.AreEqual(0.5625f, frame.AspectRatio);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidAspectRatio_Throws(float aspectRatio)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PoseFrame(aspectRatio));

            var frame = new PoseFrame(1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => frame.AspectRatio = aspectRatio);
            Assert.AreEqual(1f, frame.AspectRatio);
        }
    }
}
