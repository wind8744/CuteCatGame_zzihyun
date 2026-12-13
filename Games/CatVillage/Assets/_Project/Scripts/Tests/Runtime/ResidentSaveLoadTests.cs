using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 세이브 섹션 "residents" 가 디스크를 거쳐 돌아오는지 Game 씬에서 확인한다: 골든 문자열, 섹션이 없는 옛 저장,
    /// 모르는 주민과 벗어난 값, 그리고 "하루 한 번"이 저장과 날짜 넘김(잠, 자리 비움)을 넘어 이어지는지. 전부 [정지] 다.
    /// </summary>
    public sealed class ResidentSaveLoadTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string StartSpawnId = "Start";
        private const string ResidentsSectionId = "residents";
        private const string PumpkinItemId = "Pumpkin";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";

        // 씬에 없는 주민의 id.
        private const string UnknownResidentId = "Ghost";

        // 읽을 수 없는 원본을 옮겨 둔 파일의 접미사 (뒤에 저장 시각이 붙는다).
        private const string CorruptSuffix = ".corrupt-";

        // 명세 4.2절의 글자 그대로다. 고치지 않는다.
        private const string GoldenV1Residents = "{\"_residents\":[{\"_id\":\"Mochi\",\"_points\":130,\"_lastTalkDay\":4,\"_lastGiftDay\":3},{\"_id\":\"Nabi\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0},{\"_id\":\"Kkami\",\"_points\":500,\"_lastTalkDay\":4,\"_lastGiftDay\":4}]}";

        private const string GoldenNewGameResidents = "{\"_residents\":[{\"_id\":\"Mochi\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0},{\"_id\":\"Nabi\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0},{\"_id\":\"Kkami\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0}]}";

        // 골든 v1 에 적힌 값.
        private const int GoldenDay = 4;
        private const int GoldenMochiPoints = 130;
        private const int GoldenMochiGiftDay = 3;
        private const string LevelOneBodyEnd = "\nFriendship 1 / 5";

        // 저장된 Mochi 의 한 줄에서 점수까지의 글자.
        private const string SavedUnknownIdText = "\"_id\":\"Ghost\"";
        private const string SavedMochiSeventyText = "\"_id\":\"Mochi\",\"_points\":70,";

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int NeverReceivedDay = 0;

        // 일어나는 시각과 낮의 한 시각.
        private const int WakeMinute = 360;
        private const int MidMorningMinute = 600;

        // 3번: M4 까지의 저장에 든 재화.
        private const int SavedCoins = 125;
        private const int NothingHarvested = 0;
        private const int NoSelectedIndex = -1;

        // 4번: 가방에 든 수확물의 수와, 아주 좋아하는 선물과 그날의 첫 대화를 함께 받은 점수.
        private const int CarriedPumpkinCount = 2;
        private const int CarriedCatnipCount = 1;
        private const int CarriedCarrotCount = 1;
        private const int LovedGiftAndTalkPoints = PlayModeTestHelpers.LovedGiftPoints + PlayModeTestHelpers.TalkPoints;

        // 5·6·7번: 저장에 심는 점수.
        private const int UnknownResidentPoints = 50;
        private const int SavedMochiPoints = 70;
        private const int NegativePoints = -5;
        private const int PointsAboveCap = 9999;

        private const int TwoTalksPoints = 2 * PlayModeTestHelpers.TalkPoints;

        // 9번: 자리를 비운 날의 수.
        private const int AwayDays = 3;

        // 세 마리의 id. 씬의 순서(로스터의 순서)와 같다.
        private readonly string[] _residentIds = { MochiId, NabiId, KkamiId };

        // Village 의 스폰 Start.
        private readonly Vector2Int _start = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator Save_NewGame_WritesEveryResidentAtZero()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(GoldenNewGameResidents, ReadSection(ResidentsSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenM5Residents_RestoresPointsAndDays()
        {
            yield return LoadGameWithResidents(true, GoldenDay, WakeMinute, VillageRegionId, _start, null, GoldenV1Residents);

            AssertFriendship(MochiId, GoldenMochiPoints, GoldenDay, GoldenMochiGiftDay);
            AssertFriendship(NabiId, 0, NeverReceivedDay, NeverReceivedDay);
            AssertFriendship(KkamiId, PlayModeTestHelpers.MaxFriendshipPoints, GoldenDay, GoldenDay);

            // 오늘이 대화 점수를 받은 그날이다. 점수는 그대로다.
            RequestTalk(MochiId);
            Assert.AreEqual(GoldenMochiPoints, Residents.GetPoints(MochiId), "저장된 그날의 대화가 점수를 다시 줬다");
            StringAssert.EndsWith(LevelOneBodyEnd, DialoguePanel.BodyText);
            yield return CloseDialogue();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenV1Residents, ReadSection(ResidentsSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenM4Sections_StartsEveryoneAtZero()
        {
            FreezeTime();

            // 주민이 생기기 전의 저장: residents 섹션이 없다.
            WriteSeededSave(
                VillageRegionId,
                _start,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(NoSelectedIndex),
                PlayModeTestHelpers.EconomyJson(SavedCoins));
            yield return Relaunch(SceneNames.Game);

            AssertEveryoneAtZero();
            Assert.AreEqual(SavedCoins, Economy.Coins, "다른 섹션이 저장된 대로가 아니다");
            LogAssert.NoUnexpectedReceived();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenNewGameResidents, ReadSection(ResidentsSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterGiftAndTalk_KeepsPointsDaysAndBag()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedPumpkinCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCatnipCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCarrotCount));
            yield return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _start, bag, null);

            // 그날의 첫 대화와 그 창에서 건넨 선물 한 번 (M10c R1: 주기 버튼). 둘째 대화는 점수가 없다.
            SelectItem(PumpkinItemId);
            RequestTalk(MochiId);
            yield return GiveInDialogue();
            yield return CloseDialogue();
            RequestTalk(MochiId);
            yield return CloseDialogue();
            Assert.AreEqual(LovedGiftAndTalkPoints, Residents.GetPoints(MochiId), "전제: 선물과 대화의 점수");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);

            AssertFriendship(MochiId, LovedGiftAndTalkPoints, FirstDay, FirstDay);
            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "선물로 준 것이 다시 켠 뒤에 돌아왔다");

            // 하루 한 번이 저장을 넘어 이어진다.
            SelectItem(PumpkinItemId);
            RequestTalk(MochiId);
            Assert.IsFalse(DialoguePanel.IsSecondaryShown, "다시 켠 뒤에 그날 받은 주민에게 주기 버튼이 보인다");
            Assert.AreEqual(LovedGiftAndTalkPoints, Residents.GetPoints(MochiId), "다시 켠 뒤에 그날의 점수를 또 줬다");
            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "다시 켠 뒤에 그날의 선물을 또 받았다");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownResidentInSave_SkipsItAndKeepsOthers()
        {
            string residents = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(UnknownResidentId, UnknownResidentPoints, FirstDay, FirstDay),
                PlayModeTestHelpers.ResidentJson(MochiId, SavedMochiPoints, FirstDay, NeverReceivedDay));
            yield return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _start, null, residents);

            AssertFriendship(MochiId, SavedMochiPoints, FirstDay, NeverReceivedDay);
            Assert.AreEqual(-1, Residents.IndexOf(UnknownResidentId), "씬에 없는 주민이 등록됐다");

            // 다음 저장은 이 빌드의 주민만 쓴다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string saved = ReadSection(ResidentsSectionId);
            StringAssert.DoesNotContain(SavedUnknownIdText, saved);
            StringAssert.Contains(SavedMochiSeventyText, saved);
        }

        [UnityTest]
        public IEnumerator Relaunch_BrokenResidentsSection_StartsAtZeroAndKeepsOtherSections()
        {
            string residents = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, NegativePoints, NeverReceivedDay, NeverReceivedDay));

            // 주민의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadGameWithResidents(true, ThirdDay, MidMorningMinute, VillageRegionId, _start, null, residents);

            // 주민 섹션만 기본 상태가 된다. 시계는 저장된 대로다.
            AssertEveryoneAtZero();
            AssertClock(ThirdDay, MidMorningMinute);

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string savePath = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(savePath);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = savePath + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_PointsAboveCap_AreClamped()
        {
            string residents = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, PointsAboveCap, FirstDay, FirstDay));
            yield return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _start, null, residents);

            // 상한이 줄면 정상 저장도 벗어난다. 던지지 않고 잘라 읽는다.
            AssertFriendship(MochiId, PlayModeTestHelpers.MaxFriendshipPoints, FirstDay, FirstDay);
        }

        [UnityTest]
        public IEnumerator ForcedSleep_AfterTalk_AllowsTalkAgainNextDay()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);
            yield return CloseDialogue();
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "전제: 첫날의 대화 점수");

            // 하루의 끝에 지우는 것이 없다. 날짜가 바뀐 것만으로 다시 열린다.
            yield return SleepToSummary();
            yield return DismissSummary();
            AssertClock(SecondDay, WakeMinute);
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");

            RequestTalk(MochiId);
            AssertFriendship(MochiId, TwoTalksPoints, SecondDay, NeverReceivedDay);
            yield return CloseDialogue();

            RequestTalk(MochiId);
            Assert.AreEqual(TwoTalksPoints, Residents.GetPoints(MochiId), "같은 날의 두 번째 대화가 점수를 줬다");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Away_ThreeDaysAfterTalk_AllowsTalkOnce()
        {
            FreezeTime();
            string residents = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, PlayModeTestHelpers.TalkPoints, FirstDay, NeverReceivedDay));
            WriteResidentSave(FirstDay, MidMorningMinute, VillageRegionId, _start, null, residents);

            // 씬이 떠 있지 않을 때 시각을 민다. 다시 켠 씬이 그 틈을 본다.
            Now += (long)AwayDays * PlayModeTestHelpers.AwayDaySeconds;
            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();
            yield return DismissSummary();
            Assert.AreEqual(FourthDay, Cycle.Day, "자리를 비운 사흘이 넘어가지 않았다");
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");

            // 사흘을 비워도 밀린 대화 점수는 없다. 오늘의 한 번뿐이다.
            RequestTalk(MochiId);
            AssertFriendship(MochiId, TwoTalksPoints, FourthDay, NeverReceivedDay);
            yield return CloseDialogue();

            RequestTalk(MochiId);
            Assert.AreEqual(TwoTalksPoints, Residents.GetPoints(MochiId), "같은 날의 두 번째 대화가 점수를 줬다");
            yield return CloseDialogue();
        }

        // 디스크의 세이브에서 섹션의 JSON 을 꺼낸다. 메모리의 SaveSystem 이 아니라 파일을 읽는다.
        private string ReadSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        private void AssertEveryoneAtZero()
        {
            for (int i = 0; i < _residentIds.Length; i++)
            {
                AssertFriendship(_residentIds[i], 0, NeverReceivedDay, NeverReceivedDay);
            }
        }

        private void AssertFriendship(string residentId, int points, int lastTalkDay, int lastGiftDay)
        {
            Assert.AreEqual(points, Residents.GetPoints(residentId), residentId + " 의 점수");
            Assert.AreEqual(lastTalkDay, Residents.GetLastTalkDay(residentId), residentId + " 가 대화 점수를 받은 날");
            Assert.AreEqual(lastGiftDay, Residents.GetLastGiftDay(residentId), residentId + " 가 선물을 받은 날");
        }
    }
}
