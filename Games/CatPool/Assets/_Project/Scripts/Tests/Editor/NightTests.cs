using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>데이터로 세운 열 판 (허브 §8.2). 승률의 표는 CATPOOL_NIGHT_MATCHES 에 판의 수를 주면 게임이 여는 그 에셋으로 다시 잰다.</summary>
    public sealed class NightTests
    {
        private const string MatchesVariable = "CATPOOL_NIGHT_MATCHES";

        // 내다보는 봇은 스무 배쯤 느리다. 도장과 같은 수로 잰다
        private const int MostPlannerMatches = 1500;

        // 허브 §8.2 의 목표: 초보, 보통, 전문이 이길 %
        private const double Allowance = 6.0;
        private static readonly string[] s_hands = { "Novice", "Normal", "Expert" };
        private static readonly int[][] s_goals =
        {
            new[] { 92, 96, 98 }, new[] { 71, 87, 96 }, new[] { 64, 82, 93 }, new[] { 58, 77, 88 }, new[] { 49, 70, 87 },
            new[] { 48, 68, 82 }, new[] { 47, 69, 84 }, new[] { 41, 63, 80 }, new[] { 44, 62, 76 }, new[] { 26, 55, 74 },
        };

        private readonly PoolData _data = new PoolData(PoolPaths.DataSources);
        private readonly NightAsset _night = AssetDatabase.LoadAssetAtPath<NightAsset>(PoolPaths.Night);

        [Test]
        public void Hours_GoFromNineThroughTwelveToSix()
        {
            CollectionAssert.AreEqual(new[] { 9, 10, 11, 12, 1, 2, 3, 4, 5, 6 }, Enumerable.Range(0, NightHours.Count).Select(NightHours.At));
            for (int i = 0; i < NightHours.Count; i++) Assert.AreEqual(i, NightHours.IndexOf(NightHours.At(i)));
            foreach (int hour in new[] { int.MinValue, -3, 0, 7, 8, 13, 21, int.MaxValue }) Assert.AreEqual(-1, NightHours.IndexOf(hour), hour.ToString());
        }

        [Test]
        public void Night_HasEveryHourInOrder_EachWithItsOwnLine()
        {
            CollectionAssert.AreEqual(Enumerable.Range(0, NightHours.Count).Select(NightHours.At), _night.Rivals.Select(rival => rival.Hour));
            CollectionAssert.AreEqual(_data.NamesOf(PoolDataKind.Rivals).Select(PoolPaths.RivalAsset), _night.Rivals.Select(AssetDatabase.GetAssetPath));
            CollectionAssert.AllItemsAreUnique(_night.Rivals.Select(rival => rival.LineKey));
            StringTableCollection strings = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            foreach (RivalAsset rival in _night.Rivals) Assert.IsTrue(strings.SharedData.Contains(rival.LineKey), rival.LineKey);
            Assert.IsFalse(_night.TryGet(7, out _));
            Assert.IsFalse(_night.TryGet(8, out _));
        }

        /// <summary>에셋이 연 판이 도장을 찍은 글의 판과 샷 하나하나까지 같다. 그래서 도장의 승률이 게임의 승률이다.</summary>
        [Test]
        public void Matches_FromTheAssets_AreTheMatchesOfTheStamp()
        {
            Hand hand = _data.Hand(PoolData.NormalHand);
            foreach (RivalAsset asset in _night.Rivals)
            {
                string name = asset.name.Substring("SO_Rival_".Length);
                Rival rival = asset.ToRival();
                Rival stamped = _data.Rival(name);
                for (int i = 0; i < 4; i++)
                {
                    Assert.AreEqual(Play(_data.Setup(stamped), stamped, hand, i), Play(asset.ToSetup(Tuning(), rival), rival, NormalHand(), i), name);
                }
            }
        }

        [Test]
        [Timeout(3600000)]
        public void WinRates_OfTheAssets_AreWithinSixOfTheGoals()
        {
            string wanted = Environment.GetEnvironmentVariable(MatchesVariable);
            if (string.IsNullOrEmpty(wanted)) Assert.Ignore(MatchesVariable + " 가 없다");
            int matches = int.Parse(wanted);
            var report = new StringBuilder("시각 초보/보통/전문 (목표)\n");
            var faults = new List<string>();
            Assert.AreEqual(s_goals.Length, _night.Rivals.Count);
            for (int i = 0; i < s_goals.Length; i++)
            {
                RivalAsset asset = _night.Rivals[i];
                Rival rival = asset.ToRival();
                MatchSetup setup = asset.ToSetup(Tuning(), rival);
                double[] rates = s_hands.Select(hand => MatchPlayer.Many(setup, BotStyle.Sight(), HandOf(hand), rival.Style, NormalHand().Times(rival.HandScale), rival.Style.IsPlanner ? Math.Min(matches, MostPlannerMatches) : matches).WinRate).ToArray();
                report.AppendLine($"{asset.Hour}시 {string.Join("/", rates.Select(rate => rate.ToString("F1")))} ({string.Join("/", s_goals[i])})");
                for (int k = 0; k < rates.Length; k++)
                {
                    if (Math.Abs(rates[k] - s_goals[i][k]) > Allowance) faults.Add($"{asset.Hour}시 {s_hands[k]}: {rates[k]:F1}, 목표 {s_goals[i][k]}");
                }
            }

            TestContext.WriteLine(report.ToString());
            CollectionAssert.IsEmpty(faults);
        }

        private static ulong Play(MatchSetup setup, Rival rival, Hand hand, int index)
        {
            var bots = new[] { new PoolBot(setup, BotStyle.Sight(), hand), new PoolBot(setup, rival.Style, hand.Times(rival.HandScale)) };
            var match = new PoolMatch(setup);
            match.Open((ulong)index, index % PoolMatch.Sides);
            while (match.Phase != MatchPhase.Over)
            {
                PoolBot bot = bots[match.Shooter];
                if (match.Phase == MatchPhase.Seat) match.Sit(bot.ChooseSeat(match));
                else match.Shoot(bot.Tremble(match, bot.ChooseShot(match)));
            }

            return match.Fingerprint();
        }

        private static PoolTuning Tuning() => AssetDatabase.LoadAssetAtPath<PoolTuningAsset>(PoolPaths.PoolTuning).ToTuning();

        private static Hand NormalHand() => HandOf(PoolData.NormalHand);

        private static Hand HandOf(string name) => AssetDatabase.LoadAssetAtPath<HandAsset>(PoolPaths.HandAsset(name)).ToHand();
    }
}
