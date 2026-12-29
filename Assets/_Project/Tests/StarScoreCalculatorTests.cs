using NUnit.Framework;
using Game.Gameplay;

namespace Game.Tests
{
    public class StarScoreCalculatorTests
    {
        static readonly int[] Thresholds = { 0, 2, 4 };

        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 2)]
        [TestCase(4, 3)]
        [TestCase(9, 3)]
        public void Stars_FollowTheShotsLeft(int remainingShots, int expectedStars)
        {
            Assert.AreEqual(expectedStars, StarScoreCalculator.Calculate(remainingShots, Thresholds));
        }

        [Test]
        public void NoThresholds_GivesNoStars()
        {
            Assert.AreEqual(0, StarScoreCalculator.Calculate(5, null));
        }
    }
}
