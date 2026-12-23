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

        private static AceSearch Search(string text, bool usesPounce)
        {
            Field field = GolfBed.Hole(text);
            return new AceSearch(field, new WalkMap(field), BotNoise.Expert, usesPounce);
        }

        private static double Play(Field field, WalkMap map, PlanPolicy policy)
        {
            var bot = new PlannerBot(field, map, policy, BotNoise.Human);
            bot.Learn(1);
            return bot.Play(60).AverageStrokes;
        }
    }
}
