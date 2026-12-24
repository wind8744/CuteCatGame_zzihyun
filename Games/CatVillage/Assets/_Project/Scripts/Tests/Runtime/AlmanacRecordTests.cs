using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감이 무엇을 언제 기록하는지를 Game 씬에서 확인한다: 가방에 들어온 물건(얻는 길이 무엇이든)과, 켤 때 가방·집·출하 상자에 있던 것.
    /// 기록은 줄지 않는다 (쓰거나 팔아도 남는다). 도구와 씨앗은 칸이 없어 기록되지 않는다. 받는 상자의 것은 가방으로 꺼낼 때 기록된다.
    /// 살아 있는 동안 처음 기록될 때만 발견이 한 번 나간다. 기록은 저장을 부르지 않는다.
    /// "기록됐다"는 주인의 답(IsItemKnown)과 창의 칸(이름, 색, 진행)을 함께 본다. 전부 [정지] 다.
    /// </summary>
    public sealed class AlmanacRecordTests : SceneTestBase
    {
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string SaveSectionIdPrefix = "\"_id\":\"";

        // 새 게임의 가방 (M11 S7: 괭이와 물뿌리개가 없다): 칸 0~1 씨앗, 2 부터 받은 칸, 끝 칸에 낚싯대.
        private const int FirstExtraSlot = 2;

        // StarterBagJson 으로 심은 가방에서 더 넣은 것이 놓이는 칸 (빈 칸 둘과 씨앗 둘의 뒤. 괭이와 물뿌리개가 있던 저장을 읽은 모양이다).
        private const int SeededExtraSlot = 4;

        // 도감의 칸의 번호 (탭 안의 순서).
        private const int CarrotCell = 1;
        private const int MinnowCell = 0;
        private const int TroutCell = 3;
        private const int FishSkewerCell = 0;
        private const int ChairCell = 0;
        private const int TableCell = 1;
        private const int PumpkinLampCell = 6;

        // 물건 칸의 합: 6 + 5 + 6 + 2 + 6 + 8.
        private const int ItemCellTotal = 38;

        // 가게의 첫 줄(Catnip 씨앗), 가구 가게의 첫 줄(Chair), 작업대의 PumpkinLamp 줄, 부엌의 FishSkewer 줄.
        private const int CatnipSeedsRow = 0;
        private const int ChairShopRow = 0;
        private const int PumpkinLampRecipe = 2;
        private const int FishSkewerRecipe = 0;
        private const int PumpkinNeeded = 2;
        private const int AcornNeeded = 3;
        private const int MinnowNeeded = 3;

        private const int SomeCoins = 500;
        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;

        // 받는 상자를 심는 날과 상자에 든 달걀.
        private const int ThirdDay = 3;
        private const int EggsInCrate = 3;

        // M9b 까지의 저장에 든 섹션 (도감이 없다).
        private const int OldSectionCount = 14;

        // 집의 열린 바닥(고양이의 시작 칸), 가구를 놓는 칸, 넓힌 집에만 있는 바닥, 일꾼 게시판의 앞.
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);
        private readonly Vector2Int _pieceCell = new Vector2Int(5, 3);
        private readonly Vector2Int _expandedOnlyCell = new Vector2Int(10, 3);
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        private readonly List<string> _discovered = new List<string>();

        // 할당을 재는 델리게이트가 읽는 값. 재기 전에 채운다.
        private EventBus _bus;
        private HotbarSlotChanged _knownSlot;
        private HotbarSlotChanged _untrackedSlot;

        [UnityTest]
        public IEnumerator NewGame_NothingIsKnown()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            int cells = 0;

            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                yield return ClickAlmanacTab(tab);
                int total = PlayModeTestHelpers.AlmanacTabItemIds(tab).Length;
                Assert.AreEqual(total, AlmanacWindow.CellCount, "탭의 칸의 수: " + Text(tab));
                for (int cell = 0; cell < total; cell++)
                {
                    AssertCell(cell, PlayModeTestHelpers.UnknownName, false);
                    cells++;
                }

                AssertProgress("0/" + Text(total));
            }

            Assert.AreEqual(ItemCellTotal, cells, "본 칸의 합");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator StarterTools_AndSeeds_AreNotRecorded()
        {
            yield return LoadHome(true, _homeFloor, null);

            // 처음 가방의 도구와 씨앗은 도감에 칸이 없다.
            int held = 0;
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                if (Bag.GetCount(i) > 0)
                {
                    held++;
                    Assert.IsFalse(Almanac.IsItemKnown(Bag.GetItemId(i)), "칸이 없는 것이 기록됐다: " + Bag.GetItemId(i));
                }
            }

            // M11 S6: 처음 가방의 칸 수(도구 셋)를 세지 않는다. 든 것이 있다는 것과, 도구(낚싯대)와 씨앗이 없다는 것을 본다.
            Assert.Greater(held, 0, "전제: 처음 가방에 든 것이 있다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.RodItemId), "전제: 처음 가방에 낚싯대가 있다");
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.RodItemId), "낚싯대가 기록됐다");
            Assert.IsFalse(Almanac.IsItemKnown(CatnipSeedsItemId), "씨앗이 기록됐다");

            Saver.SaveNow();
            Assert.AreEqual(
                PlayModeTestHelpers.EmptyAlmanacJson,
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "아무것도 얻지 않았는데 도감의 저장이 비어 있지 않다");
        }

        [UnityTest]
        public IEnumerator RestoredBag_IsRecordedAtStart()
        {
            yield return LoadHome(
                true, _homeFloor, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 2)));

            // 켤 때 가방에 있던 것은 이미 얻은 것이다.
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "켤 때 가방에 있던 Carrot 이 기록되지 않았다");

            yield return OpenAlmanac();
            AssertCell(CarrotCell, CarrotItemId, true);
            AssertProgress("1/6");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator BagAdd_RecordsItem()
        {
            yield return LoadHome(true, _homeFloor, null);
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "전제: Minnow 를 모른다");

            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);

            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "가방에 들어온 Minnow 가 기록되지 않았다");
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);
            AssertCell(MinnowCell, PlayModeTestHelpers.MinnowItemId, true);
            AssertProgress("1/5");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator ShopBuy_RecordsNothingForSeeds()
        {
            yield return LoadHome(true, _homeFloor, null, "economy", PlayModeTestHelpers.EconomyJson(SomeCoins));
            int seedsBefore = Bag.CountOf(CatnipSeedsItemId);

            yield return OpenShop();
            ClickBuy(CatnipSeedsRow);
            yield return CloseShop();

            // 씨앗은 가방에 들어왔지만 도감에 칸이 없다.
            Assert.AreEqual(seedsBefore + 1, Bag.CountOf(CatnipSeedsItemId), "전제: 씨앗을 하나 샀다");
            Assert.IsFalse(Almanac.IsItemKnown(CatnipSeedsItemId), "산 씨앗이 기록됐다");
            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                Assert.AreEqual(0, Almanac.GetProgress(tab), "씨앗을 샀는데 진행이 늘었다: " + Text(tab));
            }

            Saver.SaveNow();
            Assert.AreEqual(
                PlayModeTestHelpers.EmptyAlmanacJson,
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "씨앗을 샀는데 도감의 저장이 비어 있지 않다");
        }

        [UnityTest]
        public IEnumerator FurnitureBuy_RecordsFurniture()
        {
            yield return LoadHome(true, _homeFloor, null, "economy", PlayModeTestHelpers.EconomyJson(SomeCoins));

            Assert.IsTrue(Decor.Buy(ChairShopRow), "의자를 사지 못했다");

            Assert.AreEqual(SomeCoins - PlayModeTestHelpers.ChairPrice, Economy.Coins, "전제: 의자의 값을 냈다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.ChairItemId), "산 의자가 기록되지 않았다");
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FurnitureTab);
            AssertCell(ChairCell, PlayModeTestHelpers.ChairItemId, true);
            AssertProgress("1/8");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Craft_RecordsResult()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PumpkinItemId, PumpkinNeeded),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.AcornItemId, AcornNeeded)));
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.PumpkinLampItemId), "전제: 호박 등을 모른다");

            Assert.IsTrue(Decor.Craft(PumpkinLampRecipe), "호박 등을 만들지 못했다");

            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.PumpkinLampItemId), "만든 호박 등이 기록되지 않았다");

            // 재료는 다 썼어도 켤 때 가방에 있었다.
            Assert.AreEqual(0, Bag.CountOf(PumpkinItemId), "전제: 재료를 다 썼다");
            Assert.IsTrue(Almanac.IsItemKnown(PumpkinItemId), "재료였던 Pumpkin 의 기록이 없다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.AcornItemId), "재료였던 Acorn 의 기록이 없다");

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FurnitureTab);
            AssertCell(PumpkinLampCell, "Pumpkin Lamp", true);
            AssertProgress("1/8");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Cook_RecordsDish()
        {
            yield return LoadKitchen(
                true,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowNeeded)));
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.FishSkewerItemId), "전제: 꼬치를 모른다");

            yield return OpenKitchen();
            RequestCook(FishSkewerRecipe);
            yield return CloseKitchen();

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "전제: 꼬치를 만들었다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.FishSkewerItemId), "만든 요리가 기록되지 않았다");
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.DishesTab);
            AssertCell(FishSkewerCell, "Fish Skewer", true);
            AssertProgress("1/8");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Consume_KeepsRecord()
        {
            yield return LoadHome(
                true, _homeFloor, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)));
            Assert.AreEqual(CarrotItemId, Bag.GetItemId(SeededExtraSlot), "전제: Carrot 은 4번 칸에 있다");

            Assert.IsTrue(Bag.TryRemoveAt(SeededExtraSlot, 1), "Carrot 을 빼지 못했다");

            // 가진 것이 없어도 기록은 남는다.
            Assert.AreEqual(0, Bag.CountOf(CarrotItemId), "전제: Carrot 이 가방에 없다");
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "가방에서 빠지자 기록이 사라졌다");
            yield return OpenAlmanac();
            AssertCell(CarrotCell, CarrotItemId, true);
            AssertProgress("1/6");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Ship_KeepsRecord()
        {
            // 의뢰를 모르는 사람이다. 알면 상자가 당근을 남긴다 (결정 201).
            yield return LoadHome(
                true, _homeFloor, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)),
                "guide", PlayModeTestHelpers.GuideOffJson());

            RequestShip();
            Assert.AreEqual(0, Bag.CountOf(CarrotItemId), "전제: Carrot 이 가방에서 빠졌다");
            Assert.AreEqual(1, Economy.CountShipped(CarrotItemId), "전제: Carrot 이 출하 상자에 들었다");
            yield return SleepToSummary();
            yield return DismissSummary();

            // 팔려서 가방에도 상자에도 없다.
            Assert.AreEqual(0, Economy.CountShipped(CarrotItemId), "전제: 출하한 Carrot 이 팔렸다");
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "팔리자 기록이 사라졌다");
            Saver.SaveNow();
            StringAssert.Contains(
                "\"" + CarrotItemId + "\"",
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "팔린 것의 기록이 저장에 없다");
        }

        [UnityTest]
        public IEnumerator Sweep_RecordsPlacedFurniture()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    ExpandedLevel,
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.TableItemId, _pieceCell.x, _pieceCell.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _expandedOnlyCell.x, _expandedOnlyCell.y)));

            // 전제: 의자의 칸은 넓힌 집에만 있는 바닥이다. 처음 집의 바닥만 훑으면 놓친다.
            Assert.IsFalse(IsFloor(BaseLevel, _expandedOnlyCell), "전제: 처음 집의 바닥에 그 칸이 없다");
            Assert.IsTrue(IsFloor(ExpandedLevel, _expandedOnlyCell), "전제: 넓힌 집의 바닥에 그 칸이 있다");
            AssertPiece(_pieceCell, PlayModeTestHelpers.TableItemId);
            AssertPiece(_expandedOnlyCell, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TableItemId), "전제: 가방에 탁자가 없다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "전제: 가방에 의자가 없다");

            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.TableItemId), "집에 놓인 탁자가 기록되지 않았다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.ChairItemId), "넓힌 방에 놓인 의자가 기록되지 않았다");
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FurnitureTab);
            AssertCell(ChairCell, PlayModeTestHelpers.ChairItemId, true);
            AssertCell(TableCell, PlayModeTestHelpers.TableItemId, true);
            AssertProgress("2/8");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Sweep_RecordsShippingBin()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                "economy",
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.TroutItemId, 1)));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TroutItemId), "전제: 가방에 Trout 가 없다");
            Assert.AreEqual(1, Economy.CountShipped(PlayModeTestHelpers.TroutItemId), "전제: 출하 상자에 Trout 가 있다");

            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.TroutItemId), "출하 상자에 든 Trout 가 기록되지 않았다");
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);
            AssertCell(TroutCell, PlayModeTestHelpers.TroutItemId, true);
            AssertProgress("1/5");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Sweep_WithoutSection_KeepsOldSaveWorking()
        {
            // 게임이 쓴 저장에서 도감의 섹션만 뺀다. 그것이 도감이 생기기 전의 저장의 모양이다.
            yield return LoadHome(
                true, _homeFloor, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)));
            // M11 S6: Minnow 가 드는 칸을 상수(도구 둘·씨앗 둘·Carrot 의 뒤)로 두지 않고 가장 낮은 빈 칸으로 찾는다.
            int minnowSlot = LowestEmptySlot();
            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            Assert.AreEqual(PlayModeTestHelpers.MinnowItemId, Bag.GetItemId(minnowSlot), "전제: Minnow 는 가장 낮은 빈 칸에 들었다");
            Assert.IsTrue(Bag.TryRemoveAt(minnowSlot, 1), "전제: Minnow 를 다시 뺐다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "전제: 이 실행의 도감은 Minnow 를 안다");
            Saver.SaveNow();

            string[] oldSectionIds =
            {
                "clock", "world", "farm", "inventory", "economy", "residents", "fishing", "forage", "quest", "ranch", "cooking",
                PlayModeTestHelpers.WorkSectionId, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.PetsSectionId,
            };
            Assert.AreEqual(OldSectionCount, oldSectionIds.Length);
            var sections = new List<string>();
            foreach (string sectionId in oldSectionIds)
            {
                string json = PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
                Assert.IsNotNull(json, "전제: 저장에 섹션이 있다: " + sectionId);
                sections.Add(sectionId);
                sections.Add(json);
            }

            // 지우고 새로 쓴다. 남아 있는 파일 위에 쓰면 주인이 없는 도감의 섹션이 그대로 실려 간다.
            Directory.Delete(SaveDirectory, true);
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());
            string text = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            Assert.AreEqual(OldSectionCount, CountOf(text, SaveSectionIdPrefix), "전제: 심은 저장의 섹션은 열넷이다");
            StringAssert.DoesNotContain(
                SaveSectionIdPrefix + PlayModeTestHelpers.AlmanacSectionId, text, "전제: 심은 저장에 도감의 섹션이 없다");

            // 오류나 예외 로그가 나면 테스트 러너가 실패로 만든다.
            yield return Relaunch(SceneNames.Game);

            // 가진 것만 안다. 섹션이 없으니 가방에 없는 Minnow 는 모른다.
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "옛 저장의 가방에 든 Carrot 이 기록되지 않았다");
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "섹션이 없는데 가방에 없는 것을 안다");
            yield return OpenAlmanac();
            AssertCell(CarrotCell, CarrotItemId, true);
            AssertProgress("1/6");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator WorkCrate_IsNotRecordedUntilTaken()
        {
            string work = PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0) },
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, EggsInCrate));
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, null, null, work);
            Assert.AreEqual(EggsInCrate, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "전제: 받는 상자에 Egg 가 있다");

            // 상자의 것은 아직 얻은 것이 아니다.
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.EggItemId), "받는 상자에 든 것이 꺼내기 전에 기록됐다");

            yield return OpenWorkBoard();
            RequestTake();
            yield return CloseWorkBoard();

            Assert.AreEqual(EggsInCrate, Bag.CountOf(PlayModeTestHelpers.EggItemId), "전제: 상자의 Egg 가 가방에 들어왔다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.EggItemId), "상자에서 꺼낸 Egg 가 기록되지 않았다");
        }

        [UnityTest]
        public IEnumerator SlotChanged_KnownItem_DoesNotAllocate()
        {
            yield return LoadHome(
                true, _homeFloor, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)));
            Assert.AreEqual(CarrotItemId, Bag.GetItemId(SeededExtraSlot), "전제: Carrot 은 4번 칸에 있다");
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "전제: Carrot 은 켤 때 기록됐다");
            // M11 S6: 도감에 칸이 없는 칸은 호미의 칸 0 대신 끝 칸의 낚싯대다.
            Assert.IsFalse(Almanac.IsItemKnown(Bag.GetItemId(PlayModeTestHelpers.RodSlot)), "전제: 끝 칸의 도구는 도감에 칸이 없다");

            // 핫바에 이미 보이는 값 그대로 낸다. 같은 이벤트를 듣는 핫바가 글자를 다시 만들지 않는다.
            _bus = Services.Get<EventBus>();
            _knownSlot = new HotbarSlotChanged(SeededExtraSlot, Bag.GetItemId(SeededExtraSlot), Bag.GetCount(SeededExtraSlot));
            _untrackedSlot = new HotbarSlotChanged(PlayModeTestHelpers.RodSlot, Bag.GetItemId(PlayModeTestHelpers.RodSlot), Bag.GetCount(PlayModeTestHelpers.RodSlot));

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 곧바로 잰다.
            TestDelegate known = PublishKnownSlot;
            known();
            Assert.That(known, Is.Not.AllocatingGCMemory());

            TestDelegate untracked = PublishUntrackedSlot;
            untracked();
            Assert.That(untracked, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(Bag.GetItemId(PlayModeTestHelpers.RodSlot), Hotbar.GetItemId(PlayModeTestHelpers.RodSlot), "핫바의 끝 칸이 가방과 어긋났다");
            Assert.AreEqual(Bag.GetItemId(SeededExtraSlot), Hotbar.GetItemId(SeededExtraSlot), "핫바의 4번 칸이 가방과 어긋났다");
        }

        [UnityTest]
        public IEnumerator Record_PublishesDiscoveryExactlyOncePerItem()
        {
            yield return LoadHome(true, _homeFloor, null);
            Saver.SaveNow();
            string savedBefore = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId);
            Assert.AreEqual(PlayModeTestHelpers.EmptyAlmanacJson, savedBefore, "전제: 처음의 저장은 비어 있다");
            EventBus bus = Services.Get<EventBus>();
            _discovered.Clear();
            bus.Subscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            try
            {
                Assert.IsEmpty(_discovered, "켠 직후에 발견이 왔다");

                AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
                CollectionAssert.AreEqual(new[] { PlayModeTestHelpers.MinnowItemId }, _discovered, "처음 얻은 Minnow 의 발견");

                // 더 얻어도, 다 쓰고 다시 얻어도 한 번뿐이다.
                AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
                Assert.AreEqual(PlayModeTestHelpers.MinnowItemId, Bag.GetItemId(FirstExtraSlot), "전제: Minnow 는 2번 칸에 있다");
                Assert.IsTrue(Bag.TryRemoveAt(FirstExtraSlot, Bag.GetCount(FirstExtraSlot)), "Minnow 를 빼지 못했다");
                Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: Minnow 를 전부 뺐다");
                AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
                CollectionAssert.AreEqual(new[] { PlayModeTestHelpers.MinnowItemId }, _discovered, "다시 얻은 Minnow 가 또 발견됐다");

                // 칸이 없는 것은 발견이 아니다.
                bus.Publish(new HotbarSlotChanged(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, 1));
                CollectionAssert.AreEqual(new[] { PlayModeTestHelpers.MinnowItemId }, _discovered, "도구가 발견됐다");

                AddToBag(PlayModeTestHelpers.CarpItemId, 1);
                CollectionAssert.AreEqual(
                    new[] { PlayModeTestHelpers.MinnowItemId, PlayModeTestHelpers.CarpItemId }, _discovered, "처음 얻은 Carp 의 발견");
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            }

            // 기록이 저장을 부르지 않는다.
            Assert.AreEqual(
                savedBefore,
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "기록하는 사이에 저장이 바뀌었다");
        }

        private void OnAlmanacItemDiscovered(AlmanacItemDiscovered message)
        {
            _discovered.Add(message.ItemId);
        }

        private void PublishKnownSlot()
        {
            _bus.Publish(_knownSlot);
        }

        private void PublishUntrackedSlot()
        {
            _bus.Publish(_untrackedSlot);
        }

        // 그 아이템을 가방에 넣는다 (얻는 길이 무엇이든 가방은 이 메서드로 받는다). 들어가지 않으면 실패한다.
        private void AddToBag(string itemId, int count)
        {
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(itemId, out ItemDefinition item), "카탈로그에 아이템이 없다: " + itemId);
            Assert.IsTrue(Bag.TryAdd(item, count), "가방에 넣지 못했다: " + itemId);
        }

        private bool IsFloor(int level, Vector2Int cell)
        {
            for (int i = 0; i < DecorData.GetFloorCellCount(level); i++)
            {
                if (DecorData.GetFloorCell(level, i) == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountOf(string text, string word)
        {
            int count = 0;
            int index = text.IndexOf(word, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = text.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return count;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
