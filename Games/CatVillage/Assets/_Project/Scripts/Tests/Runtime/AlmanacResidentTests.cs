using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감의 주민 탭을 Game 씬에서 확인한다: 말을 걸었거나 선물한 주민만 이름과 호감도가 드러나고, 좋아하는 선물은 건네서 알아낸 것만 표시가 제 색이 된다.
    /// 만남과 호감도는 "residents" 섹션에서 읽고 (도감이 저장하지 않는다), 알아낸 선물만 "almanac" 섹션의 _gifts 에 남는다. 평범한 선물은 남지 않는다.
    /// 살아 있는 대화와 선물은 06:00 의 마을에서 Mochi 에게만 한다. 다른 주민의 만남은 저장으로 심는다. 전부 [정지] 다.
    /// 칸의 순서는 Mochi 0, Nabi 1, Kkami 2 이고 표시는 아주 좋아하는 것이 앞이다.
    /// </summary>
    public sealed class AlmanacResidentTests : SceneTestBase
    {
        private const string ResidentsSectionId = "residents";
        private const string PumpkinItemId = "Pumpkin";
        private const string CarrotItemId = "Carrot";

        // 칸의 번호와 주민마다의 표시(좋아하는 선물)의 수.
        private const int MochiCell = 0;
        private const int NabiCell = 1;
        private const int KkamiCell = 2;
        private const int ResidentCellCount = 3;
        private const int MochiMarkCount = 10;
        private const int NabiMarkCount = 8;
        private const int KkamiMarkCount = 8;

        // Mochi 의 표시: 0 Pumpkin, 1 Pudding (아주 좋아함), 2 Carrot (좋아함의 첫째), 9 CarrotCake (끝). Nabi 의 Pumpkin 은 2 번이다.
        private const int MochiPumpkinMark = 0;
        private const int MochiPuddingMark = 1;
        private const int MochiCarrotMark = 2;
        private const int MochiCarrotCakeMark = 9;
        private const int NabiPumpkinMark = 2;

        // 주민 셋 + 좋아하는 선물 스물여섯.
        private const int NeighborTotal = 29;
        private const int FavoriteGiftCount = 26;

        // 마을의 첫날 06:00. Mochi 가 집 앞에 나와 있다.
        private const int FirstDay = 1;
        private const int WakeMinute = 360;
        private const int NeverReceivedDay = 0;

        // 가방에 든 수.
        private const int CarriedCount = 2;

        // 호감도 250 점은 2 단계다 (단계마다 100 점, 최대 5).
        private const int LevelTwoPoints = 250;
        private const string LevelTwoDetail = "Friendship 2/5";
        private const string LevelZeroDetail = "Friendship 0/5";

        private const string EmptyGiftsText = "\"_gifts\":[]";
        private const string MochiPumpkinGiftsText = "\"_gifts\":[{\"_residentId\":\"Mochi\",\"_itemId\":\"Pumpkin\"}]";
        private const string RestoreAdjustedPattern = "\\[Almanac\\] RestoreAdjusted";

        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        // Village 의 스폰 Start.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator NewGame_ResidentsAreUnknown()
        {
            yield return LoadHome(true, _homeFloor, null);
            int[] markCounts = { MochiMarkCount, NabiMarkCount, KkamiMarkCount };

            yield return OpenNeighbors();

            Assert.AreEqual(ResidentCellCount, AlmanacWindow.CellCount, "주민의 칸의 수");
            AssertProgress("0/29");
            Assert.AreEqual(0, Almanac.GetProgress(PlayModeTestHelpers.NeighborsTab), "주인이 센 진행");
            Assert.AreEqual(NeighborTotal, Almanac.GetTotal(PlayModeTestHelpers.NeighborsTab), "주인이 센 채울 수");
            for (int cell = 0; cell < ResidentCellCount; cell++)
            {
                AssertCell(cell, PlayModeTestHelpers.UnknownName, false);
                Assert.IsEmpty(AlmanacWindow.GetCellDetail(cell), "모르는 주민의 자세한 줄: " + Text(cell));
                Assert.IsTrue(AlmanacWindow.GetCellSprite(cell) != null, "모르는 주민의 칸에 실루엣의 그림이 없다: " + Text(cell));

                // 표시는 좋아하는 선물의 수만큼 켜져 있고 전부 검은 실루엣이다.
                Assert.AreEqual(markCounts[cell], AlmanacWindow.GetMarkCount(cell), "켜진 표시의 수: " + Text(cell));
                for (int mark = 0; mark < markCounts[cell]; mark++)
                {
                    AssertMark(cell, mark, false);
                }
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Talk_MakesResidentKnown()
        {
            yield return LoadVillage(null);
            Assert.AreEqual(NeverReceivedDay, Residents.GetLastTalkDay(MochiId), "전제: 아직 말을 건 적이 없다");

            yield return TalkToMochi();

            Assert.AreEqual(FirstDay, Residents.GetLastTalkDay(MochiId), "전제: 말을 건 날이 적혔다");
            yield return OpenNeighbors();
            AssertCell(MochiCell, MochiId, true);
            AssertCell(NabiCell, PlayModeTestHelpers.UnknownName, false);
            AssertCell(KkamiCell, PlayModeTestHelpers.UnknownName, false);
            AssertProgress("1/29");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Known_ShowsFriendshipLevel()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                ResidentsSectionId,
                PlayModeTestHelpers.ResidentsJson(
                    PlayModeTestHelpers.ResidentJson(MochiId, LevelTwoPoints, FirstDay, NeverReceivedDay)));

            yield return OpenNeighbors();

            AssertCell(MochiCell, MochiId, true);
            Assert.AreEqual(LevelTwoDetail, AlmanacWindow.GetCellDetail(MochiCell), "만난 주민의 자세한 줄");
            Assert.IsEmpty(AlmanacWindow.GetCellDetail(NabiCell), "모르는 주민의 자세한 줄");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator RestoredTalk_IsKnownWithoutAlmanacSection()
        {
            // 도감이 생기기 전의 저장: 만남은 주민의 섹션에만 있다. 말을 걸었든 선물을 했든 만난 것이다.
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                ResidentsSectionId,
                PlayModeTestHelpers.ResidentsJson(
                    PlayModeTestHelpers.ResidentJson(MochiId, 0, FirstDay, NeverReceivedDay),
                    PlayModeTestHelpers.ResidentJson(NabiId, 0, NeverReceivedDay, FirstDay),
                    PlayModeTestHelpers.ResidentJson(KkamiId, 0, NeverReceivedDay, NeverReceivedDay)));

            yield return OpenNeighbors();

            AssertCell(MochiCell, MochiId, true);
            AssertCell(NabiCell, NabiId, true);
            AssertCell(KkamiCell, PlayModeTestHelpers.UnknownName, false);
            AssertProgress("2/29");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator LovedGift_RevealsMark()
        {
            yield return LoadVillage(GiftBag(PumpkinItemId));
            Assert.IsFalse(Almanac.IsGiftKnown(MochiId, PumpkinItemId), "전제: 아직 알아내지 않았다");

            yield return GiveToMochi(PumpkinItemId);

            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, PumpkinItemId), "아주 좋아하는 선물을 건넸는데 알아내지 못했다");
            yield return OpenNeighbors();
            AssertCell(MochiCell, MochiId, true);
            AssertMark(MochiCell, MochiPumpkinMark, true);
            Assert.AreSame(
                FindItem(PumpkinItemId).Icon, AlmanacWindow.GetMarkSprite(MochiCell, MochiPumpkinMark), "알아낸 표시의 그림");
            AssertMark(MochiCell, MochiPuddingMark, false);

            // 만남 하나와 선물 하나.
            AssertProgress("2/29");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator LikedGift_RevealsMark()
        {
            yield return LoadVillage(GiftBag(CarrotItemId));

            yield return GiveToMochi(CarrotItemId);

            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, CarrotItemId), "좋아하는 선물을 건넸는데 알아내지 못했다");
            yield return OpenNeighbors();
            AssertMark(MochiCell, MochiCarrotMark, true);
            Assert.AreSame(
                FindItem(CarrotItemId).Icon, AlmanacWindow.GetMarkSprite(MochiCell, MochiCarrotMark), "알아낸 표시의 그림");
            AssertMark(MochiCell, MochiPumpkinMark, false);
            AssertProgress("2/29");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator NeutralGift_RevealsNothing()
        {
            yield return LoadVillage(GiftBag(PlayModeTestHelpers.MinnowItemId));

            yield return GiveToMochi(PlayModeTestHelpers.MinnowItemId);

            // 선물은 건네졌다 (가방에서 하나 빠졌다). 평범한 선물은 칸을 채우지 않는다.
            Assert.AreEqual(CarriedCount - 1, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: 선물이 건네졌다");
            Assert.AreEqual(FirstDay, Residents.GetLastGiftDay(MochiId), "전제: 선물을 받은 날이 적혔다");
            Assert.IsFalse(Almanac.IsGiftKnown(MochiId, PlayModeTestHelpers.MinnowItemId), "평범한 선물이 기록됐다");
            Assert.AreEqual(1, Almanac.GetProgress(PlayModeTestHelpers.NeighborsTab), "진행은 만남 하나뿐이어야 한다");

            Saver.SaveNow();
            StringAssert.Contains(EmptyGiftsText, ReadAlmanac(), "평범한 선물이 저장됐다");
        }

        [UnityTest]
        public IEnumerator Gift_IsPerResident()
        {
            yield return LoadVillage(GiftBag(PumpkinItemId));

            yield return GiveToMochi(PumpkinItemId);

            // Pumpkin 은 Nabi 도 좋아하지만, 알아낸 것은 건넨 주민의 것뿐이다.
            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, PumpkinItemId), "전제: Mochi 의 것은 알아냈다");
            Assert.IsFalse(Almanac.IsGiftKnown(NabiId, PumpkinItemId), "다른 주민의 같은 선물까지 알아냈다");
            yield return OpenNeighbors();
            Assert.AreSame(
                FindItem(PumpkinItemId).Icon, AlmanacWindow.GetMarkSprite(NabiCell, NabiPumpkinMark), "전제: Nabi 의 그 표시가 Pumpkin 이다");
            AssertMark(NabiCell, NabiPumpkinMark, false);
            AssertCell(NabiCell, PlayModeTestHelpers.UnknownName, false);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator SecondGiftSameDay_IsNotGivenAndNotRevealed()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCount));
            yield return LoadVillage(bag);
            yield return GiveToMochi(PumpkinItemId);
            Assert.AreEqual(CarriedCount - 1, Bag.CountOf(PumpkinItemId), "전제: 첫 선물이 건네졌다");

            // 같은 날의 둘째는 선물이 아니라 평소의 대화다 (주기 버튼이 없다).
            SelectItem(CarrotItemId);
            RequestTalk(MochiId);
            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "그날 이미 받았는데 주기 버튼이 보인다");
            yield return CloseDialogue();

            Assert.AreEqual(CarriedCount, Bag.CountOf(CarrotItemId), "하루에 두 번째 선물이 건네졌다");
            Assert.IsFalse(Almanac.IsGiftKnown(MochiId, CarrotItemId), "건네지 않은 선물이 기록됐다");
            Assert.AreEqual(2, Almanac.GetProgress(PlayModeTestHelpers.NeighborsTab), "진행은 만남 하나와 첫 선물 하나여야 한다");
        }

        [UnityTest]
        public IEnumerator Marks_Order_IsLovedThenLiked()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.FullAlmanacJson(),
                ResidentsSectionId,
                AllMetJson());
            int[] markCounts = { MochiMarkCount, NabiMarkCount, KkamiMarkCount };

            yield return OpenNeighbors();

            AssertMarkSprite(MochiCell, MochiPumpkinMark, PumpkinItemId);
            AssertMarkSprite(MochiCell, MochiPuddingMark, PlayModeTestHelpers.PuddingItemId);
            AssertMarkSprite(MochiCell, MochiCarrotMark, CarrotItemId);
            AssertMarkSprite(MochiCell, MochiCarrotCakeMark, PlayModeTestHelpers.CarrotCakeItemId);
            for (int cell = 0; cell < ResidentCellCount; cell++)
            {
                Assert.AreEqual(markCounts[cell], AlmanacWindow.GetMarkCount(cell), "켜진 표시의 수: " + Text(cell));
                for (int mark = 0; mark < markCounts[cell]; mark++)
                {
                    AssertMark(cell, mark, true);
                }
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Gifts_SaveAndRelaunch()
        {
            yield return LoadVillage(GiftBag(PumpkinItemId));
            yield return GiveToMochi(PumpkinItemId);

            Saver.SaveNow();

            StringAssert.Contains(MochiPumpkinGiftsText, ReadAlmanac(), "알아낸 선물이 저장되지 않았다");
            yield return Relaunch(SceneNames.Game);
            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, PumpkinItemId), "다시 켠 뒤에 알아낸 선물을 모른다");
            yield return OpenNeighbors();
            AssertCell(MochiCell, MochiId, true);
            AssertMark(MochiCell, MochiPumpkinMark, true);
            AssertProgress("2/29");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Restore_NeutralPair_IsSkipped()
        {
            // 평범한 선물의 쌍은 칸이 없다. 건너뛰고 알린다. 그 뒤의 멀쩡한 쌍은 살아 있다.
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern));
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(
                    null,
                    PlayModeTestHelpers.AlmanacGiftJson(MochiId, PlayModeTestHelpers.MinnowItemId),
                    PlayModeTestHelpers.AlmanacGiftJson(MochiId, PumpkinItemId)));

            Assert.IsFalse(Almanac.IsGiftKnown(MochiId, PlayModeTestHelpers.MinnowItemId), "칸이 없는 쌍이 기록됐다");
            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, PumpkinItemId), "건너뛴 줄의 뒤의 쌍이 없다");

            // 건너뛴 쌍은 다시 저장하지 않는다.
            Saver.SaveNow();
            StringAssert.Contains(MochiPumpkinGiftsText, ReadAlmanac(), "남은 쌍만 저장돼야 한다");
        }

        [UnityTest]
        public IEnumerator Complete_NeedsAllResidentsAndGifts()
        {
            string[] allGifts = PlayModeTestHelpers.AllFavoriteGiftJsons();
            Assert.AreEqual(FavoriteGiftCount, allGifts.Length, "전제: 좋아하는 선물의 쌍의 수");
            var allButLast = new List<string>(allGifts);
            allButLast.RemoveAt(allButLast.Count - 1);

            // 셋을 다 만났어도 선물 하나가 빠지면 다 찬 것이 아니다.
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(null, allButLast.ToArray()),
                ResidentsSectionId,
                AllMetJson());
            yield return OpenNeighbors();
            AssertProgress("28/29");
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.NeighborsTab), "선물 하나가 빠졌는데 다 찼다");
            AssertMark(KkamiCell, KkamiMarkCount - 1, false);
            yield return CloseAlmanac();

            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(null, allGifts),
                ResidentsSectionId,
                AllMetJson());
            yield return OpenNeighbors();
            AssertProgress("29/29");
            Assert.IsTrue(Almanac.IsComplete(PlayModeTestHelpers.NeighborsTab), "전부 채웠는데 다 차지 않았다");
            AssertMark(KkamiCell, KkamiMarkCount - 1, true);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Gift_ExistingPointsAndDay_AreUnchanged()
        {
            yield return LoadVillage(GiftBag(PumpkinItemId));

            yield return GiveToMochi(PumpkinItemId);

            // 도감이 듣는다고 선물의 결과가 달라지지 않는다: 점수, 받은 날, 가방. 선물은 대화 창에서 건네므로 그날의 대화가 앞선다 (M10c R1).
            Assert.AreEqual(
                PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.LovedGiftPoints, Residents.GetPoints(MochiId), "대화와 선물의 점수");
            Assert.AreEqual(FirstDay, Residents.GetLastGiftDay(MochiId), "선물을 받은 날");
            Assert.AreEqual(FirstDay, Residents.GetLastTalkDay(MochiId), "선물에 앞선 대화의 날");
            Assert.AreEqual(CarriedCount - 1, Bag.CountOf(PumpkinItemId), "선물은 하나만 빠진다");
            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, PumpkinItemId), "전제: 도감이 그 선물을 들었다");
        }

        [UnityTest]
        public IEnumerator GiftsWithoutResidentsSection_KeepResidentKnown()
        {
            // 주민의 섹션을 잃어도, 선물을 알아낸 주민이 모르는 주민으로 돌아가지 않는다 (이름은 ??? 인데 표시만 드러난 칸이 없다).
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(null, PlayModeTestHelpers.AlmanacGiftJson(MochiId, PumpkinItemId)));
            Assert.AreEqual(NeverReceivedDay, Residents.GetLastTalkDay(MochiId), "전제: 말을 건 날이 없다");
            Assert.AreEqual(NeverReceivedDay, Residents.GetLastGiftDay(MochiId), "전제: 선물을 받은 날이 없다");

            yield return OpenNeighbors();

            AssertCell(MochiCell, MochiId, true);
            Assert.AreEqual(LevelZeroDetail, AlmanacWindow.GetCellDetail(MochiCell), "주민의 자세한 줄");
            AssertMark(MochiCell, MochiPumpkinMark, true);
            AssertProgress("2/29");
            AssertCell(NabiCell, PlayModeTestHelpers.UnknownName, false);
            yield return CloseAlmanac();
        }

        // 첫날 06:00 의 마을에서 시작한다 (Mochi 가 집 앞에 보인다). inventoryJson 이 null 이면 진짜 시작 가방이다.
        private IEnumerator LoadVillage(string inventoryJson)
        {
            yield return LoadWild(
                true, PlayModeTestHelpers.VillageRegionId, _villageStart, FirstDay, WakeMinute, inventoryJson);
            Assert.IsTrue(IsResidentVisible(MochiId), "전제: 06:00 의 마을에 Mochi 가 보인다");
        }

        // 시작 물품 뒤에 그 아이템을 든 가방.
        private static string GiftBag(string itemId)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, CarriedCount));
        }

        // 셋을 다 만난 "residents" 섹션 (말을 건 날이 첫날, 0 점).
        private static string AllMetJson()
        {
            return PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, 0, FirstDay, NeverReceivedDay),
                PlayModeTestHelpers.ResidentJson(NabiId, 0, FirstDay, NeverReceivedDay),
                PlayModeTestHelpers.ResidentJson(KkamiId, 0, FirstDay, NeverReceivedDay));
        }

        // 지금 고른 것으로 Mochi 에게 말을 걸고 대사 창을 닫는다. 대사 창이 뜨지 않으면 실패한다 (요청이 닿지 않았다).
        private IEnumerator TalkToMochi()
        {
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "Mochi 에게 건 말이 닿지 않았다 (대사 창이 뜨지 않았다)");
            yield return CloseDialogue();
        }

        // 그 아이템을 골라 Mochi 에게 말을 걸고 대사 창의 "주기" 를 눌러 건넨 뒤 창을 닫는다 (M10c R1). 가방에서 하나 빠졌는지 단언한다 (선물이 됐다).
        private IEnumerator GiveToMochi(string itemId)
        {
            int before = Bag.CountOf(itemId);
            SelectItem(itemId);
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "Mochi 에게 건 말이 닿지 않았다 (대사 창이 뜨지 않았다)");
            yield return GiveInDialogue();
            yield return CloseDialogue();
            Assert.AreEqual(before - 1, Bag.CountOf(itemId), "선물이 건네지지 않았다: " + itemId);
        }

        // 도감 창을 열고 주민 탭을 누른다.
        private IEnumerator OpenNeighbors()
        {
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.NeighborsTab);
            Assert.AreEqual(PlayModeTestHelpers.NeighborsTab, AlmanacWindow.SelectedTab, "주민 탭으로 넘어가지 않았다");
        }

        // 그 표시의 "아는가"와 색을 함께 단언한다: 아는 것은 흰색(제 색), 모르는 것은 검정이고 알파가 1 이다 (실루엣).
        private void AssertMark(int cell, int mark, bool isKnown)
        {
            string where = "칸 " + Text(cell) + " 의 표시 " + Text(mark);
            Assert.AreEqual(isKnown, AlmanacWindow.IsMarkKnown(cell, mark), where + " 을 아는가");
            Assert.IsTrue(AlmanacWindow.GetMarkSprite(cell, mark) != null, where + " 에 그림이 없다");
            Color color = AlmanacWindow.GetMarkColor(cell, mark);
            if (isKnown)
            {
                Assert.AreEqual(Color.white, color, where + " 의 그림은 제 색이어야 한다");
            }
            else
            {
                Assert.AreEqual(new Color(0f, 0f, 0f, 1f), color, where + " 의 그림은 검은 실루엣이어야 한다");
                Assert.AreEqual(1f, color.a, where + " 의 실루엣은 알파가 1 이어야 한다");
            }
        }

        private void AssertMarkSprite(int cell, int mark, string itemId)
        {
            Assert.AreSame(
                FindItem(itemId).Icon,
                AlmanacWindow.GetMarkSprite(cell, mark),
                "칸 " + Text(cell) + " 의 표시 " + Text(mark) + " 의 그림: " + itemId);
        }

        // 도감의 물건의 칸에서 그 id 의 아이템을 찾는다 (좋아하는 선물은 전부 물건의 칸에 있다).
        private ItemDefinition FindItem(string itemId)
        {
            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                AlmanacCategory category = AlmanacData.GetCategory(tab);
                for (int cell = 0; cell < category.ItemCount; cell++)
                {
                    if (category.GetItem(cell).Id == itemId)
                    {
                        return category.GetItem(cell);
                    }
                }
            }

            Assert.Fail("도감의 물건의 칸에 없다: " + itemId);
            return null;
        }

        private string ReadAlmanac()
        {
            string json = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId);
            Assert.IsNotNull(json, "저장에 도감의 섹션이 없다");
            return json;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
