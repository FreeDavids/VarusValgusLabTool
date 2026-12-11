using System.Numerics;
using NUnit.Framework;

namespace VarusValgus.Core.Tests
{
    public class ImageSpaceTests
    {
        [Test]
        public void ToIsotropic_ScalesXByAspectRatio_KeepsY()
        {
            Vector2 result = ImageSpace.ToIsotropic(new Vector2(0.8f, 0.4f), 9f / 16f);

            Assert.AreEqual(0.45f, result.X, 1e-6f);
            Assert.AreEqual(0.4f, result.Y);
        }

        [Test]
        public void ToIsotropic_SquareImage_IsIdentity()
        {
            Assert.AreEqual(new Vector2(0.3f, 0.7f), ImageSpace.ToIsotropic(new Vector2(0.3f, 0.7f), 1f));
        }

        [TestCase(1f, true)]
        [TestCase(0.5625f, true)]
        [TestCase(0f, false)]
        [TestCase(-1f, false)]
        [TestCase(float.NaN, false)]
        [TestCase(float.PositiveInfinity, false)]
        public void IsValidAspectRatio(float aspectRatio, bool expected)
        {
            Assert.AreEqual(expected, ImageSpace.IsValidAspectRatio(aspectRatio));
        }
    }
}
