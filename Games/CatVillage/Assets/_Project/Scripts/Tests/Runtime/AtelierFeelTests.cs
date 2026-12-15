using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 공방을 짓고 넓히는 순간의 연출을 Game 씬에서 검증한다 (M11b S11): 오두막과 새 설비가 크기 0 에서 차례로 솟아 제 크기를 조금 넘었다 돌아오는가,
    /// 1 초 안에 전부 끝나는가, 그동안 입력과 흐름을 잡지 않고 카메라가 움직이지 않는가, 솟는 중에도 설비를 쓸 수 있는가,
    /// 이미 서 있던 설비는 다시 솟지 않는가, 넣고 꺼낼 때 설비가 눌렸다 펴지고 그 위에서 반짝임이 뜨는가,
    /// 다 된 것이 있는 설비만 판이 밝아지고 가끔 뛰는가 (S16). 시간은 60 fps 로 고정한 게임 시간이다.
    /// </summary>
    public sealed class AtelierFeelTests : SceneTestBase
    {
        private const string QuestSectionId = "quest";
        private const string EconomySectionId = "economy";
        private const string HutObjectName = "AtelierHut";
        private const string CheeseVatId = "CheeseVat";
        private const string FirstDotPath = "Picture/Dot0";

        private const int BuildPrice = 4000;
        private const int SecondPrice = 12000;
        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int CheeseVat = 0;
        private const int PickleJar = 1;
        private const int AgingShelf = 2;
        private const int StationCount = 3;
        private const int FirstDay = 1;
        private const int StartDay = 5;

        // 설계: 짓는 연출은 1 초 안이다. 선 것이 제 크기가 되는 것은 그보다 이르다 (오두막 0.3, 설비 둘이 0.12 초 사이로 0.54 초까지).
        private const float StandLimitSeconds = 0.7f;
        private const float CuesLimitSeconds = 1f;
        private const float FrameSeconds = 1f / 60f;
        private const int MaxFrames = 240;
        private const float Tolerance = 0.0001f;

        // 넣고 꺼낼 때의 눌림과 다 된 판의 뜀 (칸). 뜀은 두 주기 넘게 본다.
        private const float MinSquash = 0.05f;
        private const float BumpLimitSeconds = 0.35f;
        private const float MinHop = 0.04f;
        private const int HopWatchFrames = 170;

        // 솟는 동안 한 번은 제 크기를 넘는다 (ease-out-back).
        private const float OvershootRatio = 1.02f;

        private readonly Vector2Int _leftOfSign = new Vector2Int(8, 5);
        private readonly Vector2Int _leftOfVat = new Vector2Int(11, 5);

        private Transform _hut;
        private StationProp[] _stations;

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator Build_HutAndStations_RiseInTurnWithinASecondWithoutTakingInputOrTheCamera()
        {
            yield return LoadAtelier(
                BaseLevel, BuildPrice, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            ExpansionCues cues = FindCues();
            Camera camera = Object.FindAnyObjectByType<CameraFollow>().GetComponent<Camera>();
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            yield return null;
            Vector3 cameraBefore = camera.transform.position;
            float sizeBefore = camera.orthographicSize;

            float start = Time.time;
            Assert.IsTrue(Atelier.BuyExpansion());

            // 그 호출 안에서: 오두막과 그 단계의 설비 둘이 켜져 제 자리에 있고, 크기 0 에서 솟기를 기다린다. 숙성 선반은 아직 없다.
            Assert.AreEqual(1 + FirstLevel * 2, cues.RaiseCount, "오두막과 설비 둘이 한 번씩 솟는다");
            Transform[] rising = { _hut, _stations[CheeseVat].PictureRoot, _stations[PickleJar].PictureRoot };
            for (int i = 0; i < rising.Length; i++)
            {
                Assert.IsTrue(rising[i].gameObject.activeInHierarchy, "솟을 것이 꺼져 있다: " + rising[i].name);
                Assert.IsTrue(cues.IsRaising(rising[i]), "그냥 나타났다: " + rising[i].name);
                Assert.AreEqual(0f, rising[i].localScale.y, Tolerance, "0 에서 시작하지 않는다: " + rising[i].name);
            }

            Assert.IsFalse(_stations[AgingShelf].gameObject.activeInHierarchy);
            Assert.IsFalse(cues.IsRaising(_stations[AgingShelf].PictureRoot));

            // 고양이가 오두막 쪽 (왼쪽) 을 보고 기뻐한다. 흐름도 입력도 잡지 않는다.
            CatAnimator cat = Player.GetComponent<CatStateDriver>().Animator;
            Assert.AreEqual(1, cues.CelebrateCount, "고양이가 기뻐하지 않았다");
            Assert.AreEqual(CatAnimState.Happy, cat.State);
            Assert.IsTrue(cat.IsFacingLeft, "오두막 쪽 (왼쪽) 을 보지 않는다");
            Assert.IsFalse(Cycle.IsBusy, "연출이 흐름을 잡았다");
            Assert.IsTrue(Player.enabled, "연출이 입력을 껐다");

            // 솟는 중에도 설비는 이미 제 칸에 있고 쓸 수 있다 (그림만의 일이다).
            Assert.IsTrue(Atelier.Load(CheeseVat), "솟는 중인 설비에 넣지 못했다");
            Assert.AreEqual(2, Atelier.CountFilled(CheeseVat), "집들이 선물과 넣은 우유");

            var largest = new float[rising.Length];
            var stoodBy = new float[rising.Length];
            var firstSeen = new float[rising.Length];
            for (int i = 0; i < rising.Length; i++)
            {
                stoodBy[i] = -1f;
                firstSeen[i] = -1f;
            }

            int frames = 0;
            while (cues.IsBusy)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "짓는 연출이 끝나지 않는다");
                for (int i = 0; i < rising.Length; i++)
                {
                    float scale = rising[i].localScale.y;
                    largest[i] = Mathf.Max(largest[i], scale);
                    if (firstSeen[i] < 0f && scale > 0f)
                    {
                        firstSeen[i] = Time.time - start;
                    }

                    if (stoodBy[i] < 0f && !cues.IsRaising(rising[i]))
                    {
                        stoodBy[i] = Time.time - start;
                    }
                }

                Assert.AreEqual(cameraBefore, camera.transform.position, "짓는 동안 카메라가 움직였다");
                Assert.AreEqual(sizeBefore, camera.orthographicSize, "짓는 동안 카메라의 크기가 바뀌었다");
                Assert.IsTrue(Player.enabled, "짓는 동안 입력이 꺼졌다");
            }

            float done = Time.time - start;
            TestContext.Out.WriteLine(
                "공방 짓기: 오두막 " + stoodBy[0].ToString("F2") + " 초, 치즈 통 " + stoodBy[1].ToString("F2") + " 초, 절임 항아리 "
                + stoodBy[2].ToString("F2") + " 초에 섰고 반짝임까지 " + done.ToString("F2") + " 초 (설계 " + CuesLimitSeconds.ToString("F0") + " 초)");
            for (int i = 0; i < rising.Length; i++)
            {
                Assert.AreEqual(Vector3.one, rising[i].localScale, "다 선 것의 크기가 1 이 아니다: " + rising[i].name);
                Assert.Greater(largest[i], OvershootRatio, "통 솟지 않았다 (제 크기를 넘지 않는다): " + rising[i].name);
                Assert.LessOrEqual(stoodBy[i], StandLimitSeconds, "서는 데 너무 오래 걸린다: " + rising[i].name);
            }

            // 차례로 솟는다: 오두막, 치즈 통, 절임 항아리.
            Assert.Less(firstSeen[0], firstSeen[1], "치즈 통이 오두막보다 먼저 솟았다");
            Assert.Less(firstSeen[1], firstSeen[2], "절임 항아리가 치즈 통보다 먼저 솟았다");
            Assert.LessOrEqual(done, CuesLimitSeconds, "짓는 연출이 1 초를 넘는다");
            Assert.AreEqual(0, cues.ActiveCount, "연출 조각이 남았다");
        }

        [UnityTest]
        public IEnumerator Expand_OnlyTheNewShelfAndTheBiggerHutRise_AndTheSignLeavesFirst()
        {
            yield return LoadAtelier(FirstLevel, SecondPrice, null);
            ExpansionCues cues = FindCues();
            ExpansionSign sign = Atelier.GetComponentInChildren<ExpansionSign>(true);
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            yield return null;
            Assert.IsFalse(cues.IsBusy, "전제: 걸린 연출이 없다");

            float start = Time.time;
            Assert.IsTrue(Atelier.BuyExpansion());

            // 있던 설비 둘은 그대로 서 있고 (다시 솟지 않는다), 커진 오두막과 새 숙성 선반만 솟는다. 표지판은 물러난다.
            Assert.AreEqual(2, cues.RaiseCount, "오두막과 숙성 선반");
            Assert.AreEqual(1, cues.RetireCount, "표지판이 물러나는 연출이 없다");
            Assert.IsFalse(sign.gameObject.activeInHierarchy);
            Assert.IsFalse(cues.IsRaising(_stations[CheeseVat].PictureRoot), "있던 치즈 통이 다시 솟는다");
            Assert.IsFalse(cues.IsRaising(_stations[PickleJar].PictureRoot), "있던 절임 항아리가 다시 솟는다");
            Assert.AreEqual(Vector3.one, _stations[CheeseVat].PictureRoot.localScale);
            Assert.IsTrue(cues.IsRaising(_hut), "커진 오두막이 솟지 않는다");
            Transform shelf = _stations[AgingShelf].PictureRoot;
            Assert.IsTrue(cues.IsRaising(shelf), "숙성 선반이 그냥 나타났다");
            Assert.AreEqual(0f, shelf.localScale.y, Tolerance);

            // 숙성 선반은 표지판의 칸에 선다. 판이 물러나는 동안 (0.2 초) 은 아직 보이지 않는다.
            float shelfSeen = -1f;
            int frames = 0;
            while (cues.IsBusy)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "넓히는 연출이 끝나지 않는다");
                if (shelfSeen < 0f && shelf.localScale.y > 0f)
                {
                    shelfSeen = Time.time - start;
                }
            }

            float done = Time.time - start;
            TestContext.Out.WriteLine(
                "공방 넓히기: 숙성 선반이 " + shelfSeen.ToString("F2") + " 초부터 솟고 반짝임까지 " + done.ToString("F2") + " 초");
            Assert.GreaterOrEqual(shelfSeen, 0.2f - FrameSeconds, "숙성 선반이 물러나는 표지판과 겹쳐 솟았다");
            Assert.AreEqual(Vector3.one, shelf.localScale);
            Assert.AreEqual(Vector3.one, _hut.localScale);
            Assert.LessOrEqual(done, CuesLimitSeconds, "넓히는 연출이 1 초를 넘는다");
        }

        [UnityTest]
        public IEnumerator LeavingTheRanchMidRise_LeavesNothingShrunk()
        {
            // 솟는 도중에 지역을 떠났다 돌아오면 전부 제 크기로 서 있다 (크기 0 인 채로 남지 않는다).
            yield return LoadAtelier(BaseLevel, BuildPrice, null);
            ExpansionCues cues = FindCues();
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            Assert.IsTrue(Atelier.BuyExpansion());
            yield return null;
            Assert.IsTrue(cues.IsRaising(_hut), "전제: 솟는 중");
            Assert.IsTrue(World.WarpTo("Farm", "FromRanch"));
            yield return null;
            yield return null;
            Assert.IsFalse(cues.IsRaising(_hut), "떠난 지역의 연출이 남았다");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, "FromFarm"));
            yield return null;
            yield return null;
            Assert.IsTrue(_hut.gameObject.activeInHierarchy);
            Assert.AreEqual(Vector3.one, _hut.localScale, "돌아오니 오두막이 줄어 있다");
            for (int i = 0; i < AgingShelf; i++)
            {
                Assert.AreEqual(Vector3.one, _stations[i].PictureRoot.localScale, "돌아오니 설비가 줄어 있다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Load_PutsASparkleOverTheStationAndDoesNotRaiseIt()
        {
            yield return LoadAtelier(
                FirstLevel, 0, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            ExpansionCues cues = FindCues();
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            Assert.AreEqual(0, cues.ActiveCount, "전제: 걸린 연출이 없다");

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "넣기가 거절됐다");
            Assert.AreEqual(1, cues.ActiveCount, "넣은 설비 위에 반짝임이 없다");
            Assert.AreEqual(0, cues.RaiseCount, "넣기가 설비를 다시 솟게 했다");
            Assert.IsTrue(_stations[CheeseVat].IsBumping, "넣은 설비가 눌리지 않는다");
            Assert.IsFalse(_stations[PickleJar].IsBumping, "넣지 않은 설비가 눌린다");

            int frames = 0;
            while (cues.IsBusy)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "반짝임이 끝나지 않는다");
            }

            Assert.AreEqual(Vector3.one, _stations[CheeseVat].PictureRoot.localScale);
        }

        [UnityTest]
        public IEnumerator Collect_SparklesAndTheStationSquashesThenStandsStillAgain()
        {
            yield return LoadAtelier(
                FirstLevel, 0, null, PlayModeTestHelpers.AtelierSlotJson(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay));
            ExpansionCues cues = FindCues();
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            StationProp vat = _stations[CheeseVat];
            Assert.IsTrue(vat.IsCalling, "전제: 다 된 것이 있어 판에 밝은 테가 있다");
            Assert.IsFalse(_stations[PickleJar].IsCalling, "다 된 것이 없는 항아리의 판이 밝다");
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;

            Assert.IsTrue(Act(), "꺼내기가 거절됐다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));
            Assert.AreEqual(1, cues.ActiveCount, "꺼낸 설비 위에 반짝임이 없다");
            Assert.IsTrue(vat.IsBumping, "꺼낸 설비가 눌리지 않는다");
            Assert.IsFalse(vat.IsCalling, "다 꺼냈는데 판이 아직 밝다");

            // 먼저 눌리고, 제 키를 조금 넘었다가, 정확히 제 크기로 선다. 짓는 연출의 뿌리 (PictureRoot) 는 그대로다.
            Transform picture = vat.Picture.transform;
            float lowest = 1f;
            float highest = 1f;
            float start = Time.time;
            int frames = 0;
            while (vat.IsBumping)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "눌림이 끝나지 않는다");
                lowest = Mathf.Min(lowest, picture.localScale.y);
                highest = Mathf.Max(highest, picture.localScale.y);
                Assert.AreEqual(Vector3.one, vat.PictureRoot.localScale, "눌림이 그림의 뿌리를 건드렸다");
            }

            Assert.Less(lowest, 1f - MinSquash, "눌린 것이 보이지 않는다");
            Assert.Greater(highest, 1f, "다시 펴지며 넘지 않는다");
            Assert.AreEqual(Vector3.one, picture.localScale, "눌린 채로 남았다");
            Assert.LessOrEqual(Time.time - start, BumpLimitSeconds, "눌림이 너무 길다");
        }

        [UnityTest]
        public IEnumerator ReadyStation_HopsItsPlate_AndTheOthersStayStill()
        {
            yield return LoadAtelier(
                FirstLevel, 0, null, PlayModeTestHelpers.AtelierSlotJson(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay));
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            Transform ready = _stations[CheeseVat].transform.Find(FirstDotPath);
            Transform still = _stations[PickleJar].transform.Find(FirstDotPath);
            Assert.IsNotNull(ready);
            Assert.IsNotNull(still);
            float stillHeight = still.localPosition.y;
            float lowest = float.PositiveInfinity;
            float highest = float.NegativeInfinity;
            int resting = 0;
            for (int i = 0; i < HopWatchFrames; i++)
            {
                yield return null;
                float height = ready.localPosition.y;
                lowest = Mathf.Min(lowest, height);
                highest = Mathf.Max(highest, height);
                resting += Mathf.Abs(height - lowest) < Tolerance ? 1 : 0;
                Assert.AreEqual(stillHeight, still.localPosition.y, Tolerance, "다 된 것이 없는 설비의 점이 움직인다");
            }

            Assert.Greater(highest - lowest, MinHop, "다 된 설비의 점이 뛰지 않는다");
            Assert.Greater(resting, HopWatchFrames / 2, "쉬지 않고 뛴다 (가끔만 뛰어야 한다)");

            // 뛰는 중에도 눌리는 중에도 할당하지 않는다.
            StationProp vat = _stations[CheeseVat];
            MethodInfo method = typeof(StationProp).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "StationProp 에 Update 가 없다");
            var update = (Action)Delegate.CreateDelegate(typeof(Action), vat, method);
            vat.Bump();
            update();
            Assert.That(() => update(), Is.Not.AllocatingGCMemory());

            // 지역을 떠나면 눌린 채로도 뛴 채로도 남지 않는다.
            vat.Bump();
            yield return null;
            Assert.IsTrue(World.WarpTo("Farm", "FromRanch"));
            yield return null;
            yield return null;
            Assert.IsFalse(vat.IsBumping);
            Assert.AreEqual(Vector3.one, vat.Picture.transform.localScale, "떠난 설비가 눌린 채로 남았다");
        }

        // 공방의 단계와 재화를 심고, 되살린 목장의 표지판 왼쪽에서 켠다 (시간이 흐른다).
        private IEnumerator LoadAtelier(int level, int coins, string inventoryJson, params string[] slotJsons)
        {
            yield return LoadWild(
                false, PlayModeTestHelpers.RanchRegionId, _leftOfSign, StartDay, SeededMinute, inventoryJson,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                PlayModeTestHelpers.AtelierSectionId, PlayModeTestHelpers.AtelierJson(level, slotJsons),
                EconomySectionId, PlayModeTestHelpers.EconomyJson(coins));
            Transform hut = Atelier.transform.Find(HutObjectName);
            Assert.IsNotNull(hut, "게임 씬에 공방의 오두막이 없다");
            _hut = hut;
            _stations = Atelier.GetComponentsInChildren<StationProp>(true);
            Assert.AreEqual(StationCount, _stations.Length, "게임 씬의 설비의 수");
        }

        private static ExpansionCues FindCues()
        {
            ExpansionCues cues = Object.FindAnyObjectByType<ExpansionCues>();
            Assert.IsNotNull(cues, "게임 씬에 ExpansionCues 가 없다");
            return cues;
        }
    }
}
