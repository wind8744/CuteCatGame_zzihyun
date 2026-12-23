using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 안내의 판정 (M10f §3.3, §3.5). 목표 표와 사실의 묶음과 장부만 보고 지금 보일 목표 하나를 고른다. 상태가 없고 씬도 시간도 모른다.
    /// 지킬 것은 하나다: 지금 할 수 없는 일을 시키지 않는다. 그래서 줄마다 "이뤄졌다" 말고도 "지금은 할 수 없다" 가 있고, 그런 줄은 건너뛰되 끝난 것으로 적지 않는다.
    /// 첫날이 지난 뒤의 줄은 "날마다의 일" 이다: 거두고, 넣고, 심고, 물 주고, 들에 다녀와 내고, 사고, 잔다. 목표 판은 합계가 아니라 지금 할 그 일 하나를 말한다.
    /// 고양이가 어느 지역에 있는지는 세 곳에서만 본다 (여기의 새싹을 말린 채 떠나지 않기, 마을의 볼일을 마치고 심으러 가기, 상자가 있는 곳에서 넣기). 더 넣으면 문을 드나들 때마다 목표가 오간다.
    /// </summary>
    public sealed class GuideRules
    {
        private const int FirstDay = GameClock.FirstDay;

        // 내다보는 며칠 안에는 의뢰의 재화가 모이지 않는다.
        private const int NotSoon = -1;

        private readonly GuideGoal[] _goals;
        private readonly int _savingDays;
        private readonly int _spareSeeds;

        /// <summary>
        /// goals: 보일 차례대로의 목표 표. 배열을 그대로 쥔다. null 이면 ArgumentNullException.
        /// savingDays: 의뢰의 작물을 심을 수 있는 날이 이만큼 남아 있으면 재화부터 모은다 (IsKeepingCrops). int.MaxValue 면 늘 의뢰의 작물부터다.
        /// spareSeeds: 집의 밭에 다 심고도 이만큼 남아야 다른 지역의 흙으로 보낸다.
        /// </summary>
        public GuideRules(GuideGoal[] goals, int savingDays, int spareSeeds)
        {
            _goals = goals ?? throw new ArgumentNullException(nameof(goals));
            _savingDays = savingDays;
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
                    return IsDone(_goals[shown.Row], facts, ledger);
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
                || kind == GuideGoalKind.BuyMore;
        }

        private static bool IsDone(GuideGoal goal, GuideFacts facts, GuideLedger ledger)
        {
            // 날마다의 일은 저장하지 않는다. 의뢰를 마치면 함께 끝나고, 의뢰의 진행은 이미 저장돼 있다.
            return goal.IsOneTime ? ledger.HasGoal(goal.Id) : facts.IsQuestComplete;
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
                    return facts.HasOpenedShop || facts.IsQuestComplete;
                case GuideGoalKind.Greet:
                    return facts.HasGreeted;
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
                    // 의뢰에 낼 것뿐이면 상자를 가르치지 않는다. 다른 것이 있으면 함께 넣는다: 가는 길에 하나 주웠다고 첫날의 출하를 건너뛰지 않는다.
                    pick = Plain(goal, row, GuideTarget.ShippingBox);
                    return facts.ProduceInBag > CountKept(facts);
                case GuideGoalKind.Sleep:
                    // 위의 줄에 할 일이 남았으면 여기까지 오지 않는다. "1–4 가 끝났다" 를 따로 보지 않는다: 수확물을 선물해 버려 넣을 것이 없으면 영영 안 끝난다.
                    pick = Plain(goal, row, GuideTarget.Bed);
                    return true;
                case GuideGoalKind.BuySeeds:
                case GuideGoalKind.BuyMore:
                    return TryBuy(goal, row, facts, out pick);
                case GuideGoalKind.Greet:
                    pick = Plain(goal, row, GuideTarget.Neighbor);
                    return facts.NeighborsOutdoors > 0;
                case GuideGoalKind.SeeBoard:
                    pick = Plain(goal, row, GuideTarget.Board);
                    return !IsTooEarlyToPay(facts);
                case GuideGoalKind.PickCrops:
                    if (facts.RipeCrops > 0 && !facts.HasHarvestRoom)
                    {
                        return TryMakeRoom(facts, FindOutlet(facts), out pick);
                    }

                    pick = Counted(goal, row, 0, facts.RipeCrops, GuideTarget.RipeCrop);
                    return facts.RipeCrops > 0;
                case GuideGoalKind.SellGoods:
                    // 상자가 없는 지역에서는 그곳의 일부터 한다. 남은 것은 자러 가는 길에 넣는다 (TryRest).
                    pick = Plain(goal, row, GuideTarget.ShippingBox);
                    return facts.IsBoxHere && CanSell(facts);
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
                    return TryGather(goal, row, GuideTarget.FishingWater, facts, out pick);
                case GuideGoalKind.Deliver:
                    pick = Plain(goal, row, GuideTarget.Board);
                    return !IsTooEarlyToPay(facts)
                        && (CountKept(facts) > 0 || HasQuestCoins(facts) || facts.CountFinishedRows() == facts.QuestRows);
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

        // 들에서 얻는 의뢰의 줄: 철이 먼저 끝나는 줄부터 (남은 날이 같으면 의뢰의 순서). 오늘 나지 않았거나 가방에 다 모은 줄은 건너뛴다.
        private bool TryGather(GuideGoal goal, int row, GuideTarget wild, GuideFacts facts, out GuidePick pick)
        {
            pick = GuidePick.None;
            if (IsTooEarlyToPay(facts))
            {
                // 지금 모으면 낼 수도 없고, 가방에 든 채로는 거둔 것을 상자에 넣을 수도 없다.
                return false;
            }

            int best = GuidePick.NoIndex;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry candidate = facts.GetEntry(i);
                if (candidate.WildTarget == wild && candidate.IsFoundNow && candidate.InBag < candidate.Remaining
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

        private bool TryBuy(GuideGoal goal, int row, GuideFacts facts, out GuidePick pick)
        {
            if (IsBroke(facts))
            {
                return TryFindGoods(facts, out pick);
            }

            pick = GuidePick.None;
            if (!TryPlanPurchase(facts, out int entry, out int count))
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

        // 오늘 살 씨앗. 의뢰의 재화가 며칠 안에 모일 것이 보이면 의뢰에 모자란 작물을, 아직이면 가장 싼 씨앗으로 빈 흙을 채워 재화를 불린다.
        // entry 가 NoIndex 면 가장 싼 씨앗이다. 심을 수 있고 살 수 있는 만큼만 센다. 가방에 자리가 있는지는 부르는 쪽이 본다: 자리가 있는 씨앗을 먼저 고를 뿐이다.
        private bool TryPlanPurchase(GuideFacts facts, out int entry, out int count)
        {
            entry = GuidePick.NoIndex;
            count = 0;
            int home = Math.Max(0, facts.FreeSoil - facts.PlantableSeeds);
            int spare = Math.Max(0, facts.SpareSoil - Math.Max(0, facts.PlantableSeeds - facts.FreeSoil));
            int days = CountDaysToPay(facts);
            if (days != NotSoon || facts.RemainingQuestCoins < 1 || IsSeasonEnding(facts))
            {
                bool needsMore = false;
                for (int i = 0; i < facts.EntryCount; i++)
                {
                    GuideQuestEntry candidate = facts.GetEntry(i);
                    int missing = CountMissing(candidate, Math.Max(0, days));
                    if (missing < 1 || candidate.SeedPrice < 1)
                    {
                        continue;
                    }

                    // 낼 날보다 먼저 익는 것은 팔린다. 의뢰의 몫으로 사면 심는 만큼 다시 모자라 하나씩 사러 오간다.
                    if (candidate.DaysToGrow < days)
                    {
                        needsMore = true;
                        continue;
                    }

                    // 가게가 있는 지역에 와 있으면 의뢰의 작물은 몇 안 돼도 그곳의 흙까지 쓴다: 산 자리에서 심고 간다. 집의 밭이 다 찬 뒤에 그 몇 개를 사러 다시 가게 하지는 않는다.
                    int fits = Math.Min(Math.Min(missing, home + spare), facts.Coins / candidate.SeedPrice);
                    needsMore |= facts.Coins < candidate.SeedPrice;
                    if (home == 0 && !facts.IsErrandHere && fits < _spareSeeds)
                    {
                        continue;
                    }

                    if (fits > 0 && (entry == GuidePick.NoIndex || IsBetterSeed(candidate, facts.GetEntry(entry))))
                    {
                        entry = i;
                        count = fits;
                    }
                }

                // 그 씨앗을 살 재화가 없거나 아직 심을 때가 아니면 싼 것으로 불린다. 여기서 멈추면 다시 움직일 밑천이 없다 (S6 의 막다른 길).
                if (count > 0 || !(needsMore || (days == NotSoon && facts.RemainingQuestCoins > 0)))
                {
                    return count > 0;
                }
            }

            if (!facts.IsCheapestSeedUseful || facts.CheapestSeedPrice < 1)
            {
                return false;
            }

            int affordable = facts.Coins / facts.CheapestSeedPrice;
            bool isWorthATrip = spare >= _spareSeeds && affordable >= home + _spareSeeds;
            count = Math.Min(affordable, isWorthATrip ? home + spare : home);
            return count > 0;
        }

        // 가방에 들어가는 것, 그다음 철이 먼저 끝나는 것.
        private static bool IsBetterSeed(GuideQuestEntry candidate, GuideQuestEntry best)
        {
            return candidate.HasSeedRoom == best.HasSeedRoom ? candidate.DaysLeft < best.DaysLeft : candidate.HasSeedRoom;
        }

        // 앞으로 며칠이면 의뢰의 재화와 모자란 의뢰 작물의 씨앗 값이 함께 모이는지 (0 이면 지금). 그날 전에 거두는 것은 팔고, 그날부터 거두는 것은 의뢰에 낸다고 셈한다.
        // 이것이 하나뿐인 계획이다: 이 날이 보이기 전에는 불리고, 보이면 의뢰의 작물을 심고, 그날이 오면 팔지 않고 낸다.
        private static int CountDaysToPay(GuideFacts facts)
        {
            if (facts.RemainingQuestCoins < 1)
            {
                return NotSoon;
            }

            long coins = facts.Coins;
            for (int days = 0; days < GuideFacts.PlanDays; days++)
            {
                if (days > 0)
                {
                    coins += facts.GetRipeningCoins(days - 1) + (days == 1 ? facts.IncomingCoins : 0);
                }

                long seeds = 0;
                for (int i = 0; i < facts.EntryCount; i++)
                {
                    // 이 철에 못 심는 작물의 값도 남겨 둔다. 겨울에 재화를 다 내고 나면 봄에 씨앗을 하루에 하나씩밖에 못 산다.
                    seeds += (long)CountUncovered(facts.GetEntry(i), days) * facts.GetEntry(i).SeedCost;
                }

                if (coins >= facts.RemainingQuestCoins + seeds)
                {
                    return days;
                }
            }

            return NotSoon;
        }

        // days 일 뒤부터 거두는 것만 의뢰에 낼 때, 아직 씨앗조차 없는 작물의 수. 들에서 얻는 줄과 이 철에 심을 수 없는 줄은 0 이다.
        private static int CountMissing(GuideQuestEntry entry, int days)
        {
            return entry.WildTarget != GuideTarget.None || !entry.CanRipen ? 0 : CountUncovered(entry, days);
        }

        // 같은 것을 철을 따지지 않고 센다.
        private static int CountUncovered(GuideQuestEntry entry, int days)
        {
            int kept = entry.Ripe + entry.Growing + (entry.DaysToGrow < days ? 0 : entry.Seeds) + (days == 0 ? entry.InBag : 0);
            for (int i = 0; i < days; i++)
            {
                kept -= entry.GetRipening(i);
            }

            return Math.Max(0, entry.Remaining - kept);
        }

        // 거둔 의뢰의 작물을 팔지 않고 낼 때면 true: 재화를 다 냈거나, 재화와 씨앗 값이 다 모였거나, 심을 철이 얼마 남지 않았다.
        // 그 전에 거둔 것을 차례로 내면 심을 밑천이 없어져 날마다 한두 개씩만 심게 된다 (S6 의 주행: 스무 날이 지나도 축사에 닿지 못했다).
        private bool IsKeepingCrops(GuideFacts facts)
        {
            return facts.RemainingQuestCoins < 1 || CountDaysToPay(facts) == 0 || IsSeasonEnding(facts);
        }

        private bool IsSeasonEnding(GuideFacts facts)
        {
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                if (entry.WildTarget == GuideTarget.None && entry.Remaining > 0 && entry.CanRipen && entry.DaysLeft < _savingDays)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasQuestCoins(GuideFacts facts)
        {
            return facts.RemainingQuestCoins > 0 && facts.Coins >= facts.RemainingQuestCoins;
        }

        // 의뢰의 재화는 있는데 남은 작물의 씨앗 값이 모자라고, 더 벌 길이 있다. 게시판은 무엇을 내러 가든 가진 재화에서 의뢰의 몫을 한 번에 가져간다:
        // 지금 가면 씨앗을 하루에 하나씩밖에 못 사게 된다 (고침 3: 첫날 당근을 심은 판이 20일째에야 축사에 닿았다). 씨앗을 사서 의뢰의 몫보다 적어지면 이 상태가 아니다.
        private bool IsTooEarlyToPay(GuideFacts facts)
        {
            return HasQuestCoins(facts) && CountDaysToPay(facts) != 0
                && (facts.PromisingCrops > 0 || facts.IsBoxFilled || facts.ProduceInBag > CountKept(facts) || TryPlanPurchase(facts, out _, out _));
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

        // 가방의 것을 어디에 풀지. 의뢰에 낼 것이 있으면 게시판이다 (모으라 한 것을 팔라고 하지 않는다). 재화를 아직 내면 안 되는 동안에는 그것까지 상자다: 몇 개는 다시 모으면 된다.
        private GuideTarget FindOutlet(GuideFacts facts)
        {
            return CountKept(facts) > 0 && !IsTooEarlyToPay(facts) ? GuideTarget.Board : GuideTarget.ShippingBox;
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

            // 의뢰의 재화는 냈는데 남은 작물의 씨앗 값이 없다. 자라는 것이 한둘 있다고 그냥 자면 하루에 씨앗 하나씩만 는다. 하루에 한 번, 상자가 빈 동안만 시킨다.
            if (facts.RemainingQuestCoins < 1 && !facts.IsBoxFilled && NeedsSeedMoney(facts) && TryFindGoods(facts, out pick))
            {
                return true;
            }

            pick = Plain(goal, row, GuideTarget.Bed);
            return facts.PromisingCrops > 0 || facts.IsBoxFilled || IsWildComing(facts)
                || ((facts.RemainingQuestCoins > 0 || NeedsSeedMoney(facts)) && TryFindGoods(facts, out pick));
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

        // 상자는 가방의 수확물을 전부 가져간다. 의뢰에 낼 것이 섞여 있으면 게시판에 먼저 들러야 방금 모은 것을 팔아 버리지 않는다.
        private bool CanSell(GuideFacts facts)
        {
            return facts.ProduceInBag > 0 && CountKept(facts) == 0;
        }

        private bool TryFindGoods(GuideFacts facts, out GuidePick pick)
        {
            // 의뢰에 낼 것은 팔 것으로 치지 않는다: 당근 아홉을 모으게 해 놓고 씨앗 값이 없다고 상자로 보내면 도로 0 이 된다 (S6 의 주행).
            // 이미 모았으면 할 일은 모으기가 아니라 내기나 넣기다.
            if (facts.ProduceInBag > CountKept(facts))
            {
                GuideTarget outlet = FindOutlet(facts);
                GuideGoalKind kind = outlet == GuideTarget.Board ? GuideGoalKind.Deliver : GuideGoalKind.SellGoods;
                int row = FindRow(kind);
                pick = row != GuidePick.NoIndex ? Plain(_goals[row], row, outlet) : State(GuideGoalKind.FindGoods, outlet);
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
                if (CountMissing(facts.GetEntry(i), 0) > 0 && facts.Coins < facts.GetEntry(i).SeedPrice)
                {
                    return true;
                }
            }

            return false;
        }

        // 지금 심을 수 있는 씨앗의 수. 집의 밭에 다 심고 몇 개 남은 것은 다른 지역까지 들고 가게 하지 않는다: 내일 빈 자리가 난다. 이미 거기 와 있으면 심고 간다.
        private int CountPlantable(GuideFacts facts)
        {
            int left = facts.PlantableSeeds - facts.FreeSoil;
            bool usesSpare = left >= _spareSeeds || (left > 0 && facts.IsSpareSoilHere);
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

        // 가방에 든 것 가운데 게시판에 낼 것. 불리는 동안의 작물은 팔 것이다.
        private int CountKept(GuideFacts facts)
        {
            bool isKeeping = IsKeepingCrops(facts);
            int count = 0;
            for (int i = 0; i < facts.EntryCount; i++)
            {
                GuideQuestEntry entry = facts.GetEntry(i);
                count += isKeeping || entry.WildTarget != GuideTarget.None ? Math.Min(entry.InBag, entry.Remaining) : 0;
            }

            return count;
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
