using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Save;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 고양이의 새 그림과 애니메이션 상태(M10b S3)를 실제 Game 씬으로 본다: 걷기·가만히·잠·대화의 기쁨 (서 있으면 끝까지, 걸으면 끊긴다. M11c S19),
    /// 그리고 털 색의 저장(새 게임과 옛 저장은 치즈 태비, 깨진 섹션, 바꾸면 그림이 바로 바뀜).
    /// 그림의 픽셀은 보지 않고 자세 모음의 어느 그림을 쓰는지만 본다.
    /// </summary>
    public sealed class CatAnimationTests : SceneTestBase
    {
        private const string FurSectionId = "fur";
        private const string CheeseTabby = "CheeseTabby";
        private const string Tuxedo = "Tuxedo";
        private const string GreyTabby = "GreyTabby";
        private const int StartDay = 1;
        private const int Morning = 480;

        // 마을의 크기 (사용자 결정 F, M10b S4e): 고양이는 0.7 칸이고 (S4i) 카메라는 세로로 7.5 칸을 보인다.
        // 키의 오차는 그림의 둘레 여백(Tight 메시)과 가만히의 숨쉬기(세로 2.5 %)를 받는다.
        private const float CatHeightCells = 0.7f;
        private const float CatHeightTolerance = 0.04f;
        private const float CameraHalfHeight = 3.75f;

        // Mochi 가 아침 자리에서 낮 자리로 걷기 시작하는 시각 (분).
        private const int MochiDaytimeMinute = 600;

        // 한 프레임의 길이를 고정해 기쁨의 길이를 잰다. 표준 표의 기쁨은 1.2 초다: 그보다 조금 짧은 하한과 넉넉한 상한.
        private const float FrameSeconds = 1f / 60f;
        private const float CheerLeastSeconds = 1f;
        private const float CheerLimitSeconds = 3f;

        // 주민이 걸었다고 보는 거리 (칸) 와 한 프레임에 움직였다고 보는 거리.
        private const float WalkedSeen = 0.3f;
        private const float WalkTolerance = 0.0001f;

        // Village 의 스폰 Start 와 그 위 네 칸의 길.
        private readonly Vector2Int _start = new Vector2Int(7, 12);
        private readonly Vector2Int _aboveStart = new Vector2Int(7, 16);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        private CatAnimator PlayerCat => Player.GetComponent<CatAnimator>();

        private CatStateDriver PlayerDriver => Player.GetComponent<CatStateDriver>();

        private PlayerFurController Fur => Player.GetComponent<PlayerFurController>();

        [UnityTest]
        public IEnumerator NewGame_Player_IsIdleCheeseTabbyStand()
        {
            yield return LoadGameFrozen();
            yield return null;

            Assert.AreEqual(CheeseTabby, Fur.FurId);
            Assert.AreEqual(CatAnimState.Idle, PlayerCat.State);
            Assert.AreSame(FurPoses(CheeseTabby).GetSprite(CatPose.Stand), PlayerCat.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator GameScene_CatsAndCamera_AreAtVillageScale()
        {
            yield return LoadGameFrozen();
            yield return null;

            Assert.AreEqual(CameraHalfHeight, Camera.main.orthographicSize, 0.0001f, "카메라의 반 높이 (칸)");
            AssertCatHeight(PlayerCat.Renderer, Player.name);

            CatAnimator[] residents = Residents.GetComponentsInChildren<CatAnimator>(true);
            Assert.AreEqual(Residents.ResidentCount, residents.Length, "주민마다 CatAnimator 가 하나다");
            for (int i = 0; i < residents.Length; i++)
            {
                AssertCatHeight(residents[i].Renderer, residents[i].name);
            }
        }

        [UnityTest]
        public IEnumerator Walking_Player_ShowsWalkThenIdleOnArrival()
        {
            yield return LoadGame();
            Assert.AreEqual(_start, PlayerCell, "전제: 새 게임은 Start 에서 시작한다");

            yield return WalkToCell(_aboveStart, until: () => PlayerCat.State == CatAnimState.Walk);
            Assert.AreEqual(CatAnimState.Walk, PlayerCat.State, "걷는 동안 Walk");
            Assert.AreSame(FurPoses(CheeseTabby).GetSprite(CatPose.Walk), PlayerCat.Renderer.sprite);

            yield return WalkToCell(_aboveStart);
            yield return null;
            Assert.AreEqual(CatAnimState.Idle, PlayerCat.State, "도착하면 Idle");
            Assert.AreEqual(0f, PlayerCat.Renderer.transform.localPosition.x, "걷기·가만히의 트윈은 그림을 옆으로 옮기지 않는다");
            Assert.AreEqual(_aboveStart, PlayerCell, "트윈이 뿌리(자리)를 바꾸지 않는다");
        }

        [UnityTest]
        public IEnumerator SleepFlow_Player_SleepsUntilTheFlowEnds()
        {
            yield return LoadGameFrozen();

            // 강제 취침은 확인 없이 그 호출 안에서 잠든다.
            RequestSleep(true);
            Assert.IsTrue(PlayerDriver.IsAsleep, "잠의 흐름이 시작됐는데 잠들지 않았다");
            Assert.AreEqual(CatAnimState.Sleep, PlayerCat.State);
            Assert.AreSame(FurPoses(CheeseTabby).GetSprite(CatPose.Sleep), PlayerCat.Renderer.sprite);

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Assert.AreEqual(CatAnimState.Sleep, PlayerCat.State, "정산을 보는 동안에도 잔다");

            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "흐름이 끝남");
            Assert.IsFalse(PlayerDriver.IsAsleep, "흐름이 끝났는데 자고 있다");
            yield return null;
            Assert.AreEqual(CatAnimState.Idle, PlayerCat.State, "깨면 Idle");
        }

        [UnityTest]
        public IEnumerator Talk_Resident_CheersOnceThenStandsIdle()
        {
            yield return LoadGameFrozen();
            CatAnimator mochi = ResidentOf(MochiId).GetComponent<CatAnimator>();
            Assert.IsNotNull(mochi, "주민에 CatAnimator 가 없다");
            Assert.IsTrue(IsResidentVisible(MochiId), "전제: 아침의 Mochi 가 보인다");

            RequestTalk(MochiId);
            Assert.AreEqual(CatAnimState.Happy, mochi.State, "말을 걸면 기뻐한다");
            Assert.IsTrue(mochi.IsPlayingOnce);
            Assert.AreSame(ResidentPoses(MochiId).GetSprite(CatPose.Happy), mochi.Renderer.sprite);
            Assert.AreNotEqual(
                CatAnimState.Happy, ResidentOf(NabiId).GetComponent<CatAnimator>().State, "말을 걸지 않은 주민은 기뻐하지 않는다");

            yield return CloseDialogue();
            Time.timeScale = 1f;
            yield return PlayModeTestHelpers.WaitUntil(() => !mochi.IsPlayingOnce, "기쁨이 끝남");
            Assert.AreEqual(CatAnimState.Idle, mochi.State, "서 있는 주민은 Idle 로 돌아온다");
            Assert.AreSame(ResidentPoses(MochiId).GetSprite(CatPose.Stand), mochi.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator Talk_WalkingResident_StandsAndCheersToTheEnd()
        {
            yield return LoadGame();
            Resident resident = ResidentOf(MochiId);
            CatAnimator mochi = resident.GetComponent<CatAnimator>();
            Time.captureDeltaTime = FrameSeconds;
            Cycle.SetTime(StartDay, MochiDaytimeMinute);
            yield return PlayModeTestHelpers.WaitUntil(() => mochi.State == CatAnimState.Walk, "Mochi 가 낮 자리로 걷는다");

            // 창이 떠 있는 동안은 갈 길이 남은 채로 선다. 서 있으니 기쁨을 끝까지 그린다 (걷기 시작할 때만 끊는다).
            RequestTalk(MochiId);
            Assert.IsTrue(resident.IsWalking, "전제: 갈 길이 남아 있다");
            Assert.AreEqual(CatAnimState.Happy, mochi.State);
            Vector3 stood = resident.transform.position;
            float cheered = 0f;
            while (mochi.IsPlayingOnce)
            {
                yield return null;
                cheered += FrameSeconds;
                Assert.Less(cheered, CheerLimitSeconds, "기쁨이 끝나지 않는다");
                Assert.AreEqual(mochi.IsPlayingOnce ? CatAnimState.Happy : CatAnimState.Idle, mochi.State, "기쁨이 아니면 선 채로 가만히다");
                Assert.AreEqual(stood, resident.transform.position, "창이 떠 있는데 걸었다");
            }

            Assert.Greater(cheered, CheerLeastSeconds, "서 있는데 기쁨이 일찍 끊겼다");
            Assert.AreEqual(CatAnimState.Idle, mochi.State, "기쁨이 끝나면 선 채로 가만히다");
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 그동안 창이 떠 있었다");

            yield return CloseDialogue();
            yield return PlayModeTestHelpers.WaitUntil(() => mochi.State == CatAnimState.Walk, "창이 닫히면 이어서 걷는다");
        }

        [UnityTest]
        public IEnumerator Talk_ClosedWhileCheering_WalkingResidentWalksOnWithoutTheCheer()
        {
            yield return LoadGame();
            Resident resident = ResidentOf(MochiId);
            CatAnimator mochi = resident.GetComponent<CatAnimator>();
            Time.captureDeltaTime = FrameSeconds;
            Cycle.SetTime(StartDay, MochiDaytimeMinute);
            yield return PlayModeTestHelpers.WaitUntil(() => mochi.State == CatAnimState.Walk, "Mochi 가 낮 자리로 걷는다");

            RequestTalk(MochiId);
            Assert.AreEqual(CatAnimState.Happy, mochi.State, "전제: 말을 걸면 기뻐한다");
            float cheered = 0f;
            yield return null;
            cheered += FrameSeconds;
            Assert.IsTrue(mochi.IsPlayingOnce, "서 있는데 기쁨이 끊겼다");

            // 기쁨이 한참 남았을 때 창을 닫는다: 주민이 이어서 걷고, 자리가 움직이는 프레임에는 걷는 그림이다.
            // 상태를 정하는 쪽이 걸음보다 먼저 도는 프레임 하나는 봐준다.
            Assert.IsTrue(DialoguePanel.IsOpen, "닫을 대사 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(DialoguePanel, PrimaryButtonName);
            Vector3 from = resident.transform.position;
            Vector3 last = from;
            int slidFrames = 0;
            while (Vector3.Distance(from, resident.transform.position) < WalkedSeen)
            {
                yield return null;
                cheered += FrameSeconds;
                Assert.Less(cheered, CheerLimitSeconds, "창을 닫았는데 걷지 않는다");
                Vector3 now = resident.transform.position;
                bool hasMoved = Vector3.Distance(last, now) > WalkTolerance;
                last = now;
                if (hasMoved && mochi.State != CatAnimState.Walk)
                {
                    slidFrames++;
                }
            }

            Assert.LessOrEqual(slidFrames, 1, "기쁨 자세인 채로 미끄러진 프레임의 수");
            Assert.Less(cheered, CheerLeastSeconds, "전제: 기쁨이 끝나기 전에 걸었다");
            Assert.IsFalse(mochi.IsPlayingOnce, "걷는데 기쁨이 남아 있다");
            Assert.AreEqual(CatAnimState.Walk, mochi.State);
            Assert.AreSame(ResidentPoses(MochiId).GetSprite(CatPose.Walk), mochi.Renderer.sprite, "걷는 그림이 아니다");
            Assert.IsFalse(DialoguePanel.IsOpen, "창이 닫히지 않았다");
        }

        [UnityTest]
        public IEnumerator SetFur_Known_SwapsPlayerSpriteImmediatelyAndSaves()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(Fur.SetFur(Tuxedo));
            Assert.AreEqual(Tuxedo, Fur.FurId);
            Assert.AreSame(FurPoses(Tuxedo), PlayerCat.Poses);
            Assert.AreSame(FurPoses(Tuxedo).GetSprite(CatPose.Stand), PlayerCat.Renderer.sprite, "그림이 그 자리에서 바뀌지 않았다");

            Assert.IsFalse(Fur.SetFur("Cream"), "후보에 없는 털");
            Assert.IsFalse(Fur.SetFur(null));
            Assert.AreEqual(Tuxedo, Fur.FurId, "실패한 바꾸기가 털을 바꿨다");

            Services.Get<SaveSystem>().Save();
            Assert.AreEqual("{\"_furId\":\"Tuxedo\"}", PlayModeTestHelpers.ReadSection(SaveDirectory, FurSectionId));

            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(Tuxedo, Fur.FurId, "다시 켜면 고른 털이다");
            Assert.AreSame(FurPoses(Tuxedo).GetSprite(CatPose.Stand), PlayerCat.Renderer.sprite);
        }

        [UnityTest]
        public IEnumerator Load_SavedGreyTabby_UsesGreyTabbyPoses()
        {
            WriteSave("{\"_furId\":\"GreyTabby\"}");
            yield return RelaunchFrozen();

            Assert.AreEqual(GreyTabby, Fur.FurId);
            Assert.AreSame(FurPoses(GreyTabby), PlayerCat.Poses);
        }

        [UnityTest]
        public IEnumerator Load_OldSaveWithoutFurSection_IsCheeseTabby()
        {
            WriteSave(null);
            yield return RelaunchFrozen();

            Assert.AreEqual(CheeseTabby, Fur.FurId);
            Assert.AreSame(FurPoses(CheeseTabby), PlayerCat.Poses);
        }

        [UnityTest]
        public IEnumerator Load_UnknownFur_FallsBackToCheeseTabbyWithWarning()
        {
            WriteSave("{\"_furId\":\"Cream\"}");
            LogAssert.Expect(LogType.Warning, new Regex("UnknownFur"));
            yield return RelaunchFrozen();

            Assert.AreEqual(CheeseTabby, Fur.FurId);
        }

        [UnityTest]
        public IEnumerator Load_BrokenFurSection_IsCheeseTabbyAndOtherSectionsLoad()
        {
            WriteSave("{}");
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return RelaunchFrozen();

            Assert.AreEqual(CheeseTabby, Fur.FurId);
            Assert.AreEqual(Morning, Cycle.MinuteOfDay, "다른 섹션은 그대로 읽힌다");
        }

        [UnityTest]
        public IEnumerator DriverAndAnimator_SteadyState_DoNotAllocate()
        {
            yield return LoadGameFrozen();
            CatStateDriver driver = PlayerDriver;
            CatAnimator animator = PlayerCat;

            // 첫 호출에만 생기는 할당이 섞이지 않게 한 번 미리 부른다. SetAsleep 은 Update 와 같은 길로 상태를 정한다.
            driver.SetAsleep(false);
            animator.Tick(Time.unscaledDeltaTime);
            Assert.That(() =>
            {
                driver.SetAsleep(false);
                animator.Tick(1f / 60f);
            }, Is.Not.AllocatingGCMemory());
        }

        // 그림의 보이는 부분(Tight 메시의 꼭짓점)의 세로 길이 × 세상에서의 배율이 0.7 칸이다.
        private static void AssertCatHeight(SpriteRenderer renderer, string label)
        {
            Assert.IsTrue(renderer != null && renderer.sprite != null, label + " 에 그림이 없다");
            Vector2[] vertices = renderer.sprite.vertices;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < vertices.Length; i++)
            {
                minY = Mathf.Min(minY, vertices[i].y);
                maxY = Mathf.Max(maxY, vertices[i].y);
            }

            float height = (maxY - minY) * renderer.transform.lossyScale.y;
            Assert.AreEqual(CatHeightCells, height, CatHeightTolerance, label + " 의 키 (칸)");
        }

        private void WriteSave(string furJson)
        {
            if (furJson == null)
            {
                PlayModeTestHelpers.WriteSave(
                    SaveDirectory, Now,
                    "clock", PlayModeTestHelpers.ClockJson(StartDay, Morning),
                    "world", PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.VillageRegionId, _start.x, _start.y));
                return;
            }

            PlayModeTestHelpers.WriteSave(
                SaveDirectory, Now,
                "clock", PlayModeTestHelpers.ClockJson(StartDay, Morning),
                "world", PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.VillageRegionId, _start.x, _start.y),
                FurSectionId, furJson);
        }

        private IEnumerator RelaunchFrozen()
        {
            FreezeTime();
            yield return Relaunch(SceneNames.Game);
        }

        private CatPoseSet FurPoses(string furId)
        {
            return Fur.Settings.GetPoses(Fur.Settings.IndexOf(furId));
        }

        private CatPoseSet ResidentPoses(string residentId)
        {
            return ResidentOf(residentId).GetComponent<CatAnimator>().Poses;
        }
    }
}
