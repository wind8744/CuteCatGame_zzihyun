using System;
using System.IO;
using NUnit.Framework;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>
    /// 첫 실행에서 엔딩까지의 시간의 어림 (M1 의 가정). 타수는 보이는 것만 아는 봇의 평균(HoleStamps 의 Sight), 구르는 시간은 그 홀의 티에서 친 톡들의 평균이고,
    /// 사람이 보고 겨누는 시간만 아래에 정한 값이다. 홀을 고쳐 길이가 크게 달라지면 여기서 드러난다.
    /// </summary>
    public sealed class FirstRunLengthTests
    {
        // 정한 값 (초)
        private const double AimTime = 3.5;
        private const double SlowTime = 1.6;
        private const double HoleStart = 2.5;
        private const double ResultTime = 2.6;
        private const double StoryTime = 5.0;
        private const double EndingTime = 45.0;
        private const int Stories = 4;

        // 마음에 안 들어 다시 하는 판 (홀마다)
        private const double Retries = 1.5;

        [Test]
        public void FirstRun_AtTheSpeedOfTheSightBot_IsWithinTheEstimate()
        {
            const int Directions = 36;
            StampBook stamps = StampBook.Parse(File.ReadAllText(GolfPaths.HoleStamps));
            ShotTuning tuning = ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText));
            double strokes = 0.0;
            double rolled = 0.0;
            foreach (HoleSource source in HoleSource.ReadAll())
            {
                HoleData hole = HoleText.Parse(source.Text);
                var field = new Field(hole, tuning);
                var stroke = new Stroke(field, new WalkMap(field));
                double seconds = 0.0;
                foreach (double range in new[] { 6.0, 9.0 })
                {
                    for (int i = 0; i < Directions; i++)
                    {
                        stroke.Begin(hole.TeeX, hole.TeeY, ShotInput.FromAngle(i * 2.0 * Math.PI / Directions, range, tuning));
                        seconds += stroke.LastTick / (double)SimClock.TicksPerSecond / (2 * Directions);
                    }
                }

                double count = stamps.ScoreOf(source.FileName).Sight;
                strokes += count;
                rolled += count * seconds;
            }

            double round = strokes * (AimTime + SlowTime) + rolled + 36 * (HoleStart + ResultTime);
            double once = (round + Stories * StoryTime + EndingTime) / 60.0;
            double again = once + Retries * (round - 36 * ResultTime) / 60.0;
            TestContext.WriteLine("타수 " + strokes.ToString("0.0") + ", 구른 시간 " + rolled.ToString("0") + "초, 한 번씩 " + once.ToString("0.0") + "분, 홀마다 " + Retries + "판 더 " + again.ToString("0.0") + "분");
            Assert.Greater(once, 8.0);
            Assert.Less(again, 45.0);
        }
    }
}
