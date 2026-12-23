#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatGolf.Sim;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>서른여섯 홀을 진짜 입력으로 끝까지 한다: 당겨서 톡, 눌러서 느려지면 골라서 치기, 홀인. 막히는 홀이 없는지 본다.</summary>
    public sealed class HolePlaythroughTests : HoleSceneTestBase
    {
        private const int Tries = 8;
        private const float PounceLength = 12f;
        private const float WideEnough = 15f;

        [UnityTest]
        public IEnumerator Hole_PlayedByTouch_IsHoled([ValueSource(typeof(HoleBot), nameof(HoleBot.ShortHoles))] int number)
        {
            (double degrees, double range) = HoleBot.RouteOf(number);
            yield return LoadHole(number);
            var bot = new HoleBot();
            int tries = 0;
            for (; tries < Tries && !Play.Session.IsHoled; tries++)
            {
                if (tries > 0) Runner.Restart();
                yield return Pull(PullFor(degrees, range));
                Assert.AreEqual(1, Play.Session.Strokes);
                yield return Touch(First, TouchPhase.Began, Vector2.zero);

                // 처음 몇 판은 넉넉한 때를 기다리고, 그래도 안 되면 좁은 때라도 친다
                float width = tries < Tries / 2 ? WideEnough : 1f;
                yield return WaitUntil(() => !Play.Session.IsRolling || bot.TryFind(Play) && bot.Width >= width, "좋은 때");
                Vector2 pull = -Toward(bot.Degrees) * PounceLength;
                yield return Touch(First, TouchPhase.Moved, pull);
                yield return Touch(First, TouchPhase.Ended, pull);
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Assert.IsTrue(Play.Session.IsHoled, "못 넣은 홀 " + number);
            Assert.AreEqual(1, Play.Session.Strokes);
            TestContext.WriteLine("홀 " + number + ": " + tries + "번째 판, 덮친 틱 " + Stroke.ContactTick + ", 폭 " + bot.Width + "도");
        }

        /// <summary>한 타로 못 넣는 긴 홀. 첫 타를 세울 곳에 세우고, 거기서 넣을 톡을 찾아 친다.</summary>
        [UnityTest]
        public IEnumerator LongHole_PlayedByTouch_IsHoledWithinPar([ValueSource(typeof(HoleBot), nameof(HoleBot.LongHoles))] int number)
        {
            Vector2[] stops = HoleBot.StopsOf(number);
            yield return LoadHole(number);
            var bot = new HoleBot();
            for (int tries = 0; tries < Tries && !Play.Session.IsHoled; tries++)
            {
                if (tries > 0) Runner.Restart();
                foreach (Vector2 stop in stops)
                {
                    (double degrees, double range) = HoleBot.TapToward(Play, stop);
                    yield return Pull(PullFor(degrees, range));
                    yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
                }

                while (Play.Session.CanTap && Play.Session.Strokes < Play.Field.Hole.Par)
                {
                    (double degrees, double range) = HoleBot.PlanFrom(Play);
                    yield return Pull(PullFor(degrees, range));
                    yield return Touch(First, TouchPhase.Began, Vector2.zero);
                    yield return WaitUntil(() => !Play.Session.IsRolling || bot.TryFind(Play), "좋은 때");
                    Vector2 pull = Play.Session.IsRolling ? -Toward(bot.Degrees) * PounceLength : Vector2.zero;
                    yield return Touch(First, TouchPhase.Moved, pull);
                    yield return Touch(First, TouchPhase.Ended, pull);
                    yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
                }
            }

            Assert.IsTrue(Play.Session.IsHoled);
            Assert.LessOrEqual(Play.Session.Strokes, Play.Field.Hole.Par);
            TestContext.WriteLine("홀 " + number + ": " + Play.Session.Strokes + "타");
        }

        [UnityTest]
        public IEnumerator Touch_AfterHoled_OpensTheNextHoleOnlyAfterAWhile()
        {
            yield return LoadHole(1);
            for (int i = 0; i < Tries && !Play.Session.IsHoled; i++)
            {
                if (i > 0) Runner.Restart();
                yield return Pull(PullFor(StraightDegrees(), 7.0));
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Assert.IsTrue(Play.Session.IsHoled);
            yield return Pull(Vector2.zero);
            Assert.AreEqual(1, Game.HoleNumber);
            yield return new WaitForSeconds(1.4f);
            yield return Pull(Vector2.zero);
            Assert.AreEqual(2, Game.HoleNumber);
            Assert.AreEqual(0, Play.Session.Strokes, "넘긴 손가락이 다음 홀을 치지 않는다");
        }

        private double StraightDegrees()
        {
            HoleData hole = Play.Field.Hole;
            return Mathf.Atan2((float)(hole.CupY - hole.TeeY), (float)(hole.CupX - hole.TeeX)) * Mathf.Rad2Deg;
        }
    }
}
#endif
