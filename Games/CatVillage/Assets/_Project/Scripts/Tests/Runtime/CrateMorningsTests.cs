using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 끝 단계의 축사와 공방에서 상자를 가장 빨리 채우는 일꾼 셋 (목장, 채집, 공방) 을 두고 사흘을 비운 뒤 하룻밤을 더 잔 네 아침의 받는 상자를 실제 주인들로 잰다 (M11b S17, B1.2).
    /// 떠나는 날은 채집이 가장 많이 나는 네 아침의 앞날이다. 종이 계산은 빌더의 PlaceholderWork.ValidateCrate 다.
    /// 남은 자리와 다섯째 아침의 실측은 환경 변수 CATVILLAGE_MEASURE_DIR 이 있을 때만 돌고 그 폴더의 crate.csv 에 적는다.
    /// </summary>
    public sealed class CrateMorningsTests : SceneTestBase
    {
        private const string MeasureDirectoryVariable = "CATVILLAGE_MEASURE_DIR";
        private const string MeasureFileName = "crate.csv";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const int FirstDay = 1;
        private const int YearDays = PlayModeTestHelpers.DaysPerSeason * GameCalendar.SeasonCount;
        private const int FullLevel = 2;
        private const int AtelierSlots = 4;
        private const int Animals = 8;
        private const int AwayDays = PlayModeTestHelpers.MaxAwayDays;
        private const int Mornings = AwayDays + 1;
        private const int Coins = 5000;

        // 상자의 빈 자리를 재는 채움: 일꾼이 가져오지 않는 아이템이라 다른 항목과 섞이지 않는다.
        private const string FillerItemId = PlayModeTestHelpers.SaladItemId;
        private const int MaxFiller = 12;

        private readonly Vector2Int _start = new Vector2Int(1, 4);

        // 채집이 가장 많이 나는 네 아침의 앞날과 그 수.
        private int _leaveDay;
        private int _gathered;

        [UnityTest]
        public IEnumerator FourMornings_EndStageWithTheFastestWorkers_FitTheCrateAndTheBag()
        {
            yield return FindLeaveDay();
            yield return Leave(0);
            yield return Sleep();

            Assert.AreEqual(_leaveDay + Mornings, Cycle.Day, "전제: 네 아침이 지났다");
            TestContext.Out.WriteLine(
                "네 아침 (" + _leaveDay + " 일에 떠남): 상자 " + Work.CrateCount + " / " + PlayModeTestHelpers.CrateCapacity + ", 채집 " + _gathered);
            Assert.AreEqual(_gathered + Mornings * Animals, Work.CrateCount, "네 아침에 난 것이 전부 상자에 있다");
            Assert.Less(Work.CrateCount, PlayModeTestHelpers.CrateCapacity, "상자가 찼다");
            for (int i = 0; i < Animals; i++)
            {
                Assert.IsFalse(Ranch.HasProduct(i), "자리가 없어 거두지 못한 동물: " + i);
            }

            // 비운 뒤의 가방 (낚싯대뿐) 에 한 번에 다 들어간다.
            Work.TakeAll();
            Assert.AreEqual(0, Work.CrateCount, "가방에 다 들어가지 않았다");
        }

        [UnityTest]
        public IEnumerator Measure_RoomLeftAndFifthMorning()
        {
            string directory = Environment.GetEnvironmentVariable(MeasureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore("환경 변수 " + MeasureDirectoryVariable + " 이 없다");
            }

            string path = Path.Combine(directory, MeasureFileName);
            yield return FindLeaveDay();

            // 날마다 일꾼이 가져오는 채집의 수와 가짓수 (가방의 칸).
            for (int day = FirstDay; day <= YearDays; day++)
            {
                var kinds = new HashSet<string>();
                int count = CountGathered(day, kinds);
                File.AppendAllText(path, "gather," + day + "," + Seasons.GetSeason(day) + "," + count + "," + kinds.Count + "\n");
            }

            yield return Leave(0);
            File.AppendAllText(path, "mornings,3,leave " + _leaveDay + "," + Work.CrateCount + "\n");
            for (int morning = Mornings; morning <= Mornings + 2; morning++)
            {
                yield return Sleep();
                File.AppendAllText(path, string.Join(
                    ",", "mornings", morning, "products left " + CountProducts(), Work.CrateCount, "coins " + Economy.Coins) + "\n");
            }

            Work.TakeAll();
            int filled = 0;
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                filled += Bag.GetCount(i) > 0 ? 1 : 0;
            }

            File.AppendAllText(path, "bag slots after taking," + filled + ",left " + Work.CrateCount + "\n");

            // 상자에 다른 것을 미리 넣어 두고, 네 아침에 잃거나 남는 것이 생기는 가장 작은 수를 찾는다.
            for (int filler = 0; filler <= MaxFiller; filler++)
            {
                yield return Leave(filler);
                yield return Sleep();
                int unemptied = Atelier.CountReady(0) + Atelier.CountReady(1);
                File.AppendAllText(path, string.Join(
                    ",", "filler", filler, Work.CrateCount, "products left " + CountProducts(), "ready left " + unemptied, "coins " + Economy.Coins,
                    "expected " + (_gathered + Mornings * Animals + filler)) + "\n");
            }
        }

        private IEnumerator FindLeaveDay()
        {
            yield return LoadGameFrozen();
            var kinds = new HashSet<string>();
            _gathered = 0;
            for (int leave = FirstDay; leave <= YearDays; leave++)
            {
                int count = 0;
                for (int morning = 1; morning <= Mornings; morning++)
                {
                    count += CountGathered(leave + morning, kinds);
                }

                if (count > _gathered)
                {
                    _gathered = count;
                    _leaveDay = leave;
                }
            }
        }

        private int CountGathered(int day, HashSet<string> kinds)
        {
            int count = 0;
            for (int slot = 0; slot < WorkData.GatherSlotCount; slot++)
            {
                ItemDefinition item = WorkData.GetGatherItem(slot, day, Seasons.GetSeason(day));
                if (item != null)
                {
                    count++;
                    kinds.Add(item.Id);
                }
            }

            return count;
        }

        private int CountProducts()
        {
            int count = 0;
            for (int i = 0; i < Animals; i++)
            {
                count += Ranch.HasProduct(i) ? 1 : 0;
            }

            return count;
        }

        // 그 날 동물을 다 돌보고 공방의 칸 여덟이 다 된 채로 떠나 사흘을 비운다. 상자에는 filler 개의 다른 것이 있다.
        private IEnumerator Leave(int filler)
        {
            var animals = new string[Animals];
            for (int i = 0; i < Animals; i++)
            {
                animals[i] = PlayModeTestHelpers.RanchAnimalJson(_leaveDay, 0, 0);
            }

            var slots = new List<string>();
            for (int i = 0; i < AtelierSlots; i++)
            {
                slots.Add(PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, _leaveDay));
                slots.Add(PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.PickleJarStationId, PlayModeTestHelpers.PickledEggItemId, _leaveDay));
            }

            string[] jobs =
            {
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, 0),
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, NabiId, 0, 0),
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.AtelierJobId, KkamiId, 0, 0),
            };
            string[] crate = filler > 0 ? new[] { PlayModeTestHelpers.SlotJson(FillerItemId, filler) } : new string[0];
            yield return LoadWork(
                true, PlayModeTestHelpers.HomeRegionId, _start, _leaveDay,
                PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1)),
                PlayModeTestHelpers.EconomyJson(Coins), null, PlayModeTestHelpers.WorkJson(jobs, crate),
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, PlayModeTestHelpers.RanchLevelJson(FullLevel, animals),
                PlayModeTestHelpers.AtelierSectionId, PlayModeTestHelpers.AtelierJson(FullLevel, slots.ToArray()));
            Now += AwayDays * (long)PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            yield return DismissSummary();
        }
    }
}
