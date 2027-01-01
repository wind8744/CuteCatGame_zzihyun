using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 안내의 가리킬 곳에서 나오는 두 가지 (M10f S4): 동작 버튼의 제안이 이미 그 일인가, 막혔을 때 할 말은 무엇인가. 순수 함수이고 할당이 없다.
    /// 목표가 아니라 가리킬 곳으로 고른다. 가방 비우기처럼 표의 줄이 아닌 목표도 저절로 든다.
    /// </summary>
    public static class GuideCues
    {
        /// <summary>
        /// 지금 누르면 하는 일 (offer) 이 가리킬 일이면 true. isAtTarget: 제안의 칸이 가리키는 칸이다.
        /// 밭일은 칸을 가리지 않는다 (옆 칸에 심어도 심은 것이다). 가게와 게시판, 클로버와 다른 꽃은 같은 종류라 칸까지 맞아야 한다.
        /// </summary>
        public static bool IsOffered(GuideTarget target, ActionKind offer, bool isAtTarget)
        {
            switch (target)
            {
                case GuideTarget.LeftoverCrop:
                case GuideTarget.RipeCrop:
                    return offer == ActionKind.Harvest;
                case GuideTarget.FreeSoil:
                    return offer == ActionKind.Plant || offer == ActionKind.PickSeed || offer == ActionKind.Till;
                case GuideTarget.DryCrop:
                    return offer == ActionKind.Water;
                case GuideTarget.ShippingBox:
                    return offer == ActionKind.Ship;
                case GuideTarget.Bed:
                    return offer == ActionKind.Sleep;
                case GuideTarget.SeedShop:
                case GuideTarget.Board:
                    return offer == ActionKind.Open && isAtTarget;
                case GuideTarget.Neighbor:
                    return offer == ActionKind.Talk;
                case GuideTarget.ForageSpot:
                    return offer == ActionKind.Forage && isAtTarget;
                case GuideTarget.FishingWater:
                    return offer == ActionKind.Cast || offer == ActionKind.HoldRod;
                case GuideTarget.Goods:
                    // 낚싯대 들기는 물가에 서기만 해도 뜬다. 꽃을 가리키는 중이면 그것 때문에 가리킴을 거두지 않는다.
                    return offer == ActionKind.Forage || offer == ActionKind.Cast || (offer == ActionKind.HoldRod && isAtTarget);
                case GuideTarget.Animal:
                    return offer == ActionKind.Animal;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 밭의 칸을 가리키는데 버튼에도 밭일이 떠 있으면 true. 가리키는 칸이 고양이의 발밑인데 버튼이 앞 칸의 밭일을 하겠다고 하면, 그것을 해야 발밑의 차례가 온다.
        /// 그때 발밑을 가리키면 더 갈 곳이 없는데 버튼은 다른 일을 보인다 (S5: 심고 돌아선 앞 칸의 물 주기가 발밑의 심기를 가렸다).
        /// </summary>
        public static bool IsFieldWorkFirst(GuideTarget target, ActionKind offer)
        {
            bool isField = target == GuideTarget.LeftoverCrop || target == GuideTarget.RipeCrop || target == GuideTarget.FreeSoil
                || target == GuideTarget.DryCrop;
            return isField && (offer == ActionKind.PickSeed || IsFieldWork(offer));
        }

        /// <summary>밭의 칸에 하는 일이면 true (갈기, 심기, 물 주기, 거두기).</summary>
        public static bool IsFieldWork(ActionKind offer)
        {
            return offer == ActionKind.Till || offer == ActionKind.Plant || offer == ActionKind.Water || offer == ActionKind.Harvest;
        }

        /// <summary>낚싯줄을 드리우고 있으면 true. 그동안은 가리키지도 재촉하지도 않는다.</summary>
        public static bool IsFishing(ActionKind offer)
        {
            return offer == ActionKind.Reel || offer == ActionKind.ReelBite;
        }

        /// <summary>
        /// 막힌 사람에게 할 한 줄의 글자 키. 할 말이 없으면 null (가리킴만 다시 보인다).
        /// isElsewhere: 할 일이 다른 지역에 있다. 그때 "심은 칸에서 눌러요" 는 눈앞에 없는 것을 말하므로 곳을 말한다. 이미 곳을 말하는 줄과, 어디서든 맞는 잠의 줄은 그대로다.
        /// holdsFurniture: 가구를 골라 들고 있다. 가구 놓기만 본다: 가리킬 곳이 없는 목표라 하는 법을 말한다.
        /// </summary>
        public static string HintKey(GuidePick pick, bool isElsewhere, bool holdsFurniture = false)
        {
            if (pick.Goal == GuideGoalKind.Furnish)
            {
                return holdsFurniture ? TextKeys.NoticeGuidePlace : TextKeys.NoticeGuidePickFurniture;
            }

            if (isElsewhere && !SaysWhere(pick.Target))
            {
                return TextKeys.NoticeGuideAway;
            }

            // 심는 법과 물 주는 법은 첫날에 해 봤다. 그 뒤로는 날마다 하는 일이라고 말한다.
            bool isDaily = pick.Goal == GuideGoalKind.PlantSeeds || pick.Goal == GuideGoalKind.WaterCrops;
            switch (pick.Target)
            {
                case GuideTarget.LeftoverCrop:
                case GuideTarget.RipeCrop:
                    return TextKeys.NoticeGuideHarvest;
                case GuideTarget.FreeSoil:
                    return isDaily ? TextKeys.NoticeGuideCrop : TextKeys.NoticeGuidePlant;
                case GuideTarget.DryCrop:
                    return isDaily ? TextKeys.NoticeGuideCrop : TextKeys.NoticeGuideWater;
                case GuideTarget.ShippingBox:
                    return TextKeys.NoticeGuideBox;
                case GuideTarget.Bed:
                    return TextKeys.NoticeGuideSleep;
                case GuideTarget.SeedShop:
                    return TextKeys.NoticeGuideShop;
                case GuideTarget.Neighbor:
                    // 선물은 이웃이 보이는 곳에서만 시킨다. 모르는 것은 어디가 아니라 어떻게다.
                    return pick.Goal == GuideGoalKind.Gift ? TextKeys.NoticeGuideGift : TextKeys.NoticeGuideNeighbor;
                case GuideTarget.Board:
                    return TextKeys.NoticeGuideBoard;
                case GuideTarget.ForageSpot:
                    return TextKeys.NoticeGuideForage;
                case GuideTarget.FishingWater:
                    return TextKeys.NoticeGuideFish;
                default:
                    return null;
            }
        }

        private static bool SaysWhere(GuideTarget target)
        {
            return target == GuideTarget.ShippingBox || target == GuideTarget.SeedShop || target == GuideTarget.Neighbor || target == GuideTarget.Bed;
        }
    }
}
