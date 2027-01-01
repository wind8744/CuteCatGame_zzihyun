using System;
using UnityEditor;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>SO_GuideSettings_Main 이 빌더의 표와 같고, 빌더가 틀린 표를 막고, 모든 목표에 글자 키가 있다 (M10f S3). 첫 만남의 한 줄의 표도 같다 (S6).</summary>
    public sealed class GuideAssetTests
    {
        [Test]
        public void Asset_MatchesBuilderTable()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GuideSettings>(PlaceholderGuide.SettingsAssetPath);
            Assert.IsNotNull(settings);
            GuideGoal[] goals = PlaceholderGuide.CreateGoals();
            Assert.AreEqual(goals.Length, settings.GoalCount);
            for (int i = 0; i < goals.Length; i++)
            {
                GuideGoal row = settings.GetGoal(i);
                Assert.AreEqual(goals[i].Id, row.Id);
                Assert.AreEqual(goals[i].Kind, row.Kind, row.Id);
                Assert.AreEqual(goals[i].Count, row.Count, row.Id);
                Assert.AreEqual(goals[i].IsOneTime, row.IsOneTime, row.Id);
                Assert.AreEqual(goals[i].IsOpening, row.IsOpening, row.Id);
                Assert.AreEqual(goals[i].Picture, row.Picture, row.Id);
                Assert.AreEqual(goals[i].FromDay, row.FromDay, row.Id);
                Assert.AreEqual(goals[i].ToDay, row.ToDay, row.Id);
            }

            Assert.AreNotEqual(ActionKind.None, settings.GetStatePicture(GuideGoalKind.MakeRoom));
            Assert.AreNotEqual(ActionKind.None, settings.GetStatePicture(GuideGoalKind.FindGoods));
            Assert.Greater(settings.PointerStep, 0f);
        }

        [Test]
        public void Asset_FirstDayAndStuckGoalsAreSteady_AndTimesAreUsable()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GuideSettings>(PlaceholderGuide.SettingsAssetPath);
            foreach (GuideGoalKind kind in Enum.GetValues(typeof(GuideGoalKind)))
            {
                bool isFirstDay = kind == GuideGoalKind.Harvest || kind == GuideGoalKind.Plant || kind == GuideGoalKind.Water
                    || kind == GuideGoalKind.Ship || kind == GuideGoalKind.Sleep;
                bool isStuck = kind == GuideGoalKind.MakeRoom || kind == GuideGoalKind.FindGoods;
                Assert.AreEqual(isFirstDay || isStuck, settings.IsSteady(kind), kind.ToString());
            }

            Assert.Less(settings.PopSeconds, settings.StampSeconds, "도장이 튀다 말고 바뀐다");
            Assert.LessOrEqual(settings.HopSeconds, settings.HopPeriod);
            Assert.Greater(settings.HintIdleSeconds, settings.PointerSeconds, "가리킴이 사라지기도 전에 힌트가 온다");
            Assert.Greater(settings.LongFrameSeconds, 0f);
        }

        [Test]
        public void GoalIds_AreFrozen()
        {
            // 저장에 남는 이름이다. 줄을 빼거나 더해도 되지만 남은 이름을 바꾸면 끝낸 목표가 다시 나온다.
            // 날마다의 일은 저장되지 않으므로 보지 않는다.
            string[] ids = Array.ConvertAll(Array.FindAll(PlaceholderGuide.CreateGoals(), goal => goal.IsOneTime), goal => goal.Id);
            CollectionAssert.IsSubsetOf(
                ids,
                new[]
                {
                    "harvest", "plant", "water", "ship", "sleep", "waterAgain", "buySeeds", "greet", "seeBoard", "visitRanch", "tendAnimal", "gift",
                    "furnish",
                });
            Assert.AreEqual("press", GuideGoal.PressedLineId);
            Assert.AreEqual("walk", GuideGoal.WalkedLineId);
            Assert.AreEqual("questKnown", GuideGoal.QuestKnownId);
        }

        [Test]
        public void EveryGoal_HasATextKey()
        {
            Assert.IsNull(TextKeys.GuideGoal(GuideGoalKind.None));
            foreach (GuideGoalKind kind in Enum.GetValues(typeof(GuideGoalKind)))
            {
                if (kind != GuideGoalKind.None)
                {
                    StringAssert.StartsWith("guide.goal.", TextKeys.GuideGoal(kind));
                }
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => TextKeys.GuideGoal((GuideGoalKind)999));
        }

        [Test]
        public void Validate_WrongTables_Throw()
        {
            AssertInvalid(new GuideGoal("", GuideGoalKind.Greet, 0, true, false, ActionKind.Talk));
            AssertInvalid(new GuideGoal(GuideGoal.FarewellId, GuideGoalKind.Greet, 0, true, false, ActionKind.Talk));
            AssertInvalid(new GuideGoal(GuideGoal.QuestKnownId, GuideGoalKind.Greet, 0, true, false, ActionKind.Talk));
            AssertInvalid(new GuideGoal(GuideGoal.BoardSeenId, GuideGoalKind.Greet, 0, true, false, ActionKind.Talk));
            AssertInvalid(new GuideGoal("board", GuideGoalKind.SeeBoard, 0, true, false, ActionKind.Open));
            AssertInvalid(new GuideGoal("gift", GuideGoalKind.Gift, 0, true, false, ActionKind.Talk, 4, 3));
            AssertInvalid(new GuideGoal("rest", GuideGoalKind.Rest, 0, false, false, ActionKind.Sleep, 0, 3));
            AssertInvalid(new GuideGoal("rest", GuideGoalKind.MakeRoom, 0, true, false, ActionKind.Ship));
            AssertInvalid(new GuideGoal("greet", GuideGoalKind.Greet, 0, false, false, ActionKind.Talk));
            AssertInvalid(new GuideGoal("deliver", GuideGoalKind.Deliver, 0, true, false, ActionKind.Open));
            AssertInvalid(new GuideGoal("plant", GuideGoalKind.Plant, 0, true, true, ActionKind.Plant));
            var greet = new GuideGoal("greet", GuideGoalKind.Greet, 0, true, false, ActionKind.Talk);
            AssertInvalid(greet, greet);
            Assert.DoesNotThrow(() => PlaceholderGuide.Validate(new[] { greet }));
        }

        [Test]
        public void Asset_MatchesBuilderLines_AndTheirNumbersAreUsable()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GuideSettings>(PlaceholderGuide.SettingsAssetPath);
            GuideLine[] lines = PlaceholderGuide.CreateLines();
            Assert.AreEqual(lines.Length, settings.LineCount);
            for (int i = 0; i < lines.Length; i++)
            {
                Assert.AreEqual(lines[i].Id, settings.GetGuideLine(i).Id);
                Assert.AreEqual(lines[i].Kind, settings.GetGuideLine(i).Kind, lines[i].Id);
            }

            Assert.AreEqual(20f, settings.LineGapSeconds);
            Assert.AreEqual(3, settings.RepeatPresses);
            Assert.AreEqual(2, settings.LineHoldDays);
            Assert.AreEqual(6, settings.SpareSeeds);
        }

        [Test]
        public void LineIds_AreFrozen()
        {
            // 저장에 남는 이름이다. 바꾸면 이미 읽은 줄이 다시 나온다.
            string[] ids = Array.ConvertAll(PlaceholderGuide.CreateLines(), line => line.Id);
            CollectionAssert.IsSubsetOf(
                ids,
                new[]
                {
                    "fishing", "seasonEnd", "pet", "map", "festival", "rain", "repeat", "offline", "neighbor", "gift", "board", "forage", "ranch",
                    "almanac", "kitchen", "furniture", "craft", "worker", "sleep", "rearrange",
                });
        }

        [Test]
        public void PetLine_SaysTheRealNumber()
        {
            // "하루 한 번, 세 번이면 친구예요". 이 수를 고치면 두 언어의 notice.line.pet 도 고친다.
            var pets = AssetDatabase.LoadAssetAtPath<PetSettings>(PlaceholderPets.SettingsAssetPath);
            Assert.AreEqual(3, pets.TameFeeds);
        }

        [Test]
        public void Validate_WrongLines_Throw()
        {
            var map = new GuideLine("map", GuideLineKind.Map);
            AssertInvalid(new GuideLine("", GuideLineKind.Map));
            AssertInvalid(new GuideLine(GuideGoal.PressedLineId, GuideLineKind.Map));
            AssertInvalid(new GuideLine(GuideGoal.WalkedLineId, GuideLineKind.Map));
            AssertInvalid(new GuideLine("map", GuideLineKind.None));
            AssertInvalid(new GuideLine("map", (GuideLineKind)999));
            AssertInvalid(map, new GuideLine("map", GuideLineKind.Gift));
            AssertInvalid(map, new GuideLine("gift", GuideLineKind.Map));
            Assert.DoesNotThrow(() => PlaceholderGuide.Validate(new[] { map }));
        }

        private static void AssertInvalid(params GuideLine[] lines)
        {
            Assert.Throws<InvalidOperationException>(() => PlaceholderGuide.Validate(lines));
        }

        private static void AssertInvalid(params GuideGoal[] goals)
        {
            Assert.Throws<InvalidOperationException>(() => PlaceholderGuide.Validate(goals));
        }
    }
}
