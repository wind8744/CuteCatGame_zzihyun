using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>가리킬 곳에서 나오는 두 가지 (M10f S4): 버튼이 이미 그 일을 하겠다고 하는가, 막혔을 때 할 말.</summary>
    public sealed class GuideCuesTests
    {
        [TestCase(GuideTarget.LeftoverCrop, ActionKind.Harvest)]
        [TestCase(GuideTarget.RipeCrop, ActionKind.Harvest)]
        [TestCase(GuideTarget.FreeSoil, ActionKind.Plant)]
        [TestCase(GuideTarget.FreeSoil, ActionKind.PickSeed)]
        [TestCase(GuideTarget.FreeSoil, ActionKind.Till)]
        [TestCase(GuideTarget.DryCrop, ActionKind.Water)]
        [TestCase(GuideTarget.ShippingBox, ActionKind.Ship)]
        [TestCase(GuideTarget.Bed, ActionKind.Sleep)]
        [TestCase(GuideTarget.Neighbor, ActionKind.Talk)]
        [TestCase(GuideTarget.FishingWater, ActionKind.Cast)]
        [TestCase(GuideTarget.FishingWater, ActionKind.HoldRod)]
        [TestCase(GuideTarget.Goods, ActionKind.Forage)]
        [TestCase(GuideTarget.Goods, ActionKind.Cast)]
        [TestCase(GuideTarget.Animal, ActionKind.Animal)]
        public void IsOffered_SameWork_AnyCell(GuideTarget target, ActionKind offer)
        {
            Assert.IsTrue(GuideCues.IsOffered(target, offer, false));
            Assert.IsTrue(GuideCues.IsOffered(target, offer, true));
        }

        [TestCase(GuideTarget.SeedShop, ActionKind.Open)]
        [TestCase(GuideTarget.Board, ActionKind.Open)]
        [TestCase(GuideTarget.ForageSpot, ActionKind.Forage)]
        [TestCase(GuideTarget.Goods, ActionKind.HoldRod)]
        public void IsOffered_SameKindOfThing_NeedsTheCell(GuideTarget target, ActionKind offer)
        {
            Assert.IsFalse(GuideCues.IsOffered(target, offer, false));
            Assert.IsTrue(GuideCues.IsOffered(target, offer, true));
        }

        [Test]
        public void IsOffered_NothingOnTheButton_IsNever()
        {
            foreach (GuideTarget target in Enum.GetValues(typeof(GuideTarget)))
            {
                Assert.IsFalse(GuideCues.IsOffered(target, ActionKind.None, true), target.ToString());
            }
        }

        [TestCase(GuideTarget.FreeSoil, ActionKind.Water, true)]
        [TestCase(GuideTarget.LeftoverCrop, ActionKind.Water, true)]
        [TestCase(GuideTarget.DryCrop, ActionKind.Harvest, true)]
        [TestCase(GuideTarget.FreeSoil, ActionKind.Talk, false)]
        [TestCase(GuideTarget.FreeSoil, ActionKind.None, false)]
        [TestCase(GuideTarget.Neighbor, ActionKind.Water, false)]
        [TestCase(GuideTarget.ShippingBox, ActionKind.Water, false)]
        public void IsFieldWorkFirst_OnlyFieldWorkOnFieldTargets(GuideTarget target, ActionKind offer, bool expected)
        {
            Assert.AreEqual(expected, GuideCues.IsFieldWorkFirst(target, offer));
        }

        [Test]
        public void IsFishing_OnlyWhileTheLineIsOut()
        {
            Assert.IsTrue(GuideCues.IsFishing(ActionKind.Reel));
            Assert.IsTrue(GuideCues.IsFishing(ActionKind.ReelBite));
            Assert.IsFalse(GuideCues.IsFishing(ActionKind.Cast));
        }

        [Test]
        public void HintKey_EveryTargetWithAPlace_HasWords()
        {
            foreach (GuideTarget target in Enum.GetValues(typeof(GuideTarget)))
            {
                string key = GuideCues.HintKey(Pick(GuideGoalKind.MakeRoom, target), false);
                bool isSilent = target == GuideTarget.None || target == GuideTarget.Goods || target == GuideTarget.Ranch || target == GuideTarget.Animal;
                Assert.AreEqual(isSilent, key == null, target.ToString());
            }
        }

        [Test]
        public void HintKey_FollowsThePlace_AndDailyWorkSaysEveryDay()
        {
            Assert.AreEqual(TextKeys.NoticeGuidePlant, GuideCues.HintKey(Pick(GuideGoalKind.Plant, GuideTarget.FreeSoil), false));
            Assert.AreEqual(TextKeys.NoticeGuideCrop, GuideCues.HintKey(Pick(GuideGoalKind.PlantSeeds, GuideTarget.FreeSoil), false));
            Assert.AreEqual(TextKeys.NoticeGuideCrop, GuideCues.HintKey(Pick(GuideGoalKind.WaterCrops, GuideTarget.DryCrop), false));
            Assert.AreEqual(TextKeys.NoticeGuideShop, GuideCues.HintKey(Pick(GuideGoalKind.BuyMore, GuideTarget.SeedShop), false));
            Assert.AreEqual(TextKeys.NoticeGuideNeighbor, GuideCues.HintKey(Pick(GuideGoalKind.Greet, GuideTarget.Neighbor), false));
            Assert.AreEqual(TextKeys.NoticeGuideGift, GuideCues.HintKey(Pick(GuideGoalKind.Gift, GuideTarget.Neighbor), false));
        }

        [Test]
        public void HintKey_Furnish_SaysTheNextStep()
        {
            // 가리킬 곳이 없는 목표다. 든 것에 따라 고르라고 하거나 놓으라고 한다.
            GuidePick furnish = Pick(GuideGoalKind.Furnish, GuideTarget.None);
            Assert.AreEqual(TextKeys.NoticeGuidePlace, GuideCues.HintKey(furnish, false, true));
            Assert.AreEqual(TextKeys.NoticeGuidePickFurniture, GuideCues.HintKey(furnish, false, false));

            // 다른 목표의 말은 가구를 들었는지에 바뀌지 않는다.
            Assert.AreEqual(TextKeys.NoticeGuidePlant, GuideCues.HintKey(Pick(GuideGoalKind.Plant, GuideTarget.FreeSoil), false, true));
        }

        [TestCase(GuideTarget.DryCrop, TextKeys.NoticeGuideAway)]
        [TestCase(GuideTarget.RipeCrop, TextKeys.NoticeGuideAway)]
        [TestCase(GuideTarget.Goods, TextKeys.NoticeGuideAway)]
        [TestCase(GuideTarget.ShippingBox, TextKeys.NoticeGuideBox)]
        [TestCase(GuideTarget.SeedShop, TextKeys.NoticeGuideShop)]
        [TestCase(GuideTarget.Neighbor, TextKeys.NoticeGuideNeighbor)]
        [TestCase(GuideTarget.Bed, TextKeys.NoticeGuideSleep)]
        public void HintKey_Elsewhere_SaysWhereInsteadOfHow(GuideTarget target, string expected)
        {
            Assert.AreEqual(expected, GuideCues.HintKey(Pick(GuideGoalKind.BuyMore, target), true));
        }

        private static GuidePick Pick(GuideGoalKind goal, GuideTarget target)
        {
            return new GuidePick(goal, GuidePick.NoIndex, GuidePick.NoIndex, 0, 0, target);
        }
    }
}
