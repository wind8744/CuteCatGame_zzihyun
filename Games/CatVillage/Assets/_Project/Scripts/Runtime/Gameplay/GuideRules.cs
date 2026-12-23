using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 안내의 판정 (M10f §3.3, §3.5). 목표 표와 사실의 묶음과 장부만 보고 지금 보일 목표 하나를 고른다. 상태가 없고 씬도 시간도 모른다.
    /// 지킬 것은 하나다: 지금 할 수 없는 일을 시키지 않는다. 그래서 줄마다 "이뤄졌다" 말고도 "지금은 할 수 없다" 가 있고, 그런 줄은 건너뛰되 끝난 것으로 적지 않는다.
    /// 고양이가 어느 지역에 있는지는 판정에 넣지 않는다. 넣으면 문을 드나들 때마다 목표가 오간다 (지역은 가리킬 곳만 바꾼다).
    /// </summary>
    public sealed class GuideRules
    {
        private const int FirstDay = GameClock.FirstDay;

        private readonly GuideGoal[] _goals;
        private readonly int _savingDays;

        /// <summary>
        /// goals: 보일 차례대로의 목표 표. 배열을 그대로 쥔다. null 이면 ArgumentNullException.
        /// savingDays: 의뢰의 작물을 심을 수 있는 날이 이만큼 남아 있으면 재화부터 모은다 (IsSavingUp). int.MaxValue 면 늘 아이템부터다.
        /// </summary>
        public GuideRules(GuideGoal[] goals, int savingDays)
        {
            _goals = goals ?? throw new ArgumentNullException(nameof(goals));
            _savingDays = savingDays;
        }

        /// <summary>
        /// 지금 이뤄져 있는 한 번짜리 목표를 전부 장부에 적는다. 보이던 줄이 아니어도 적는다: 다른 순서로 했거나 꺼 둔 사이에 이룬 일이다.
        /// 사라지는 사실(오늘 찬 상자, 오늘 젖은 밭)이 있으므로 사실이 바뀔 때마다, 그리고 저장하기 직전에 부른다. 적은 것이 있으면 true.
        /// </summary>
        public bool Settle(GuideFacts facts, GuideLedger ledger)
        {
            bool changed = false;
            for (int i = 0; i < _goals.Length; i++)
            {
                GuideGoal goal = _goals[i];
                if (goal.IsOneTime && !ledger.HasGoal(goal.Id) && IsFulfilled(goal, facts, ledger))
                {
                    changed |= ledger.MarkGoal(goal.Id);
                }
            }

            return changed;
        }

        /// <summary>처음 며칠의 줄을 전부 끝난 것으로 적는다. 지내던 저장에서 안내를 처음 켰을 때다: 밭일을 아는 사람에게 다시 시키지 않는다.</summary>
        public void SettleOpening(GuideLedger ledger)
        {
            for (int i = 0; i < _goals.Length; i++)
            {
                if (_goals[i].IsOpening)
                {
                    ledger.MarkGoal(_goals[i].Id);
                }
            }
        }

        /// <summary>
        /// 지금 보일 목표: 위에서부터 보아 끝나지 않았고 지금 할 수 있는 첫 줄. 할 수 있는 줄이 없으면 None (철을 기다린다. 내일 날 것을 기다릴 때는 그 줄과 침대다).
        /// 다 끝났으면 한 번 Farewell, 그것도 장부에 적혔으면 None 이다. 아무것도 바꾸지 않고 할당이 없다. Settle 을 부른 뒤에 부른다.
        /// </summary>
        public GuidePick Pick(GuideFacts facts, GuideLedger ledger)
        {
            bool isAllDone = _goals.Length > 0;
            for (int i = 0; i < _goals.Length; i++)
            {
                if (IsDone(_goals[i], facts, ledger))
                {
                    continue;
                }

                isAllDone = false;
                if (TryOffer(i, facts, out GuidePick pick))
                {
                    return pick;
                }
            }

            return isAllDone && !ledger.HasGoal(GuideGoal.FarewellId)
                ? new GuidePick(GuideGoalKind.Farewell, GuidePick.NoIndex, GuidePick.NoIndex, 0, 0, GuideTarget.None)
                : GuidePick.None;
        }

        /// <summary>
        /// 보이던 목표가 이뤄졌으면 true (도장). 건너뛴 것과 할 수 없게 된 것은 false 다. deliveredWhenShown: 그 목표를 보이기 시작한 때의 DeliveredTotal.
        /// </summary>
        public bool IsReached(GuidePick shown, int deliveredWhenShown, GuideFacts facts, GuideLedger ledger)
        {
            switch (shown.Goal)
            {
                case GuideGoalKind.None:
                case GuideGoalKind.MakeRoom:
                case GuideGoalKind.FindGoods:
                case GuideGoalKind.Farewell:
                    return false;
                case GuideGoalKind.Deliver:
                    return facts.DeliveredTotal > deliveredWhenShown;
                case GuideGoalKind.GatherItem:
                    GuideQuestEntry entry = facts.GetEntry(shown.Entry);
                    return entry.InBag >= entry.Remaining;
                case GuideGoalKind.GatherCoins:
                    return facts.Coins >= facts.RemainingQuestCoins;
                default:
                    return IsDone(_goals[shown.Row], facts, ledger);
            }
        }

        private static bool IsDone(GuideGoal goal, GuideFacts facts, GuideLedger ledger)
        {
            return goal.IsOneTime ? ledger.HasGoal(goal.Id) : IsQuestRowDone(facts);
        }

        // 의뢰의 줄들은 저장하지 않는다. 의뢰의 진행이 이미 저장돼 있다.
        private static bool IsQuestRowDone(GuideFacts facts)
        {
            return facts.IsQuestComplete;
        }

        private bool IsFulfilled(GuideGoal goal, GuideFacts facts, GuideLedger ledger)
        {
            switch (goal.Kind)
            {
                case GuideGoalKind.Harvest:
                    return facts.LeftoverRipe == 0;
                case GuideGoalKind.Plant:
                    int target = PlantTarget(goal.Count, facts);
                    return target > 0 && facts.GrowingCrops >= target;
                case GuideGoalKind.Water:
                    return IsFieldWet(facts) && !IsPlanting(facts, ledger);
                case GuideGoalKind.WaterAgain:
                    // 비가 대신 적신 날은 배운 것이 없다. 다음 마른 날까지 미룬다.
                    return facts.Day > FirstDay && !facts.IsRaining && IsFieldWet(facts) && !IsPlanting(facts, ledger);
                case GuideGoalKind.Ship:
                    return facts.HasShipped;
                case GuideGoalKind.Sleep:
                    return facts.Day > FirstDay;
                case GuideGoalKind.BuySeeds:
                    return facts.HasOpenedShop;
                case GuideGoalKind.Greet:
                    return facts.HasGreeted;
                case GuideGoalKind.SeeBoard:
                    return facts.HasOpenedBoard || facts.IsQuestComplete || facts.DeliveredTotal > 0;
                case GuideGoalKind.VisitRanch:
                    return facts.HasVisitedRanch;
                case GuideGoalKind.TendAnimal:
                    return facts.HasTendedAnimal;
                default:
                    return IsQuestRowDone(facts);
            }
        }

        // 그 줄을 지금 할 수 있으면 pick 에 채운다. 가방이 막고 있으면 그동안만 가방 비우기로 바꿔 보인다.
        private bool TryOffer(int row, GuideFacts facts, out GuidePick pick)
        {
            GuideGoal goal = _goals[row];
            pick = GuidePick.None;
            switch (goal.Kind)
            {
                case GuideGoalKind.Harvest:
                    if (facts.LeftoverRipe < 1)
                    {
                        return false;
                    }

                    if (!facts.HasLeftoverRoom)
                    {
                        return TryMakeRoom(facts, GuideTarget.ShippingBox, out pick);
                    }

                    pick = Counted(goal, row, facts.LeftoverTotal - facts.LeftoverRipe, facts.LeftoverTotal, GuideTarget.LeftoverCrop);
                    return true;
                case GuideGoalKind.Plant:
                    pick = Counted(goal, row, facts.GrowingCrops, PlantTarget(goal.Count, facts), GuideTarget.FreeSoil);
                    return CanPlant(facts) && facts.GrowingCrops < pick.Total;
                case GuideGoalKind.Water:
                    pick = Counted(goal, row, facts.GrowingCrops - facts.DryCrops, facts.GrowingCrops, GuideTarget.DryCrop);
                    return facts.DryCrops > 0;
                case GuideGoalKind.WaterAgain:
                    pick = Counted(goal, row, facts.GrowingCrops - facts.DryCrops, facts.GrowingCrops, GuideTarget.DryCrop);
                    return facts.DryCrops > 0 && facts.Day > FirstDay;
                case GuideGoalKind.Ship:
                    pick = Plain(goal, row, GuideTarget.ShippingBox);
                    return facts.ProduceInBag > 0;
                case GuideGoalKind.Sleep:
                    // 위의 줄에 할 일이 남았으면 여기까지 오지 않는다. "1–4 가 끝났다" 를 따로 보지 않는다: 수확물을 선물해 버려 넣을 것이 없으면 영영 안 끝난다.
                    pick = Plain(goal, row, GuideTarget.Bed);
                    return true;
                case GuideGoalKind.BuySeeds:
                    if (IsBroke(facts))
                    {
                        return TryFindGoods(facts, out pick);
                    }

                    pick = Plain(goal, row, GuideTarget.SeedShop);
                    return facts.CheapestSeedPrice > 0 && facts.Coins >= facts.CheapestSeedPrice;
                case GuideGoalKind.Greet:
                    pick = Plain(goal, row, GuideTarget.Neighbor);
                    return facts.NeighborsOutdoors > 0;
                case GuideGoalKind.SeeBoard:
                    pick = Plain(goal, row, GuideTarget.Board);
                    return true;
                case GuideGoalKind.Deliver:
                    pick = Plain(goal, row, GuideTarget.Board);
                    return HasFullRow(facts) || IsTimeToDropOff(facts);
                case GuideGoalKind.GatherItem:
                    return TryGather(row, facts, out pick);
                case GuideGoalKind.GatherCoins:
                    return TryGatherCoins(row, facts, out pick);
                case GuideGoalKind.VisitRanch:
                    pick = Plain(goal, row, GuideTarget.Ranch);
                    return facts.IsQuestComplete;
                case GuideGoalKind.TendAnimal:
                    pick = Plain(goal, row, GuideTarget.Animal);
                    return facts.IsQuestComplete && facts.AnimalCount > 0;
                default:
                    return false;
            }
        }

        // 철이 먼저 끝나는 줄부터 (남은 날이 같으면 의뢰의 순서). 지금 할 일이 없는 줄(다 심어 두었다, 오늘 나지 않았다, 철이 아니다)은 다음 줄에 자리를 내준다.
        private bool TryGather(int row, GuideFacts facts, out GuidePick pick)
        {
            pick = GuidePick.None;
            bool isSaving = IsSavingUp(facts);
            if (isSaving && HasCoinWork(facts))
            {
                return false;
            }

            int best = GuidePick.NoIndex;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                bool isLater = isSaving && facts.GetEntry(i).WildTarget == GuideTarget.None;
                if (!isLater && GatherStep(facts.GetEntry(i), facts) != GuideTarget.None
                    && (best == GuidePick.NoIndex || facts.GetEntry(i).DaysLeft < facts.GetEntry(best).DaysLeft))
                {
                    best = i;
                }
            }

            if (best == GuidePick.NoIndex)
            {
                return false;
            }

            GuideQuestEntry entry = facts.GetEntry(best);
            GuideTarget step = GatherStep(entry, facts);
            if (NeedsRoom(step) && !entry.HasRoom)
            {
                return TryMakeRoom(facts, HasQuestItemInBag(facts) ? GuideTarget.Board : GuideTarget.ShippingBox, out pick);
            }

            pick = new GuidePick(GuideGoalKind.GatherItem, row, best, entry.Delivered + entry.InBag, entry.Required, step);
            return true;
        }

        // 그 줄을 위해 지금 할 수 있는 다음 일. 없으면 None.
        private static GuideTarget GatherStep(GuideQuestEntry entry, GuideFacts facts)
        {
            int missing = entry.Remaining - entry.InBag;
            if (missing < 1)
            {
                return GuideTarget.None;
            }

            GuideTarget step = entry.WildTarget != GuideTarget.None
                ? (entry.IsFoundNow ? entry.WildTarget : GuideTarget.None)
                : CropStep(entry, facts, missing);

            // 가방이 막고 있고 비울 길도 없으면 할 수 없는 일이다.
            return NeedsRoom(step) && !entry.HasRoom && !facts.CanEmptyBag ? GuideTarget.None : step;
        }

        private static GuideTarget CropStep(GuideQuestEntry entry, GuideFacts facts, int missing)
        {
            if (entry.Ripe > 0)
            {
                return GuideTarget.RipeCrop;
            }

            // 심어 둔 것까지 합쳐 충분하면 더 심지 않는다.
            bool wantsMore = entry.Growing < missing && entry.CanRipen && facts.FreeSoil > 0;
            if (wantsMore && entry.Seeds > 0)
            {
                return GuideTarget.FreeSoil;
            }

            // 든 씨앗을 다 심은 뒤에 물이다 (첫날과 같은 차례). 하루를 말리면 그만큼 늦으므로 가게보다 먼저다.
            // 심으면 마른 칸이 늘고 물을 주면 줄기만 해서 두 일 사이를 오가지 않는다. 비나 일꾼이 적셨으면 마른 칸이 없어 저절로 건너뛴다.
            if (entry.Dry > 0)
            {
                return GuideTarget.DryCrop;
            }

            return wantsMore && entry.SeedPrice > 0 && facts.Coins >= entry.SeedPrice && entry.HasSeedRoom ? GuideTarget.SeedShop : GuideTarget.None;
        }

        private bool TryGatherCoins(int row, GuideFacts facts, out GuidePick pick)
        {
            pick = GuidePick.None;
            if (facts.RemainingQuestCoins < 1 || facts.Coins >= facts.RemainingQuestCoins)
            {
                return TryWait(facts, out pick) || (NeedsSeedMoney(facts) && TryFindGoods(facts, out pick));
            }

            if (IsBroke(facts) && TryFindGoods(facts, out pick))
            {
                return true;
            }

            pick = new GuidePick(
                GuideGoalKind.GatherCoins, row, GuidePick.NoIndex, facts.Coins, facts.RequiredQuestCoins, CoinsTarget(facts));
            return true;
        }

        // 재화가 되는 다음 일 (S6: 줄마다의 할 일이 끝나면 갈 곳이 없어 날이 가지 않았다). 거둘 것 → 팔 것 → 든 씨앗 → 마른 작물 → 모자라면 씨앗, 오늘 할 일이 없으면 자고 나서다.
        private GuideTarget CoinsTarget(GuideFacts facts)
        {
            // 다 거둔 뒤에 한 번에 넣는다. 팔 것이 먼저면 하나 거둘 때마다 상자를 오간다.
            if (facts.RipeCrops > 0 && facts.HasEmptySlot)
            {
                return GuideTarget.RipeCrop;
            }

            GuideTarget sale = SaleTarget(facts);
            if (sale != GuideTarget.None)
            {
                return sale;
            }

            if (CanPlant(facts))
            {
                return GuideTarget.FreeSoil;
            }

            if (facts.DryCrops > 0)
            {
                return GuideTarget.DryCrop;
            }

            bool isShort = (long)facts.Coins + facts.ExpectedCoins < (long)facts.RemainingQuestCoins + CountSeedMoney(facts);
            if (isShort && facts.FreeSoil > 0 && facts.IsCheapestSeedUseful && facts.Coins >= facts.CheapestSeedPrice)
            {
                return GuideTarget.SeedShop;
            }

            if (facts.PromisingCrops > 0 || facts.IsBoxFilled)
            {
                return GuideTarget.Bed;
            }

            return facts.HasEmptySlot && (facts.ForageSpots > 0 || facts.HasRod) ? GuideTarget.Goods : GuideTarget.None;
        }

        // 의뢰에 낼 작물 가운데 아직 심지 않은 것의 씨앗 값. 재화를 내고 나서 심을 것이 없으면 거기서 다시 멈춘다.
        private static int CountSeedMoney(GuideFacts facts)
        {
            int coins = 0;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                int missing = entry.Remaining - entry.InBag - entry.Ripe - entry.Growing - entry.Seeds;
                coins += entry.CanRipen && missing > 0 ? missing * entry.SeedPrice : 0;
            }

            return coins;
        }

        // 상자는 가방의 수확물을 전부 가져간다. 의뢰에 낼 것이 섞여 있으면 게시판에 먼저 들러야 방금 모은 것을 팔아 버리지 않는다.
        private GuideTarget SaleTarget(GuideFacts facts)
        {
            int forQuest = CountQuestItemsInBag(facts);
            if (facts.ProduceInBag <= forQuest)
            {
                return GuideTarget.None;
            }

            return forQuest > 0 ? GuideTarget.Board : GuideTarget.ShippingBox;
        }

        // 재화는 됐고 남은 아이템은 내일 난다. 목표 판이 비면 무엇을 기다리는지 알 수 없으므로 그 줄을 보인 채 침대를 가리킨다. 철이 아닌 것만 남았으면 보이지 않는다.
        private bool TryWait(GuideFacts facts, out GuidePick pick)
        {
            pick = GuidePick.None;
            int row = Array.FindIndex(_goals, goal => goal.Kind == GuideGoalKind.GatherItem);
            for (int i = 0; i < facts.EntryCount && row != GuidePick.NoIndex; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                bool isComing = entry.Growing > 0 || (entry.WildTarget != GuideTarget.None && entry.DaysLeft > 0);
                if (entry.Remaining > entry.InBag && isComing)
                {
                    pick = new GuidePick(GuideGoalKind.GatherItem, row, i, entry.Delivered + entry.InBag, entry.Required, GuideTarget.Bed);
                    return true;
                }
            }

            return false;
        }

        private bool TryFindGoods(GuideFacts facts, out GuidePick pick)
        {
            // 의뢰에 낼 것은 팔 것으로 치지 않는다: 당근 아홉을 모으게 해 놓고 씨앗 값이 없다고 상자로 보내면 도로 0 이 된다 (S6 의 주행).
            GuideTarget target = SaleTarget(facts);
            if (target != GuideTarget.None)
            {
                pick = State(GuideGoalKind.FindGoods, target);
                return true;
            }

            if (facts.HasEmptySlot && (facts.ForageSpots > 0 || facts.HasRod))
            {
                target = GuideTarget.Goods;
            }
            else if (!facts.HasEmptySlot)
            {
                return TryMakeRoom(facts, GuideTarget.ShippingBox, out pick);
            }

            pick = State(GuideGoalKind.FindGoods, target);
            return target != GuideTarget.None;
        }

        // 의뢰의 재화를 먼저 모을 때면 true: 재화가 남았고, 작물을 심을 철이 넉넉하다.
        // 거둔 것을 차례로 다 내면 심을 밑천이 없어져 날마다 한두 개씩만 심게 된다 (S6 의 주행: 스무 날이 지나도 축사에 닿지 못했다). 판 재화로 밭을 채우면 두 줄이 함께 빨라진다.
        private bool IsSavingUp(GuideFacts facts)
        {
            if (facts.RemainingQuestCoins < 1)
            {
                return false;
            }

            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (entry.WildTarget == GuideTarget.None && entry.Remaining > 0 && entry.CanRipen && entry.DaysLeft < _savingDays)
                {
                    return false;
                }
            }

            return true;
        }

        // 재화를 위해 오늘 밭이나 가게나 상자에서 할 일이 있다. 들의 것은 그다음이다: 먼저 주우면 거둔 작물과 한 상자에 들어간다.
        private bool HasCoinWork(GuideFacts facts)
        {
            GuideTarget target = CoinsTarget(facts);
            return target == GuideTarget.ShippingBox || target == GuideTarget.RipeCrop || target == GuideTarget.FreeSoil
                || target == GuideTarget.DryCrop || target == GuideTarget.SeedShop;
        }

        // 재화부터 모으는 동안 주운 클로버와 피라미는 다른 할 일이 없을 때 갖다 낸다. 가방에 두면 다음 날 거둔 작물과 함께 팔린다.
        private bool IsTimeToDropOff(GuideFacts facts)
        {
            if (!IsSavingUp(facts) || !HasQuestItemInBag(facts) || HasCoinWork(facts))
            {
                return false;
            }

            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (entry.WildTarget != GuideTarget.None && GatherStep(entry, facts) != GuideTarget.None)
                {
                    return false;
                }
            }

            return true;
        }

        // 낼 작물의 씨앗을 사야 하는데 재화가 모자란 줄이 있다.
        private static bool NeedsSeedMoney(GuideFacts facts)
        {
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (entry.Remaining > entry.InBag && entry.CanRipen && facts.Coins < entry.SeedPrice)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryMakeRoom(GuideFacts facts, GuideTarget target, out GuidePick pick)
        {
            pick = State(GuideGoalKind.MakeRoom, target);
            return facts.CanEmptyBag;
        }

        // 재화도 씨앗도 팔 것이 될 작물도, 내일 재화가 될 상자도 없다. 가방의 팔 것은 보지 않는다: 하나 주웠다고 목표가 바뀌면 그것을 팔기도 전에 안내가 떠난다.
        private static bool IsBroke(GuideFacts facts)
        {
            return facts.Coins < facts.CheapestSeedPrice && facts.PlantableSeeds == 0 && facts.PromisingCrops == 0 && !facts.IsBoxFilled;
        }

        private static bool CanPlant(GuideFacts facts)
        {
            return facts.PlantableSeeds > 0 && facts.FreeSoil > 0;
        }

        // 심을 수 있는 만큼만 바란다. 씨앗이나 흙이 모자라면 다 심은 것으로 충분하다.
        private static int PlantTarget(int wanted, GuideFacts facts)
        {
            return Math.Min(wanted, facts.GrowingCrops + Math.Min(facts.PlantableSeeds, facts.FreeSoil));
        }

        private static bool IsFieldWet(GuideFacts facts)
        {
            return facts.GrowingCrops > 0 && facts.DryCrops == 0;
        }

        // 심는 줄이 아직 열려 있다. 하나 심고 하나 적신 것을 물 주기가 끝난 것으로 치면 나머지 셋이 마른 채 첫날이 지나간다.
        private bool IsPlanting(GuideFacts facts, GuideLedger ledger)
        {
            for (int i = 0; i < _goals.Length; i++)
            {
                if (_goals[i].Kind == GuideGoalKind.Plant)
                {
                    return !IsDone(_goals[i], facts, ledger) && CanPlant(facts);
                }
            }

            return false;
        }

        // 게시판에 가면 줄 하나가 끝난다: 가방이 한 줄을 채우거나, 재화가 닿거나, 이미 다 냈는데 마무리만 남았다.
        private bool HasFullRow(GuideFacts facts)
        {
            if (facts.IsQuestComplete)
            {
                return false;
            }

            bool isSaving = IsSavingUp(facts);
            int open = 0;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (entry.Remaining < 1)
                {
                    continue;
                }

                open++;
                if (entry.InBag >= entry.Remaining && !(isSaving && entry.WildTarget == GuideTarget.None))
                {
                    return true;
                }
            }

            return facts.RemainingQuestCoins > 0 ? facts.Coins >= facts.RemainingQuestCoins : open == 0;
        }

        private bool HasQuestItemInBag(GuideFacts facts)
        {
            return CountQuestItemsInBag(facts) > 0;
        }

        private int CountQuestItemsInBag(GuideFacts facts)
        {
            // 재화부터 모으는 동안 작물은 팔 것이다.
            bool isSaving = IsSavingUp(facts);
            int count = 0;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (isSaving && entry.WildTarget == GuideTarget.None)
                {
                    continue;
                }

                count += Math.Min(entry.InBag, entry.Remaining);
            }

            return count;
        }

        private static bool NeedsRoom(GuideTarget step)
        {
            return step == GuideTarget.RipeCrop || step == GuideTarget.ForageSpot || step == GuideTarget.FishingWater;
        }

        private static GuidePick Counted(GuideGoal goal, int row, int count, int total, GuideTarget target)
        {
            return new GuidePick(goal.Kind, row, GuidePick.NoIndex, count, total, target);
        }

        private static GuidePick Plain(GuideGoal goal, int row, GuideTarget target)
        {
            return new GuidePick(goal.Kind, row, GuidePick.NoIndex, 0, 0, target);
        }

        private static GuidePick State(GuideGoalKind kind, GuideTarget target)
        {
            return new GuidePick(kind, GuidePick.NoIndex, GuidePick.NoIndex, 0, 0, target);
        }
    }
}
