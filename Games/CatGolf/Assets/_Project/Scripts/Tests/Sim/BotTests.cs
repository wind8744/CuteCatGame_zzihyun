using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>봇과 한 수 찾기. 홀 36개를 다 푸는 것은 몇 분이 걸려 실행기(Tools/HoleRunner)가 한다.</summary>
    public sealed class BotTests
    {
        // 곧은 길의 끝에 컵이 있다. 톡만으로도 된다.
        private const string Straight = "size 6 9 / par 2 / tee 0 1.5 / cup 0 6.5 / wall high -2 0.4 2 0.4 2 8 -2 8 close";

        // 벽이 가운데를 막아, 톡만으로는 거의 안 되고 문턱에서 꺾어야 한다
        private const string Corner = "size 7 9 / par 2 / tee -2 1.5 / cup 2 3.2 / wall high -3 0.4 3 0.4 3 7.4 -3 7.4 close / wall high 0 0.4 0 5.2";

        [Test]
        public void Ace_OnStraightHole_IsFoundWithoutPounce()
        {
            List<AceRoute> routes = Search(Straight, false).FindRoutes(1);

            Assert.Greater(routes[0].Chance, 0.9);
            Assert.AreEqual(0, routes[0].PounceShare);
        }

        [Test]
        public void Ace_AroundCorner_NeedsPounce_AndIsRepeatable()
        {
            List<AceRoute> plain = Search(Corner, false).FindRoutes(1);
            AceRoute route = Search(Corner, true).FindRoutes(1)[0];
            AceRoute again = Search(Corner, true).FindRoutes(1)[0];

            Assert.Greater(route.Chance, 0.6);
            Assert.Greater(route.PounceShare, 0.9);
            Assert.Less(plain.Count > 0 ? plain[0].Chance : 0, route.Chance);
            Assert.AreEqual(route.Chance, again.Chance, "여러 스레드로 풀어도 답이 같다");
            Assert.AreEqual(route.Angle, again.Angle);
        }

        // 오늘의 홀은 외운 답이 통하지 않아야 한다 (허브 §9.2)
        [Test]
        public void Replay_OfAnAnswer_WorksOnItsHole_NotOnAMovedCup()
        {
            AceSearch search = Search(Corner, true);
            AceAnswer answer = search.AnswerOf(search.FindRoutes(1)[0]);
            HoleData hole = HoleText.Parse(Corner);
            HoleData moved = new HoleVariant(3, false, hole.TeeX, hole.TeeY, hole.CupX - 1.2, hole.CupY, hole.Par).Apply(hole);
            HoleData mirrored = new HoleVariant(3, true, hole.TeeX, hole.TeeY, hole.CupX, hole.CupY, hole.Par).Apply(hole);

            Assert.Greater(search.Replay(answer), 0.5);
            Assert.Less(Search(moved).Replay(answer), 0.2);
            Assert.Greater(Search(mirrored).Replay(answer.Mirrored), 0.5);
        }

        [Test]
        public void SightBot_WithPounce_DoesBetter()
        {
            Field field = GolfBed.Hole(Corner);
            var map = new WalkMap(field);

            double without = new SightBot(field, map, BotNoise.Novice, false).Play(40).AverageStrokes;
            double with = new SightBot(field, map, BotNoise.Novice, true).Play(40).AverageStrokes;

            Assert.Less(with, without);
        }

        [Test]
        public void PlannerBot_ChoosingWhenAndWhere_BeatsReckless()
        {
            Field field = GolfBed.Hole(Corner);
            var map = new WalkMap(field);

            Assert.Less(Play(field, map, PlanPolicy.Full), Play(field, map, PlanPolicy.NoPounce));
            Assert.Less(Play(field, map, PlanPolicy.Full), Play(field, map, PlanPolicy.RecklessBat));
        }

        // 배에 붙어 선 공은 옆 칸의 값을 빌리면 한도까지 제자리 톡만 되풀이했다
        [Test]
        public void PlannerBot_BesideMochisBelly_FindsItsWayOut()
        {
            Field field = GolfBed.Hole("size 9 12 / par 2 / tee -1.8 1.5 / cup 2.9 9.1 / wall high -3.8 0.4 3.8 0.4 3.8 10.1 2 10.1 2 2.7 -3.8 2.7 close / mochi 3.1 1.1 0.75");
            var bot = new PlannerBot(field, new WalkMap(field), PlanPolicy.NoPounce, BotNoise.Human);
            bot.Learn(3);

            PlanResult result = bot.Play(60);

            Assert.AreEqual(0, result.Unfinished);
            Assert.Less(result.AverageStrokes, 3);
        }

        // 표의 값만 믿고 덮치면 물 쪽으로 쳐서, 덮칠 줄 아는 봇이 모르는 봇보다 한 타 가까이 나빴다
        [Test]
        public void PlannerBot_BeforeWater_PounceDoesNotMakeItWorse()
        {
            Field field = GolfBed.Hole("size 9 14 / par 3 / tee 1.6 1.4 / cup -2.6 10.2 / wall high -3.8 0.4 3.8 0.4 3.8 12.2 -3.8 12.2 close / sand rect -3.8 5.8 3.8 7.0 / water rect -3.8 7.9 1.8 8.6");
            var map = new WalkMap(field);

            Assert.Less(Play(field, map, PlanPolicy.Full, 3), Play(field, map, PlanPolicy.NoPounce, 3));
        }

        private static AceSearch Search(string text, bool usesPounce)
        {
            Field field = GolfBed.Hole(text);
            var map = new WalkMap(field);
            return new AceSearch(field, map, BotNoise.Expert, usesPounce ? new DropTable(field, map) : null);
        }

        // 표가 없어도 외운 답은 칠 수 있다
        private static AceSearch Search(HoleData hole)
        {
            var field = new Field(hole, GolfBed.Tuning());
            return new AceSearch(field, new WalkMap(field), BotNoise.Expert, null);
        }

        private static double Play(Field field, WalkMap map, PlanPolicy policy, int passes = 1)
        {
            var bot = new PlannerBot(field, map, policy, BotNoise.Human);
            bot.Learn(passes);
            return bot.Play(60).AverageStrokes;
        }
    }
}
