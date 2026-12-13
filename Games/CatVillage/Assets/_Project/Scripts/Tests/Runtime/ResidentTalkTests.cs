using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 주민과의 대화를 Game 씬에서 확인한다: 대사 창의 글자, 하루 한 번의 대화 점수, 창이 떠 있는 동안의 잠금,
    /// 걸어가서 말 걸기. [정지] 에서는 걸어갈 수 없으므로 버스의 요청(RequestTalk)으로 시작한다. 표시가 없는 테스트는 [정지] 다.
    /// </summary>
    public sealed class ResidentTalkTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string FromVillageSpawnId = "FromVillage";

        // 씬에 없는 주민의 id.
        private const string UnknownResidentId = "Ghost";

        // 대사 (SO_Resident_* 의 값과 같다). 홀수 날은 그 단계의 첫 줄, 짝수 날은 둘째 줄이다.
        private const string MochiLevelZeroOddBody = "Mmm... is it snack time yet?\nFriendship 0 / 5";
        private const string MochiLevelZeroEvenBody = "Yawn. Nice day for a nap.\nFriendship 0 / 5";
        private const string MochiLevelOneOddBody = "Oh, it's you. Got any snacks?\nFriendship 1 / 5";
        private const string MochiLevelFiveOddBody = "You're my favorite snack buddy.\nFriendship 5 / 5";
        private const string NabiLevelZeroOddBodyStart = "Ooh, who are you? What's that?\n";

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int NeverReceivedDay = 0;

        // 일어나는 시각, 그 한 시간 뒤, Kkami 의 낮과 저녁이 시작되는 시각, 세 마리가 다 집 안인 시각.
        private const int WakeMinute = 360;
        private const int HourAfterWakeMinute = 420;
        private const int KkamiDaytimeMinute = 480;
        private const int KkamiEveningMinute = 1080;
        private const int NightMinute = 1380;

        // 창이 떠 있는 동안 흘려 보는 실제 시간 (게임 20시간)과, 닫은 뒤에 흘리는 게임 한 시간.
        private const float LongAdvanceSeconds = 600f;
        private const float GameHourSeconds = 30f;

        // 5·6번: 한 번의 대화로 단계를 넘는 점수, 그 뒤의 점수.
        private const int PointsBelowLevelOne = 95;
        private const int PointsAfterCrossing = 105;

        private const int TwoTalksPoints = 2 * PlayModeTestHelpers.TalkPoints;

        // 주민이 섰는지 볼 때 봐주는 오차 (유닛).
        private const float PositionTolerance = 0.001f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서 주민이 0.6칸을 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        // Village 의 스폰 Start 와 그 위의 풀밭.
        private readonly Vector2Int _start = new Vector2Int(7, 2);
        private readonly Vector2Int _aboveStart = new Vector2Int(7, 5);

        // Mochi 의 아침 칸과, 거기서 세 칸 오른쪽, 닿는 두 칸.
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _farFromMochi = new Vector2Int(11, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);
        private readonly Vector2Int _diagonalOfMochi = new Vector2Int(9, 17);

        // Kkami 의 아침·저녁 칸과, 아침 칸에서 네 칸 왼쪽, 바로 왼쪽.
        private readonly Vector2Int _kkamiMorning = new Vector2Int(34, 16);
        private readonly Vector2Int _kkamiEvening = new Vector2Int(12, 8);
        private readonly Vector2Int _farFromKkami = new Vector2Int(30, 16);
        private readonly Vector2Int _leftOfKkami = new Vector2Int(33, 16);

        [UnityTest]
        public IEnumerator RequestTalk_VisibleResident_OpensDialogueWithNameLineAndFriendship()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);

            // 전부 요청한 그 호출 안에서 바뀐다.
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            Assert.AreEqual(MochiId, DialoguePanel.TitleText);
            Assert.AreEqual(MochiLevelZeroOddBody, DialoguePanel.BodyText);
            Assert.IsTrue(Cycle.IsBusy, "대사 창이 떠 있는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "대사 창이 떠 있는데 입력이 잠기지 않았다");
            AssertFriendship(MochiId, PlayModeTestHelpers.TalkPoints, FirstDay, NeverReceivedDay);

            yield return CloseDialogue();

            Assert.IsTrue(Player.enabled, "대사 창을 닫았는데 입력이 잠긴 채다");
        }

        [UnityTest]
        public IEnumerator RequestTalk_SecondTimeSameDay_ShowsSameLineWithoutPoints()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);
            string firstBody = DialoguePanel.BodyText;
            yield return CloseDialogue();

            RequestTalk(MochiId);

            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "같은 날의 두 번째 대화가 점수를 줬다");
            Assert.AreEqual(firstBody, DialoguePanel.BodyText, "같은 날 다시 말을 걸었는데 대사가 다르다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator RequestTalk_NextDay_GivesPointsAgainWithOtherLine()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);
            yield return CloseDialogue();

            Cycle.SetTime(SecondDay, WakeMinute);
            RequestTalk(MochiId);

            AssertFriendship(MochiId, TwoTalksPoints, SecondDay, NeverReceivedDay);
            Assert.AreEqual(MochiLevelZeroEvenBody, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator RequestTalk_EachResident_EarnsItsOwnDailyPoints()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);
            yield return CloseDialogue();

            RequestTalk(NabiId);
            Assert.AreEqual(NabiId, DialoguePanel.TitleText);
            StringAssert.StartsWith(NabiLevelZeroOddBodyStart, DialoguePanel.BodyText);
            yield return CloseDialogue();

            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), MochiId + " 의 점수");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(NabiId), NabiId + " 의 점수");
            Assert.AreEqual(0, Residents.GetPoints(KkamiId), "말을 걸지 않은 " + KkamiId + " 의 점수");
        }

        [UnityTest]
        public IEnumerator RequestTalk_CrossingLevel_ShowsNewLevelAndItsLine()
        {
            yield return LoadWithMochiPoints(PointsBelowLevelOne);

            RequestTalk(MochiId);

            // 대사와 호감도 줄은 점수를 준 뒤의 단계다.
            Assert.AreEqual(PointsAfterCrossing, Residents.GetPoints(MochiId));
            Assert.AreEqual(MochiLevelOneOddBody, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator RequestTalk_AtMaxFriendship_ShowsFiveOfFive()
        {
            yield return LoadWithMochiPoints(PlayModeTestHelpers.MaxFriendshipPoints);

            RequestTalk(MochiId);

            // 점수는 상한에서 멈추지만 그날의 대화는 한 것으로 남는다.
            AssertFriendship(MochiId, PlayModeTestHelpers.MaxFriendshipPoints, FirstDay, NeverReceivedDay);
            Assert.AreEqual(MochiLevelFiveOddBody, DialoguePanel.BodyText);

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Dialogue_WhileOpen_StopsClockAndInput()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_aboveStart), "전제: 탭해 볼 칸은 걸을 수 있다");

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 떴다");

            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay, WakeMinute);

            Assert.IsFalse(TapCell(_aboveStart), "대사 창이 떠 있는데 월드 탭이 받아들여졌다");

            RequestShop();
            Assert.IsFalse(Shop.IsOpen, "대사 창이 떠 있는데 가게 창이 열렸다");

            RequestSleep(false);
            Assert.IsFalse(SleepConfirm.IsOpen, "대사 창이 떠 있는데 잠자기 확인이 떴다");

            yield return CloseDialogue();

            // 같은 finally 에서 풀린다. 시계가 다시 흐른다.
            Assert.IsFalse(Cycle.IsBusy, "대사 창을 닫았는데 흐름이 잠긴 채다");
            Cycle.Advance(GameHourSeconds);
            AssertClock(FirstDay, HourAfterWakeMinute);
        }

        [UnityTest]
        public IEnumerator RequestTalk_WhileShopOpen_IsIgnoredWithoutPoints()
        {
            yield return LoadGameFrozen();
            yield return OpenShop();

            RequestTalk(MochiId);

            Assert.IsFalse(DialoguePanel.IsOpen, "가게 창이 떠 있는데 대사 창이 떴다");
            AssertFriendship(MochiId, 0, NeverReceivedDay, NeverReceivedDay);

            yield return CloseShop();

            // 버려진 요청이 그날의 한 번을 쓰지 않았다.
            RequestTalk(MochiId);
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "가게를 닫은 뒤의 첫 대화가 점수를 주지 않았다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator RequestTalk_HiddenResident_DoesNothing()
        {
            yield return LoadGameWithResidents(true, FirstDay, NightMinute, VillageRegionId, _start, null, null);
            Assert.IsFalse(IsResidentVisible(MochiId), "전제: 밤에는 주민이 집 안에 있다");

            RequestTalk(MochiId);

            AssertNothingStarted();
            Assert.AreEqual(0, Residents.GetPoints(MochiId), "보이지 않는 주민과의 대화가 점수를 줬다");
        }

        [UnityTest]
        public IEnumerator RequestTalk_FromOtherRegion_DoesNothing()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            Assert.IsFalse(IsResidentVisible(MochiId), "전제: 다른 지역에서는 주민이 보이지 않는다");

            RequestTalk(MochiId);

            AssertNothingStarted();
            Assert.AreEqual(0, Residents.GetPoints(MochiId), "다른 지역에서 한 대화가 점수를 줬다");

            // 테스트가 끝나기 전에 이전 지역이 파괴되게 한다.
            yield return null;
        }

        [UnityTest]
        public IEnumerator RequestTalk_UnknownResident_DoesNothing()
        {
            yield return LoadGameFrozen();

            RequestTalk(UnknownResidentId);

            AssertNothingStarted();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RequestTalk_WhileDialogueOpen_KeepsFirstDialogue()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);
            RequestTalk(NabiId);

            Assert.AreEqual(MochiId, DialoguePanel.TitleText, "떠 있는 대사 창의 주인이 바뀌었다");
            Assert.AreEqual(0, Residents.GetPoints(NabiId), "버려진 요청이 점수를 줬다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Dialogue_OpenedAgainAfterClose_WaitsForNextTap()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);
            yield return CloseDialogue();

            RequestTalk(MochiId);
            yield return null;

            // 앞의 답이 남아 있으면 곧바로 닫힌다.
            Assert.IsTrue(DialoguePanel.IsOpen, "다시 연 대사 창이 누르지 않았는데 닫혔다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator TapResident_FromAfar_WalksToFirstCellInReachThenTalks()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            StandAt(_farFromMochi);
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: Mochi 가 아침 칸에 있다");

            Assert.IsTrue(TapCell(_mochiMorning), "주민의 칸을 탭했는데 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "걸어가서 주민 옆에 도착해 대사 창이 뜸");

            // 주민의 칸을 밟지 않는다. 길에서 처음 닿는 칸에 선다.
            Assert.AreEqual(_rightOfMochi, PlayerCell);
            Assert.AreEqual(MochiId, DialoguePanel.TitleText);
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId));

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator TapResident_AlreadyInReach_TalksWithoutMoving()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            StandAt(_diagonalOfMochi);

            Assert.IsTrue(TapCell(_mochiMorning), "주민의 칸을 탭했는데 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "이미 닿는 주민을 탭해 대사 창이 뜸");

            Assert.AreEqual(_diagonalOfMochi, PlayerCell, "이미 닿는데 자리를 옮겼다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator TapResident_StandingOnSameCell_Talks()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;

            // 주민과 고양이는 겹쳐 설 수 있다.
            StandAt(_mochiMorning);

            Assert.IsTrue(TapCell(_mochiMorning), "주민의 칸을 탭했는데 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "같은 칸에 선 주민을 탭해 대사 창이 뜸");

            Assert.AreEqual(_mochiMorning, PlayerCell, "같은 칸에 서 있었는데 자리를 옮겼다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator TapResident_ResidentGoneOnArrival_DoesNotTalk()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            StandAt(_farFromKkami);
            Assert.AreEqual(_kkamiMorning, ResidentCell(KkamiId), "전제: Kkami 가 아침 칸에 있다");

            Assert.IsTrue(TapCell(_kkamiMorning), "주민의 칸을 탭했는데 받아들여지지 않았다");

            // 걸어가는 사이에 날이 바뀌어 Kkami 가 낮 자리에 놓인다.
            Cycle.SetTime(SecondDay, KkamiDaytimeMinute);
            Assert.AreNotEqual(_kkamiMorning, ResidentCell(KkamiId), "전제: Kkami 가 탭한 칸을 떠났다");

            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _leftOfKkami, "고양이가 주민이 있던 칸의 옆에 도착함");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 도착한 순간의 칸으로 판정한다. 탭한 순간의 칸으로 판정하면 창이 뜬다.
            Assert.IsFalse(DialoguePanel.IsOpen, "주민이 떠난 자리에 도착했는데 대사 창이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "주민이 떠난 자리에 도착했는데 흐름이 시작됐다");
            Assert.AreEqual(0, Residents.GetPoints(KkamiId), "주민이 떠난 자리에 도착했는데 점수가 올랐다");
        }

        [UnityTest]
        public IEnumerator Talk_WalkingResident_StandsStillUntilDialogueCloses()
        {
            yield return LoadGame();
            Resident kkami = ResidentOf(KkamiId);

            // Kkami 가 저녁 자리로 여섯 칸을 걷기 시작한다.
            Cycle.SetTime(FirstDay, KkamiEveningMinute);
            Assert.IsTrue(kkami.IsWalking, "전제: Kkami 가 걷는 중이다");

            RequestTalk(KkamiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "걷는 주민에게 말을 걸었는데 대사 창이 뜨지 않았다");
            Vector3 stoppedAt = kkami.transform.position;

            // 서지 않으면 이 사이에 0.6칸을 간다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            AssertAt(stoppedAt, kkami.transform.position, KkamiId);
            Assert.IsTrue(kkami.IsWalking, "서 있는 동안 갈 길을 잊었다");

            yield return CloseDialogue();

            // 창이 닫히면 이어서 걷는다.
            Time.timeScale = FastTimeScale;
            yield return PlayModeTestHelpers.WaitUntil(
                () => !kkami.IsWalking && ResidentCell(KkamiId) == _kkamiEvening, "대사 창을 닫은 뒤 Kkami 가 저녁 자리까지 걸어가 섬");
        }

        [UnityTest]
        public IEnumerator Talk_OtherResidentWalking_AlsoStandsStill()
        {
            yield return LoadGame();
            Resident kkami = ResidentOf(KkamiId);

            // 세 마리가 다 걷기 시작한다 (Mochi 도 저녁 자리로 간다).
            Cycle.SetTime(FirstDay, KkamiEveningMinute);
            Assert.IsTrue(kkami.IsWalking, "전제: Kkami 가 걷는 중이다");

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "걷는 주민에게 말을 걸었는데 대사 창이 뜨지 않았다");
            Vector3 stoppedAt = kkami.transform.position;

            // 말하는 주민만이 아니라 세 마리가 다 선다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);
            AssertAt(stoppedAt, kkami.transform.position, KkamiId);

            yield return CloseDialogue();
        }

        // 새 게임의 아침, Village 의 Start 에서 Mochi 의 점수만 심어 [정지] 로 불러온다.
        private IEnumerator LoadWithMochiPoints(int points)
        {
            string residents = PlayModeTestHelpers.ResidentsJson(
                PlayModeTestHelpers.ResidentJson(MochiId, points, NeverReceivedDay, NeverReceivedDay));
            return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _start, null, residents);
        }

        // 흐름이 시작되지 않았다: 창이 뜨지 않았고 잠기지 않았다. 요청한 그 호출 안에서 본다.
        private void AssertNothingStarted()
        {
            Assert.IsFalse(DialoguePanel.IsOpen, "대사 창이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "흐름이 잠긴 채다");
            Assert.IsTrue(Player.enabled, "입력이 잠긴 채다");
        }

        private void AssertFriendship(string residentId, int points, int lastTalkDay, int lastGiftDay)
        {
            Assert.AreEqual(points, Residents.GetPoints(residentId), residentId + " 의 점수");
            Assert.AreEqual(lastTalkDay, Residents.GetLastTalkDay(residentId), residentId + " 가 대화 점수를 받은 날");
            Assert.AreEqual(lastGiftDay, Residents.GetLastGiftDay(residentId), residentId + " 가 선물을 받은 날");
        }

        private static void AssertAt(Vector3 expected, Vector3 actual, string residentId)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, residentId + " 의 x 좌표");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, residentId + " 의 y 좌표");
        }
    }
}
