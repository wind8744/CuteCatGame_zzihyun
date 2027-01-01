using NUnit.Framework;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>연습 여섯 (M2 §5.8): 가르친 대로 치면 되고, 배우는 것만 빼면 안 된다.</summary>
    public sealed class CaromLessonTests
    {
        private const int Shots = 500;

        private readonly CaromData _data = new CaromData(new PoolData(PoolPaths.DataSources), PoolPaths.DataSources);

        [Test]
        public void Lesson_WorksAsTaught_AndNotOtherwise([ValueSource(nameof(Names))] string name)
        {
            var check = new CaromLessonCheck(_data, name);

            Assert.GreaterOrEqual(check.Taught(Shots), 90.0);
            Assert.LessOrEqual(check.Untaught(Shots), 10.0);
            Assert.LessOrEqual(check.Untouched(Shots), 10.0);
        }

        [Test]
        public void TheThirdOfFour_IsAboutTheHeldBall()
        {
            CaromLesson lesson = _data.Lesson("Four3");
            var match = new CaromMatch(lesson.ToSetup(_data.Tuning, _data.Table));
            match.Lay(lesson);

            Assert.AreEqual(CaromBalls.FirstRed, match.HeldBy(1));
            Assert.IsFalse(match.PullOf(1).IsMoved, "놓은 그대로 보여 준다");
            Assert.AreEqual(CaromBalls.None, match.HeldBy(0));
        }

        private static string[] Names() => new CaromData(new PoolData(PoolPaths.DataSources), PoolPaths.DataSources).NamesOf(CaromData.Lessons);
    }
}
