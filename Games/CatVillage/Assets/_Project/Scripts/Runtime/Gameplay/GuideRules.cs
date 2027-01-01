using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 안내의 판정 (M10f §3.3, §3.5). 목표 표와 사실의 묶음과 장부만 보고 지금 보일 목표 하나를 고른다. 상태가 없고 씬도 시간도 모른다.
    /// 지킬 것은 하나다: 지금 할 수 없는 일을 시키지 않는다. 그래서 줄마다 "이뤄졌다" 말고도 "지금은 할 수 없다" 가 있고, 그런 줄은 건너뛰되 끝난 것으로 적지 않는다.
    /// 첫날이 지난 뒤의 줄은 "날마다의 일" 이다: 거두고, 넣고, 심고, 물 주고, 들에 다녀와 내고, 사고, 잔다. 목표 판은 합계가 아니라 지금 할 그 일 하나를 말한다.
    /// 고양이가 어느 지역에 있는지는 아껴 쓴다. 문을 드나들 때마다 목표가 오가기 쉬우므로, 지역을 덜 건너게 하는 데에만 본다:
    /// 밭 (IsSoilHere, IsSpareSoilHere, DryHere) — 여기 심고 적신 뒤에 떠난다. 마을 (IsErrandHere) — 볼일을 마치고 집의 밭으로 가고, 온 김에 의뢰의 것을 사고 모으고 내고 선물한다.
    /// 상자 (IsBoxHere) — 상자가 있는 곳에서 넣고, 먼 곳에서는 씨앗의 자리를 남긴다. 난 것 (ForageHere) — 사거나 팔기 전에 여기의 것을 마저 줍는다.
    /// </summary>
    public sealed class GuideRules
    {
        private const int FirstDay = GameClock.FirstDay;

        private readonly GuideGoal[] _goals;
        private readonly int _spareSeeds;

        /// <summary>
        /// goals: 보일 차례대로의 목표 표. 배열을 그대로 쥔다. null 이면 ArgumentNullException.
        /// spareSeeds: 집의 밭에 다 심고도 이만큼 남아야 다른 지역의 흙으로 보낸다.
        /// </summary>
        public GuideRules(GuideGoal[] goals, int spareSeeds)
        {
            _goals = goals ?? throw new ArgumentNullException(nameof(goals));
            _spareSeeds = spareSeeds;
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

            // 집에 가서 심거나 물 줄 일. 가게와 게시판이 있는 지역에 와 있으면 여기의 볼일을 마칠 때까지 미룬다: 몇 개 사고 가게를 나온 사람을 돌려보냈다가 다시 부르지 않는다.
            GuidePick later = GuidePick.None;
            for (int i = 0; i < _goals.Length; i++)
            {
                if (IsDone(_goals[i], facts, ledger))
                {
                    continue;
                }

                isAllDone = false;
                bool isWaiting = later.Goal != GuideGoalKind.None;
                if ((isWaiting && !IsErrand(_goals[i].Kind)) || !TryOffer(i, facts, out GuidePick pick))
                {
                    continue;
                }

                bool isHome = (pick.Goal == GuideGoalKind.PlantSeeds && !facts.IsSoilHere) || (pick.Goal == GuideGoalKind.WaterCrops && facts.DryHere == 0);
                if (!isHome || !facts.IsErrandHere)
                {
                    return pick;
                }

                later = pick;
            }

            if (later.Goal != GuideGoalKind.None)
            {
                return later;
            }

            return isAllDone && !ledger.HasGoal(GuideGoal.FarewellId)
                ? new GuidePick(GuideGoalKind.Farewell, GuidePick.NoIndex, GuidePick.NoIndex, 0, 0, GuideTarget.None)
                : GuidePick.None;
        }

        /// <summary>
        /// 보이던 목표에 도장을 찍을 만하면 true. 날마다의 일은 하루에도 여러 번 바뀌므로 둘에만 찍는다: 의뢰의 한 줄이 끝났을 때와, 물 주기로 그날의 일이 끝났을 때다.
        /// 건너뛴 것과 할 수 없게 된 것은 false 다. finishedWhenShown: 그 목표를 보이기 시작한 때의 CountFinishedRows. next: 이제 보일 목표.
        /// </summary>
        public bool IsReached(GuidePick shown, int finishedWhenShown, GuidePick next, GuideFacts facts, GuideLedger ledger)
        {
            switch (shown.Goal)
            {
                case GuideGoalKind.None:
                case GuideGoalKind.MakeRoom:
                case GuideGoalKind.FindGoods:
                case GuideGoalKind.Farewell:
                case GuideGoalKind.PickCrops:
                case GuideGoalKind.SellGoods:
                case GuideGoalKind.PlantSeeds:
                case GuideGoalKind.Forage:
                case GuideGoalKind.Fish:
                case GuideGoalKind.BuyMore:
                case GuideGoalKind.Rest:
                    return false;
                case GuideGoalKind.Deliver:
                    return facts.CountFinishedRows() > finishedWhenShown;
                case GuideGoalKind.WaterCrops:
                    return next.Goal == GuideGoalKind.Rest && IsFieldWet(facts);
                case GuideGoalKind.BuySeeds:
                    // 가게를 보기만 해도 이 줄은 끝난다. 판의 수가 다 차지 않았으면 도장은 거짓말이다.
                    return IsDone(_goals[shown.Row], facts, ledger) && !TryPlanPurchase(facts, out _, out _);
                default:
                    // 날이 지나 사라진 줄은 끝난 줄이지만 해낸 것이 아니다. 장부에 적힌 것만 도장이다.
                    return ledger.HasGoal(_goals[shown.Row].Id);
            }
        }

        /// <summary>게시판을 알고 의뢰가 남아 있으면 true. 그동안 목표 판의 꼬리에 의뢰의 끝난 줄의 수가 보인다.</summary>
        public bool HasQuestTail(GuideFacts facts, GuideLedger ledger)
        {
            int row = FindRow(GuideGoalKind.SeeBoard);
            return row >= 0 && !facts.IsQuestComplete && IsDone(_goals[row], facts, ledger);
        }

        // 가게와 게시판이 있는 지역에서 하는 일.
        private static bool IsErrand(GuideGoalKind kind)
        {
            return kind == GuideGoalKind.SeeBoard || kind == GuideGoalKind.Forage || kind == GuideGoalKind.Fish || kind == GuideGoalKind.Deliver
                || kind == GuideGoalKind.Gift || kind == GuideGoalKind.BuyMore;
        }

        private static bool IsDone(GuideGoal goal, GuideFacts facts, GuideLedger ledger)
        {
            // 날마다의 일은 저장하지 않는다. 의뢰를 마치면 함께 끝나고, 의뢰의 진행은 이미 저장돼 있다.
            // 보일 날이 지난 줄은 못 했어도 지나간다. 장부에는 적지 않는다.
            return goal.IsOneTime ? ledger.HasGoal(goal.Id) || (goal.ToDay > 0 && facts.Day > goal.ToDay) : facts.IsQuestComplete;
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
                case GuideGoalKind.Furnish:
                    return facts.PlacedFurniture > 0;
                case GuideGoalKind.BuySeeds:
                    return facts.HasOpenedShop || facts.IsQuestComplete;
                case GuideGoalKind.Greet:
                    return facts.HasGreeted;
                case GuideGoalKind.Gift:
                    return facts.HasGifted;
                case GuideGoalKind.SeeBoard:
                    return facts.HasOpenedBoard || facts.IsQuestComplete || facts.DeliveredTotal > 0;
                case GuideGoalKind.VisitRanch:
                    return facts.HasVisitedRanch;
                case GuideGoalKind.TendAnimal:
                    return facts.HasTendedAnimal;
                default:
                    return facts.IsQuestComplete;
            }
        }

        // 그 줄을 지금 할 수 있으면 pick 에 채운다. 가방이 막고 있으면 그동안만 가방 비우기로 바꿔 보인다.
        private bool TryOffer(int row, GuideFacts facts, out GuidePick pick)
        {
            GuideGoal goal = _goals[row];
            pick = GuidePick.None;
            if (facts.Day < goal.FromDay)
            {
                return false;
            }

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
                    return CanSell(facts);
                case GuideGoalKind.Sleep:
                    // 위의 줄에 할 일이 남았으면 여기까지 오지 않는다. "1–4 가 끝났다" 를 따로 보지 않는다: 수확물을 선물해 버려 넣을 것이 없으면 영영 안 끝난다.
                    pick = Plain(goal, row, GuideTarget.Bed);
                    return true;
                case GuideGoalKind.Furnish:
                    // 가리킬 곳이 없다: 어디에 놓을지는 플레이어의 것이다. 집 밖에서는 건너뛴다. 놓으러 돌아가게 하지 않는다.
                    pick = Plain(goal, row, GuideTarget.None);
                    return facts.IsAtHome && facts.FurnitureInBag > 0;
                case GuideGoalKind.BuySeeds:
                case GuideGoalKind.BuyMore:
                    return TryBuy(goal, row, facts, out pick);
                case GuideGoalKind.Greet:
                    pick = Plain(goal, row, GuideTarget.Neighbor);
                    return facts.NeighborsOutdoors > 0;
                case GuideGoalKind.Gift:
                    // 이웃이 사는 지역에 와 있고 줄 것이 이미 가방에 있을 때만이다. 선물하러 따로 걷거나 의뢰에 낼 것을 주게 하지 않는다. 살 것과 여기 난 것이 먼저다 (표의 차례): 줄 줄 몰라 헤매도 심을 것은 이미 샀다.
                    pick = Plain(goal, row, GuideTarget.Neighbor);
                    return facts.IsErrandHere && facts.NeighborsOutdoors > 0 && facts.CountGifts() > 0;
                case GuideGoalKind.SeeBoard:
                    pick = Plain(goal, row, GuideTarget.Board);
                    return true;
                case GuideGoalKind.PickCrops:
                    if (facts.RipeCrops > 0 && !facts.HasHarvestRoom)
                    {
                        return TryMakeRoom(facts, FindOutlet(facts), out pick);
                    }

                    pick = Counted(goal, row, 0, facts.RipeCrops, GuideTarget.RipeCrop);
                    return facts.RipeCrops > 0;
                case GuideGoalKind.SellGoods:
                    // 상자가 없는 지역에서는 그곳의 일부터 한다. 남은 것은 자러 가는 길에 넣는다 (TryRest). 여기 난 것은 마저 주워 한 번에 넣는다.
                    pick = IsWorthGathering(facts) ? State(GuideGoalKind.FindGoods, GuideTarget.Goods) : Plain(goal, row, GuideTarget.ShippingBox);
                    return facts.IsBoxHere && CanSell(facts) && !(facts.IsBoxFilled && IsFishing(facts));
                case GuideGoalKind.PlantSeeds:
                    // 여기의 심기가 끝났으면 여기의 새싹에 물부터 준다. 그대로 다른 지역에 심으러 가면 물 한 번을 주러 다시 와야 한다.
                    int plantable = CountPlantable(facts);
                    pick = Counted(goal, row, 0, plantable, GuideTarget.FreeSoil);
                    return plantable > 0 && (facts.IsSoilHere || facts.DryHere == 0);
                case GuideGoalKind.WaterCrops:
                    pick = Counted(goal, row, facts.GrowingCrops - facts.DryCrops, facts.GrowingCrops, GuideTarget.DryCrop);
                    return facts.DryCrops > 0;
                case GuideGoalKind.Forage:
                    return TryGather(goal, row, GuideTarget.ForageSpot, facts, out pick);
                case GuideGoalKind.Fish:
                    // 무엇이 물지 모른다. 마을에서 마지막 칸은 씨앗의 자리다: 딴 물고기가 차지하면 상자에 갔다가 사러 다시 온다.
                    return !(facts.IsErrandHere && facts.EmptySlots == 1 && TryPlanPurchase(facts, out _, out _))
                        && TryGather(goal, row, GuideTarget.FishingWater, facts, out pick);
                case GuideGoalKind.Deliver:
                    pick = Plain(goal, row, GuideTarget.Board);
                    return facts.CountKept() > 0 || (facts.AreItemsDelivered() && facts.Coins >= facts.RemainingQuestCoins);
                case GuideGoalKind.Rest:
                    return TryRest(goal, row, facts, out pick);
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

        // 들에서 얻는 의뢰의 줄 (상자가 남기는 것만. 아니면 모으게 한 것을 상자에 팔게 된다): 철이 먼저 끝나는 줄부터 (남은 날이 같으면 의뢰의 순서). 오늘 나지 않았거나 가방에 다 모은 줄은 건너뛴다.
        private bool TryGather(GuideGoal goal, int row, GuideTarget wild, GuideFacts facts, out GuidePick pick)
        {
            pick = GuidePick.None;
            int best = GuidePick.NoIndex;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry candidate = facts.GetEntry(i);
                if (candidate.IsKept && candidate.WildTarget == wild && candidate.IsFoundNow && candidate.InBag < candidate.Remaining
                    && (best == GuidePick.NoIndex || candidate.DaysLeft < facts.GetEntry(best).DaysLeft))
                {
                    best = i;
                }
            }

            if (best == GuidePick.NoIndex)
            {
                return false;
            }

            GuideQuestEntry entry = facts.GetEntry(best);
            if (!entry.HasRoom || (wild == GuideTarget.FishingWater && !facts.HasFishRoom))
            {
                return TryMakeRoom(facts, FindOutlet(facts), out pick);
            }

            pick = new GuidePick(goal.Kind, row, best, entry.Delivered + entry.InBag, entry.Required, wild);
            return true;
        }

        // 의뢰의 물고기를 낚는 중이다. 딴 물고기가 물 때마다 상자에 다녀오지 않도록, 오늘 이미 넣은 상자는 낚시를 마친 뒤에 다시 찾는다.
        private bool IsFishing(GuideFacts facts)
        {
            int fish = FindRow(GuideGoalKind.Fish);
            return fish != GuidePick.NoIndex && facts.Day >= _goals[fish].FromDay
                && TryGather(_goals[fish], fish, GuideTarget.FishingWater, facts, out GuidePick pick) && pick.Goal == GuideGoalKind.Fish;
        }

        private bool TryBuy(GuideGoal goal, int row, GuideFacts facts, out GuidePick pick)
        {
            if (IsBroke(facts))
            {
                return TryFindGoods(facts, out pick);
            }

            // 사러 가기 전에 여기 난 것부터 줍는다. 밑천이 두 배면 내일의 씨앗도 두 배다. 첫 가게의 줄에는 끼우지 않는다.
            // 상자에서 먼 곳의 마지막 칸은 씨앗의 자리다: 살 것을 산 뒤에 남으면 줍는다. 먼저 채우면 비우러 상자에 갔다가 사러 다시 와야 한다.
            bool hasPurchase = TryPlanPurchase(facts, out int entry, out int count);
            if (goal.Kind == GuideGoalKind.BuyMore && IsWorthGathering(facts) && (!hasPurchase || facts.IsBoxHere || facts.EmptySlots > 1))
            {
                pick = State(GuideGoalKind.FindGoods, GuideTarget.Goods);
                return true;
            }

            pick = GuidePick.None;
            if (!hasPurchase)
            {
                return false;
            }

            if (!(entry == GuidePick.NoIndex ? facts.HasCheapestSeedRoom : facts.GetEntry(entry).HasSeedRoom))
            {
                return TryMakeRoom(facts, FindOutlet(facts), out pick);
            }

            pick = new GuidePick(goal.Kind, row, entry, 0, count, GuideTarget.SeedShop);
            return true;
        }

        // 무엇을 몇 개 살지. entry 가 NoIndex 면 가장 싼 씨앗이다. 살 것이 없으면 false.
        // 의뢰의 씨앗 값을 다 치를 재화가 없는 동안에는 가장 싼 씨앗으로 불린다: 의뢰의 것은 상자가 남기므로 먼저 심으면 재화로 돌아오지 않는다.
        private bool TryPlanPurchase(GuideFacts facts, out int entry, out int count)
        {
            // 이미 든 씨앗이 갈 흙은 뺀다. 집의 밭이 먼저다.
            int home = Math.Max(0, facts.FreeSoil - facts.PlantableSeeds);
            int spare = Math.Max(0, facts.SpareSoil - Math.Max(0, facts.PlantableSeeds - facts.FreeSoil));
            bool isShort = IsShortOfCoins(facts);
            bool isGrowingCoins = isShort && facts.IsCheapestSeedUseful && facts.Coins < CountSeedCost(facts);
            entry = GuidePick.NoIndex;
            count = 0;
            if (!isGrowingCoins && TryPlanQuestSeeds(facts, home, spare, out entry, out count))
            {
                return true;
            }

            count = isShort ? CountCheapestToBuy(facts, home, spare) : 0;
            return count > 0;
        }

        // 의뢰에 모자란 작물의 씨앗. 집의 밭이 찼으면 가게가 있는 지역에 와 있거나 여럿일 때만 다른 지역의 흙에 심으러 간다.
        private bool TryPlanQuestSeeds(GuideFacts facts, int home, int spare, out int entry, out int count)
        {
            entry = GuidePick.NoIndex;
            count = 0;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry candidate = facts.GetEntry(i);
                if (candidate.WildTarget != GuideTarget.None || !candidate.CanRipen || candidate.Missing < 1 || candidate.SeedPrice < 1)
                {
                    continue;
                }

                int fits = Math.Min(Math.Min(candidate.Missing, home + spare), facts.Coins / candidate.SeedPrice);
                bool isWorthATrip = home > 0 || facts.IsErrandHere || IsWorthASecondField(fits, facts);
                if (fits > 0 && isWorthATrip && (entry == GuidePick.NoIndex || IsBetterSeed(candidate, facts.GetEntry(entry))))
                {
                    entry = i;
                    count = fits;
                }
            }

            return count > 0;
        }

        // 집의 밭에 못 들어가는 씨앗 seeds 개를 다른 지역의 흙까지 들고 갈 만하다: 여럿이거나, 집의 밭에 곧 날 자리로는 모자란다.
        // 뒤의 것이 없으면 철이 끝나 못 익을 작물로 찬 밭에서 몇 개 남은 의뢰의 작물이 다음 해까지 밀린다.
        private bool IsWorthASecondField(int seeds, GuideFacts facts)
        {
            return seeds >= _spareSeeds || facts.FreeSoil + facts.PromisingCrops < seeds;
        }

        private int CountCheapestToBuy(GuideFacts facts, int home, int spare)
        {
            if (!facts.IsCheapestSeedUseful || facts.CheapestSeedPrice < 1)
            {
                return 0;
            }

            int affordable = facts.Coins / facts.CheapestSeedPrice;
            bool isWorthATrip = spare >= _spareSeeds && affordable >= home + _spareSeeds;
            return Math.Min(affordable, isWorthATrip ? home + spare : home);
        }

        // 가방에 들어가는 것, 그다음 철이 먼저 끝나는 것.
        private static bool IsBetterSeed(GuideQuestEntry candidate, GuideQuestEntry best)
        {
            return candidate.HasSeedRoom == best.HasSeedRoom ? candidate.DaysLeft < best.DaysLeft : candidate.HasSeedRoom;
        }

        // 이 철에 심을 수 있는 의뢰의 작물 가운데 씨앗조차 없는 것의 값.
        private static long CountSeedCost(GuideFacts facts)
        {
            long coins = 0;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                coins += entry.WildTarget == GuideTarget.None && entry.CanRipen ? (long)entry.Missing * entry.SeedCost : 0L;
            }

            return coins;
        }

        // 할 일을 마저 해도 의뢰를 마칠 재화가 안 된다.
        private static bool IsShortOfCoins(GuideFacts facts)
        {
            return CountCoinsComing(facts) < CountCoinsNeeded(facts);
        }

        // 고양이가 있는 지역에 난 것을 더 주워 팔 만하다: 줍기를 배우는 날부터, 재화가 모자란 동안, 가방에 자리가 있을 때.
        private bool IsWorthGathering(GuideFacts facts)
        {
            return KnowsForaging(facts) && facts.ForageHere > 0 && facts.HasEmptySlot && IsShortOfCoins(facts);
        }

        private bool KnowsForaging(GuideFacts facts)
        {
            int forage = FindRow(GuideGoalKind.Forage);
            return forage != GuidePick.NoIndex && facts.Day >= _goals[forage].FromDay;
        }

        // 의뢰를 마치기까지 드는 재화: 아직 내지 않은 의뢰의 몫과, 씨앗조차 없는 작물의 씨앗 값.
        // 이 철에 못 심는 작물의 값도 넣는다. 겨울에 "다 모았다" 고 하면 봄에 씨앗을 하루에 하나씩밖에 못 산다.
        private static long CountCoinsNeeded(GuideFacts facts)
        {
            long coins = facts.RemainingQuestCoins;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                coins += entry.WildTarget == GuideTarget.None ? (long)entry.Missing * entry.SeedCost : 0L;
            }

            return coins;
        }

        // 가진 재화와, 할 일을 마저 하면 들어올 재화: 찬 상자, 가방의 팔 것, 자라는 팔 것. 의뢰에 낼 것은 재화가 되지 않는다.
        private static long CountCoinsComing(GuideFacts facts)
        {
            long coins = (long)facts.Coins + facts.GoodsCoins + facts.CropCoins;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                coins -= (long)Math.Min(entry.Remaining, entry.InBag + entry.Ripe + entry.Growing) * entry.SellPrice;
            }

            return coins;
        }

        // 그 종류의 첫 줄. 표에 없으면 NoIndex. 판정마다 불리므로 할당하지 않는다.
        private int FindRow(GuideGoalKind kind)
        {
            for (int i = 0; i < _goals.Length; i++)
            {
                if (_goals[i].Kind == kind)
                {
                    return i;
                }
            }

            return GuidePick.NoIndex;
        }

        // 가방의 것을 어디에 풀지. 상자는 의뢰의 것을 남기므로, 의뢰의 것뿐이면 게시판이다. 게시판이 있는 지역에 와 있으면 먼저 거기에 낸다.
        private static GuideTarget FindOutlet(GuideFacts facts)
        {
            return facts.CountKept() > 0 && (facts.IsErrandHere || !CanSell(facts)) ? GuideTarget.Board : GuideTarget.ShippingBox;
        }

        // 오늘 할 일이 끝났다. 아직 넣지 않은 팔 것이 있으면 자러 가는 길에 넣고, 내일 올 것이 있으면 잔다. 기다릴 것이 없으면 팔 것을 찾고, 그것도 없으면 철을 기다린다 (보이지 않는다).
        private bool TryRest(GuideGoal goal, int row, GuideFacts facts, out GuidePick pick)
        {
            int sell = FindRow(GuideGoalKind.SellGoods);
            if (sell != GuidePick.NoIndex && CanSell(facts))
            {
                pick = Plain(_goals[sell], sell, GuideTarget.ShippingBox);
                return true;
            }

            // 모자란 의뢰 작물의 씨앗 값이 없다. 자라는 것이 한둘 있다고 그냥 자면 하루에 씨앗 하나씩만 는다. 줍기를 배우는 날부터 하루에 한 번, 상자가 빈 동안만 시킨다.
            if (!facts.IsBoxFilled && KnowsForaging(facts) && NeedsSeedMoney(facts) && TryFindGoods(facts, out pick))
            {
                return true;
            }

            pick = Plain(goal, row, GuideTarget.Bed);
            return facts.PromisingCrops > 0 || facts.IsBoxFilled || IsWildComing(facts)
                || (IsShortOfCoins(facts) && TryFindGoods(facts, out pick));
        }

        // 의뢰의 채집물이나 물고기를 아직 다 못 모았고 철도 남았다. 내일 또 난다.
        private static bool IsWildComing(GuideFacts facts)
        {
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (entry.WildTarget != GuideTarget.None && entry.Remaining > entry.InBag && entry.DaysLeft > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // 상자가 한 번의 누름으로 받는 것이 가방에 있다: 남기기 시작한 뒤에는 의뢰의 것을 뺀다 (결정 201).
        private static bool CanSell(GuideFacts facts)
        {
            return facts.ProduceInBag > facts.CountKept();
        }

        private bool TryFindGoods(GuideFacts facts, out GuidePick pick)
        {
            // 여기 난 것은 마저 줍는다. 하나 줍고 상자에 가면 씨앗 하나 값이라 하루에 하나씩만 는다.
            int row = FindRow(GuideGoalKind.SellGoods);
            if (CanSell(facts) && (facts.ForageHere < 1 || !facts.HasEmptySlot))
            {
                pick = row != GuidePick.NoIndex ? Plain(_goals[row], row, GuideTarget.ShippingBox) : State(GuideGoalKind.FindGoods, GuideTarget.ShippingBox);
                return true;
            }

            if (!facts.HasEmptySlot)
            {
                return TryMakeRoom(facts, FindOutlet(facts), out pick);
            }

            pick = State(GuideGoalKind.FindGoods, GuideTarget.Goods);
            return facts.ForageSpots > 0 || facts.HasRod;
        }

        // 낼 작물의 씨앗을 사야 하는데 재화가 모자란 줄이 있다.
        private static bool NeedsSeedMoney(GuideFacts facts)
        {
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (entry.WildTarget == GuideTarget.None && entry.CanRipen && entry.Missing > 0 && facts.Coins < entry.SeedPrice)
                {
                    return true;
                }
            }

            return false;
        }

        // 지금 심을 수 있는 씨앗의 수. 집의 밭에 다 심고 몇 개 남은 것은 다른 지역까지 들고 가게 하지 않는다: 내일 빈 자리가 난다. 이미 거기 와 있거나 날 자리가 없으면 심고 간다.
        private int CountPlantable(GuideFacts facts)
        {
            int left = facts.PlantableSeeds - facts.FreeSoil;
            bool usesSpare = left > 0 && (facts.IsSpareSoilHere || IsWorthASecondField(left, facts));
            return Math.Min(facts.PlantableSeeds, facts.FreeSoil + (usesSpare ? facts.SpareSoil : 0));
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
