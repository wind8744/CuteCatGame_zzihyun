using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동작 버튼의 대상 고르기 (M10d S2). 후보 칸마다 주인들에게 물은 답(ActionCell)만 보고 할 일 하나(ActionOffer)를 정한다.
    /// 순서: 낚시 중이면 당기기 → 앞 칸 (그 일이 가구거나 없으면 먼저 바라보는 쪽 대각선의, 대각선에서만 닿는 대상) → 앞의 앞(낚싯대를 드리울 물만) → 발밑 → 이웃 일곱(가까운 순, 같으면 종류 우선순위, 그다음 바라보는 쪽) → 오늘 할 일이 남지 않은 대상(앞 칸, 발밑, 이웃) → 요리를 들었으면 먹기 → 곁(가로·세로 이웃)의 넣을 칸이 있는 공방 설비로 돌아서기 (S18) → 앞 칸·발밑의 갈린 빈 흙에 심을 씨앗 고르기 (M10f S1) → 앞 칸·앞의 앞의 물에 드리울 낚싯대 들기 (M10f) → 멈춰 서 있었으면 이웃의 함께 다니는 애완동물 (맨 마지막, M11b S15).
    /// 칸 안의 우선순위: 대상(주민·시설) > 애완동물 > 채집물 > 밭일 > 드리우기 > 가구(놓기·거두기). 다만 앞 칸의 애완동물보다 고른 가구 놓기가 먼저다. 밭일은 앞 칸과 발밑만, 가구와 드리우기는 앞 칸만이다.
    /// 출하 상자와 함께 다니는 애완동물은 이웃 물러서기로 고르지 않는다 (출하는 앞 칸만, 동반은 앞 칸·발밑만. M10d R1). 먹기는 부르는 쪽이 걷는 동안 holdsDish 를 끈다.
    /// 공방의 설비는 꺼내기만 곁에서도 고른다. 넣기와 들여다보기 (칸이 전부 익는 중인 설비의 Open) 는 앞 칸에서만이다: 이웃에서 꺼내기와 같은 순위로 비겨 옆 설비의 꺼내기를 가리지 않는다.
    /// 돌아서기 (Turn) 는 넣기가 앞 칸에서만 되기 때문에 있다: 설비를 등지거나 옆에 두고 선 손에게 "돌아서면 넣는다"를 옅게 보이고, 그 누름은 아무것도 쓰지 않는다.
    /// 먹기처럼 멈춰 선 자리의 일이라, 부르는 쪽이 걷는 동안 isStanding 을 끈다 (설비 곁을 지나가며 누른 버튼이 몸을 돌려세우지 않는다).
    /// 씨앗 고르기 (PickSeed) 도 멈춰 선 자리의 일이다: 걷는 동안에는 먹기가 빠져 있어, 그때 씨앗을 보이면 멈추는 순간 먹기로 바뀐다. 아무것도 쓰지 않고, 눌러도 심지 않는다.
    /// 낚싯대 들기 (HoldRod) 도 같다. 물가를 걸어 지나가는 동안에는 뜨지 않는다. 동반과 함께면 부르는 쪽이 묻지 않는다 (물가에서 동반을 쓰다듬는 자리를 빼앗지 않는다).
    /// 설비가 곁에 있는 동안에는 동반을 올리지 않는다 (설비 곁에서 멈춘 손이 든 수확물을 동반에게 먹이지 않게).
    /// 오늘 할 일이 남지 않은 대상 (Settled: 오늘 손길을 받은 목장 동물) 은 옅게, 할 일이 있는 모든 칸의 뒤에 고른다: 안 돌본 이웃과 산출물이 먼저 잡힌다 (M11c S22).
    /// 먹기보다는 먼저다: 동물을 쓰다듬은 손이 한 번 더 누른 것이 든 요리를 먹지 않게.
    /// 맨 마지막의 동반은 부르는 쪽이 offersCompanion 을 켰을 때만이다 (멈춰 서서 다른 제안 없이 기다린 뒤, CompanionWait). 자리는 Companion 이라 누른 프레임의 다시 묻기도 같은 규칙으로 본다.
    /// 고정: 지난번에 고른 칸이 이웃으로 아직 그대로 할 수 있고 가장 가까운 이웃보다 stickCells 넘게 멀어지지 않은 동안 바꾸지 않는다 (같은 거리의 둘 사이에서 걷는 동안 깜빡이지 않는다).
    /// 앞 칸·발밑이 생기면 그쪽이 이긴다.
    /// 대각선에서만 닿는 대상(가로·세로 옆이 모두 막힌 시설, 예: 앞 칸에 가구를 놓은 책장)이 바라보는 쪽 대각선에 있으면 앞 칸처럼 친다:
    /// 앞 칸의 일이 가구(놓기·거두기)거나 없으면 그것이 이긴다 (M10d S4b G5). 앞 칸에 가구 아닌 일이 있으면 앞 칸이다.
    /// 상태가 없는 순수 로직이라 할당이 없다.
    /// </summary>
    public static class ActionPicker
    {
        // 이웃 칸의 거리가 이만큼(칸의 제곱) 안으로 같으면 같은 거리로 본다 (칸 가운데에 선 몸의 부동소수 오차).
        private const float SameDistanceSqr = 0.0001f;

        // 이웃에서 고를 때의 종류 우선순위. 작을수록 먼저다.
        private const int TalkRank = 0;
        private const int FacilityRank = 1;
        private const int PetRank = 2;
        private const int ForageRank = 3;
        private const int NoRank = int.MaxValue;

        /// <summary>
        /// 후보 칸들에서 할 일 하나를 고른다. cells 의 앞 count 개만 본다. previous 는 지난 프레임에 보인 제안이고 stickCells 는 그것을 붙드는 거리 여유(칸)다 (이웃의 고정).
        /// offersCompanion 이면 다른 할 일이 하나도 없을 때 이웃에 선 함께 다니는 애완동물을 고른다.
        /// isStanding 이 꺼져 있으면 (걷는 동안) 곁의 설비로 돌아서기와 씨앗 고르기와 낚싯대 들기를 고르지 않는다.
        /// 아무 할 일이 없으면 ActionOffer.None.
        /// </summary>
        public static ActionOffer Pick(
            ActionCell[] cells, int count, bool isFishing, bool isBiting, bool holdsDish, in ActionOffer previous, float stickCells,
            bool offersCompanion = false, bool isStanding = true)
        {
            if (isFishing)
            {
                return new ActionOffer(isBiting ? ActionKind.ReelBite : ActionKind.Reel, default, ActionSlot.Self, null);
            }

            // 앞 칸의 일이 가구(놓기·거두기)가 아니면 그것이다.
            bool hasFront = TryPickSlot(cells, count, ActionSlot.Front, out ActionOffer front);
            if (hasFront && !IsDecor(front.Kind))
            {
                return front;
            }

            // 바라보는 쪽 대각선에 대각선에서만 닿는 대상(앞 칸이 막힌 시설)이 있으면 앞 칸처럼 친다. 앞 칸의 가구 일보다 먼저다
            // (가구는 그 앞의 다른 옆 칸에서 거둘 수 있지만 그 대상은 대각선 말고 닿는 자리가 없다).
            if (TryPickCornered(cells, count, out ActionOffer offer))
            {
                return offer;
            }

            if (hasFront)
            {
                return front;
            }

            // 앞의 앞, 발밑은 칸이 하나씩이다. 이 순서로 먼저 할 일이 있는 칸이 이긴다.
            if (TryPickSlot(cells, count, ActionSlot.Ahead, out offer)
                || TryPickSlot(cells, count, ActionSlot.Own, out offer))
            {
                return offer;
            }

            if (TryPickNeighbor(cells, count, previous, stickCells, false, out offer)
                || TryPickSlot(cells, count, ActionSlot.Front, out offer, true)
                || TryPickSlot(cells, count, ActionSlot.Own, out offer, true)
                || TryPickNeighbor(cells, count, previous, stickCells, true, out offer))
            {
                return offer;
            }

            if (holdsDish)
            {
                return new ActionOffer(ActionKind.Eat, default, ActionSlot.Self, null);
            }

            if (isStanding
                && (TryPickTurn(cells, count, out offer)
                    || TryPickHold(cells, count, ActionKind.PickSeed, ActionSlot.Front, out offer)
                    || TryPickHold(cells, count, ActionKind.PickSeed, ActionSlot.Own, out offer)
                    || TryPickHold(cells, count, ActionKind.HoldRod, ActionSlot.Front, out offer)
                    || TryPickHold(cells, count, ActionKind.HoldRod, ActionSlot.Ahead, out offer)))
            {
                return offer;
            }

            return offersCompanion && !HasStationBeside(cells, count) ? PickCompanion(cells, count) : ActionOffer.None;
        }

        /// <summary>
        /// 그 후보 칸에서 할 일의 종류. 칸의 자리(Slot)마다 고를 수 있는 일이 다르다 (밭일은 앞 칸·발밑, 가구·드리우기는 앞 칸, 드리우기는 앞의 앞도).
        /// 할 일이 없으면 None.
        /// </summary>
        public static ActionKind KindOf(in ActionCell cell)
        {
            ActionFacts facts = cell.Facts;
            ActionSlot slot = cell.Slot;
            if (slot == ActionSlot.Self)
            {
                return ActionKind.None;
            }

            if (slot == ActionSlot.Companion)
            {
                return IsCompanion(facts) ? ActionKind.Pet : ActionKind.None;
            }

            if (slot == ActionSlot.Ahead)
            {
                return Has(facts, ActionFacts.Cast) ? ActionKind.Cast : Has(facts, ActionFacts.RodSpot) ? ActionKind.HoldRod : ActionKind.None;
            }

            if (Has(facts, ActionFacts.Interactable) && cell.TargetKind != ActionKind.None)
            {
                // 출하는 가방의 수확물을 확인 없이 전부 내보낸다. 상자를 마주 볼 때(앞 칸)만이다 (등지거나 대각선으로 스쳐 지나며 누르지 않게, M10d R1).
                if (cell.TargetKind == ActionKind.Ship && slot != ActionSlot.Front)
                {
                    return ActionKind.None;
                }

                // 설비에 넣기도 가방의 재료를 확인 없이 쓴다. 설비를 마주 볼 때(앞 칸)만이다 (꺼내기는 산출물 줍기처럼 곁에서도 된다. M11b).
                // 가로·세로로 맞닿은 이웃이면 돌아서기다: 아무것도 쓰지 않고 그 설비를 앞 칸으로 만든다 (S18).
                if (cell.TargetKind == ActionKind.Load && slot != ActionSlot.Front)
                {
                    return slot == ActionSlot.Neighbor && cell.IsBeside ? ActionKind.Turn : ActionKind.None;
                }

                // 칸이 전부 익는 중인 설비를 들여다보기도 마주 볼 때(앞 칸)만이다. 이웃에서 고르면 꺼내기와 같은 순위 (시설) 로 비겨,
                // 두 설비 사이에 선 손에게 옆 설비의 꺼내기 대신 돋보기가 뜬다. 설비가 아닌 대상의 열기 (게시판, 책장, 가게) 는 그대로 곁에서도 고른다.
                if (cell.TargetKind == ActionKind.Open && Has(facts, ActionFacts.Station) && slot != ActionSlot.Front)
                {
                    return ActionKind.None;
                }

                return cell.TargetKind;
            }

            // 가구를 든 채 애완동물이 선 앞 칸을 보면 놓기다 (묻는 순서의 꾸미기 > 애완동물 그대로, 놓으면 애완동물이 비킨다. M10d S4b G3).
            // 집의 친구는 자리에 앉아 비키지 않으므로 애완동물이 먼저면 그 칸에 가구를 놓을 길이 없다. 애완동물의 일은 가구를 내려놓고 한다.
            if (slot == ActionSlot.Front && Has(facts, ActionFacts.Pet) && Has(facts, ActionFacts.Decor) && !cell.DecorTakes)
            {
                return ActionKind.Place;
            }

            // 함께 다니는 것은 늘 곁(이웃)에 있다. 이웃 물러서기에 넣으면 이웃 칸을 독차지해 먹기·다른 대상이 가려지고 든 수확물이 먹이로 나간다 (M10d R1).
            // 그래서 마주 보거나(앞 칸) 발밑일 때만 고른다. 야생·집의 친구는 제자리에 있어 그대로 이웃에서도 고른다.
            if (Has(facts, ActionFacts.Pet) && !(slot == ActionSlot.Neighbor && Has(facts, ActionFacts.Companion)))
            {
                return ActionKind.Pet;
            }

            if (Has(facts, ActionFacts.Forage))
            {
                return ActionKind.Forage;
            }

            if (slot == ActionSlot.Neighbor)
            {
                return ActionKind.None;
            }

            if (Has(facts, ActionFacts.Farm))
            {
                ActionKind farm = FromFarm(cell.Farm);
                if (farm != ActionKind.None)
                {
                    return farm;
                }
            }

            if (slot == ActionSlot.Front)
            {
                if (Has(facts, ActionFacts.Cast))
                {
                    return ActionKind.Cast;
                }

                if (Has(facts, ActionFacts.Decor))
                {
                    return cell.DecorTakes ? ActionKind.Take : ActionKind.Place;
                }
            }

            if (Has(facts, ActionFacts.SeedSpot))
            {
                return ActionKind.PickSeed;
            }

            return slot == ActionSlot.Front && Has(facts, ActionFacts.RodSpot) ? ActionKind.HoldRod : ActionKind.None;
        }

        /// <summary>
        /// 보인 제안이 지금 그 칸의 새 답으로도 같은 일이면 true (누른 프레임에 다시 확인한다: 보인 것과 다른 일은 하지 않는다).
        /// 고양이 자신의 일(당기기, 먹기)은 쓰지 않는다. 그쪽은 IsStillSelf 로 본다.
        /// </summary>
        public static bool IsStillOffered(in ActionOffer offer, in ActionCell fresh)
        {
            return offer.HasAction && offer.Slot != ActionSlot.Self && IsSame(offer, fresh, KindOf(fresh));
        }

        /// <summary>고양이 자신의 일(당기기, 먹기)이 지금도 그대로 할 수 있으면 true. 당기기는 입질이 막 시작됐어도 당기기다.</summary>
        public static bool IsStillSelf(in ActionOffer offer, bool isFishing, bool holdsDish)
        {
            switch (offer.Kind)
            {
                case ActionKind.Reel:
                case ActionKind.ReelBite:
                    return isFishing;
                case ActionKind.Eat:
                    return !isFishing && holdsDish;
                default:
                    return false;
            }
        }

        /// <summary>밭일의 종류.</summary>
        public static ActionKind FromFarm(FarmAction action)
        {
            switch (action)
            {
                case FarmAction.Till:
                    return ActionKind.Till;
                case FarmAction.Plant:
                    return ActionKind.Plant;
                case FarmAction.Water:
                    return ActionKind.Water;
                case FarmAction.Harvest:
                    return ActionKind.Harvest;
                default:
                    return ActionKind.None;
            }
        }

        // 그 자리의 첫 할 일. isSettled 면 오늘 할 일이 남지 않은 대상만, 아니면 그런 대상을 뺀 것만 본다.
        private static bool TryPickSlot(ActionCell[] cells, int count, ActionSlot slot, out ActionOffer offer, bool isSettled = false)
        {
            for (int i = 0; i < count; i++)
            {
                if (cells[i].Slot != slot || IsSettled(cells[i]) != isSettled)
                {
                    continue;
                }

                // 씨앗 고르기와 낚싯대 들기는 여기서 고르지 않는다 (다른 할 일이 하나도 없을 때만, 아래에서).
                ActionKind kind = KindOf(cells[i]);
                if (kind != ActionKind.None && kind != ActionKind.PickSeed && kind != ActionKind.HoldRod)
                {
                    offer = new ActionOffer(kind, cells[i].Cell, slot, cells[i].Target, isSettled);
                    return true;
                }
            }

            offer = ActionOffer.None;
            return false;
        }

        // 이웃 일곱에서 하나: 가까운 순 → 종류 → 바라보는 쪽, 그리고 지난번에 고른 칸의 고정. isSettled 는 TryPickSlot 과 같다.
        private static bool TryPickNeighbor(
            ActionCell[] cells, int count, in ActionOffer previous, float stickCells, bool isSettled, out ActionOffer offer)
        {
            int best = -1;
            int kept = -1;
            ActionKind bestKind = ActionKind.None;
            for (int i = 0; i < count; i++)
            {
                if (cells[i].Slot != ActionSlot.Neighbor || IsSettled(cells[i]) != isSettled)
                {
                    continue;
                }

                // 돌아서기는 이웃 물러서기로 고르지 않는다 (다른 할 일이 하나도 없을 때만, 아래에서).
                ActionKind kind = KindOf(cells[i]);
                if (kind == ActionKind.None || kind == ActionKind.Turn)
                {
                    continue;
                }

                // 고정의 후보: 지난번에 고른 칸(앞 칸이었어도)이 이웃이 되었고 아직 같은 일이다.
                if (previous.Slot != ActionSlot.Self && IsSame(previous, cells[i], kind))
                {
                    kept = i;
                }

                if (best < 0 || IsBetterNeighbor(cells[i], kind, cells[best], bestKind))
                {
                    best = i;
                    bestKind = kind;
                }
            }

            if (kept >= 0
                && Mathf.Sqrt(cells[kept].DistanceSqr) <= Mathf.Sqrt(cells[best].DistanceSqr) + stickCells)
            {
                offer = new ActionOffer(previous.Kind, cells[kept].Cell, ActionSlot.Neighbor, cells[kept].Target, isSettled);
                return true;
            }

            offer = best >= 0
                ? new ActionOffer(bestKind, cells[best].Cell, ActionSlot.Neighbor, cells[best].Target, isSettled)
                : ActionOffer.None;
            return best >= 0;
        }

        // 바라보는 쪽(내적 > 0)의 이웃 가운데 대각선에서만 닿는 대상. 둘이면 이웃의 순서(가까운 순 → 종류 → 바라보는 쪽)로.
        private static bool TryPickCornered(ActionCell[] cells, int count, out ActionOffer offer)
        {
            int best = -1;
            ActionKind bestKind = ActionKind.None;
            for (int i = 0; i < count; i++)
            {
                if (cells[i].Slot != ActionSlot.Neighbor || !cells[i].ReachedOnlyDiagonally || cells[i].FacingDot <= 0
                    || IsSettled(cells[i]))
                {
                    continue;
                }

                ActionKind kind = KindOf(cells[i]);
                if (kind != ActionKind.None && (best < 0 || IsBetterNeighbor(cells[i], kind, cells[best], bestKind)))
                {
                    best = i;
                    bestKind = kind;
                }
            }

            offer = best >= 0 ? new ActionOffer(bestKind, cells[best].Cell, ActionSlot.Neighbor, cells[best].Target) : ActionOffer.None;
            return best >= 0;
        }

        // 곁의 설비로 돌아서기. 둘이면 이웃의 순서 (가까운 순, 그다음 바라보는 쪽) 로.
        private static bool TryPickTurn(ActionCell[] cells, int count, out ActionOffer offer)
        {
            int best = -1;
            for (int i = 0; i < count; i++)
            {
                if (cells[i].Slot == ActionSlot.Neighbor && KindOf(cells[i]) == ActionKind.Turn
                    && (best < 0 || IsBetterNeighbor(cells[i], ActionKind.Turn, cells[best], ActionKind.Turn)))
                {
                    best = i;
                }
            }

            offer = best >= 0 ? new ActionOffer(ActionKind.Turn, cells[best].Cell, ActionSlot.Neighbor, cells[best].Target) : ActionOffer.None;
            return best >= 0;
        }

        // 그 자리에서 다음 일에 쓸 것을 드는 일 (씨앗 고르기, 낚싯대 들기).
        private static bool TryPickHold(ActionCell[] cells, int count, ActionKind kind, ActionSlot slot, out ActionOffer offer)
        {
            for (int i = 0; i < count; i++)
            {
                if (cells[i].Slot == slot && KindOf(cells[i]) == kind)
                {
                    offer = new ActionOffer(kind, cells[i].Cell, slot, cells[i].Target);
                    return true;
                }
            }

            offer = ActionOffer.None;
            return false;
        }

        // 공방의 설비가 앞 칸이나 가로·세로 이웃에 있는가 (그 설비에 지금 할 일이 있든 없든).
        private static bool HasStationBeside(ActionCell[] cells, int count)
        {
            for (int i = 0; i < count; i++)
            {
                bool isBeside = cells[i].Slot == ActionSlot.Front || (cells[i].Slot == ActionSlot.Neighbor && cells[i].IsBeside);
                if (isBeside && Has(cells[i].Facts, ActionFacts.Station))
                {
                    return true;
                }
            }

            return false;
        }

        // 이웃에 선 함께 다니는 애완동물. 많아야 하나다. 자리를 Companion 으로 적어, 이웃에서는 고르지 않는 규칙(KindOf)과 섞이지 않게 한다.
        private static ActionOffer PickCompanion(ActionCell[] cells, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (cells[i].Slot == ActionSlot.Neighbor && IsCompanion(cells[i].Facts))
                {
                    return new ActionOffer(ActionKind.Pet, cells[i].Cell, ActionSlot.Companion, null);
                }
            }

            return ActionOffer.None;
        }

        private static bool IsSettled(in ActionCell cell)
        {
            return Has(cell.Facts, ActionFacts.Settled);
        }

        private static bool IsCompanion(ActionFacts facts)
        {
            return Has(facts, ActionFacts.Pet) && Has(facts, ActionFacts.Companion);
        }

        private static bool IsDecor(ActionKind kind)
        {
            return kind == ActionKind.Place || kind == ActionKind.Take;
        }

        private static bool IsSame(in ActionOffer offer, in ActionCell cell, ActionKind kind)
        {
            return offer.Kind == kind && offer.Cell == cell.Cell && ReferenceEquals(offer.Target, cell.Target);
        }

        // 이웃 a 가 지금까지 고른 b 보다 먼저인가: 가까운 순, 같으면 종류 우선순위, 같으면 바라보는 쪽. 그래도 같으면 먼저 본 칸(b)이다.
        private static bool IsBetterNeighbor(in ActionCell a, ActionKind aKind, in ActionCell b, ActionKind bKind)
        {
            float difference = a.DistanceSqr - b.DistanceSqr;
            if (difference < -SameDistanceSqr)
            {
                return true;
            }

            if (difference > SameDistanceSqr)
            {
                return false;
            }

            int aRank = RankOf(aKind);
            int bRank = RankOf(bKind);
            if (aRank != bRank)
            {
                return aRank < bRank;
            }

            return a.FacingDot > b.FacingDot;
        }

        private static int RankOf(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.Talk:
                    return TalkRank;
                case ActionKind.Pet:
                    return PetRank;
                case ActionKind.Forage:
                    return ForageRank;
                case ActionKind.Open:
                case ActionKind.Sleep:
                case ActionKind.Ship:
                case ActionKind.Animal:
                case ActionKind.Collect:
                    return FacilityRank;
                default:
                    return NoRank;
            }
        }

        // Enum.HasFlag 는 박싱이 있을 수 있어 비트로 본다.
        private static bool Has(ActionFacts facts, ActionFacts flag)
        {
            return (facts & flag) != 0;
        }
    }
}
