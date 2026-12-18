using System;
using System.Collections;
using System.Collections.Generic;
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
    /// 넓어지는 순간의 연출을 Game 씬에서 검증한다 (M11 S8, R1).
    /// 밭: 산 순간 열린 칸마다 덮개의 바탕이 제자리에서 사라지고 (움직이지 않는다) 풀만 떠오르는가, 그동안 입력이 막히지 않는가, 고양이가 넓어진 쪽을 보고 기뻐하는가,
    /// 여운까지 짧게 끝나는가, 지역을 떠나면 남지 않는가. 다 넓히면 표지판이 줄어들며 퇴장하는가.
    /// 축사: 새로 온 동물만 축사 문에서 나와 제 자리까지 통통 뛰어가는가 (출발이 화면 안인가), 그동안에도 돌볼 수 있는가, 끝나면 제 크기와 자리인가, 발밑 먼지가 동물보다 작은가.
    /// 표지판의 딱지: 살 수 있을 때만 초록으로 뛰고 모자라면 회색으로 가만히 있는가.
    /// 모든 파일은 이 테스트의 임시 폴더에만 쓴다.
    /// </summary>
    public sealed class ExpansionFeelTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string EconomySectionId = "economy";
        private const string CoverPrefix = "Cover";
        private const string TuftPrefix = "Tuft";
        private const string BitPrefix = "Bit";
        private const string GhostPrefix = "Ghost";
        private const string WeedSpritePrefix = "SPR_Tile_Weeds_Spring";
        private const string WeedTuftSpritePrefix = "SPR_Tile_WeedTufts_Spring";
        private const string DustSpriteName = "SPR_ExpansionBit_Dust";
        private const string CloudSpriteName = "SPR_ExpansionBit_Cloud";
        private const string BadgeOnSpriteName = "SPR_ExpansionBadge_On";
        private const string BadgeOffSpriteName = "SPR_ExpansionBadge_Off";
        private const string FarmSignName = "FarmExpansionSign";

        private const int FarmFirstPrice = PlayModeTestHelpers.FarmFirstPrice;
        private const int FarmSecondPrice = PlayModeTestHelpers.FarmSecondPrice;
        private const int RanchFirstPrice = PlayModeTestHelpers.RanchFirstPrice;
        private const int RanchSecondPrice = PlayModeTestHelpers.RanchSecondPrice;
        private const int NothingHarvested = 0;
        private const int FirstDay = 1;
        private const int StartDay = 2;

        // 밭의 1 단계에 열리는 칸 (x 11–14, y 10–12) 과 2 단계에 열리는 칸 (x 5–14, y 9) 의 수.
        private const int FirstStageCells = 12;
        private const int SecondStageCells = 10;

        // 축사: 처음 셋, 1 단계에 다섯, 2 단계에 여덟.
        private const int BaseAnimals = 3;
        private const int FirstStageAnimals = 5;
        private const int AllAnimals = 8;

        // 걷힘이 다 끝나야 하는 게임 시간 (초): 물결 0.4 + 먼지의 앞섬 0.06 + 걷힘 0.32 = 0.78. 여운의 반짝임까지는 1.2 초다.
        private const float FarmRevealLimitSeconds = 0.9f;
        private const float FarmTailLimitSeconds = 1.3f;

        // 1 단계의 새 동물 둘이 제 자리에 닿아야 하는 시간: 사이 0.16 + 문에서 나옴 0.22 + 다섯 번 뜀 0.9 = 1.28. 닿은 뒤의 먼지까지는 0.32 초 더.
        private const float RanchArriveLimitSeconds = 1.4f;
        private const float RanchCuesLimitSeconds = 1.8f;
        private const float FrameSeconds = 1f / 60f;
        private const int MaxFrames = 360;

        // 산 뒤에 서 있는 프레임, 그리고 그 뒤에 한 칸을 걷는 데 드는 시간의 상한. 표준 표의 기쁨은 1.2 초라 서 있던 0.1 초를 빼도 그동안은 남아 있다.
        private const int StandFrames = 6;
        private const float CheerLeftSeconds = 0.8f;

        // 할당을 재기 전에 풀의 렌더러를 한 바퀴 넘게 돌리는 횟수 (렌더러마다 처음 그림을 받을 때의 엔진 쪽 할당을 뺀다).
        private const int WarmUpCalls = 96;

        // 크기와 자리를 견줄 때의 허용 오차.
        private const float Tolerance = 0.0001f;

        // 통 튀는 동안 한 번은 제 크기를 넘는다 (ease-out-back).
        private const float OvershootRatio = 1.02f;

        // 풀이 떠올랐다고 보는 높이와, 동물이 한 번 뛰었다고 보는 높이 (월드 단위). 풀은 0.3, 동물은 0.3 까지 뜬다.
        private const float RiseSeen = 0.15f;
        private const float HopSeen = 0.15f;

        // 1 단계의 첫 새 동물 (닭, 문 앞에서 (5, 12) 까지 8 칸 남짓) 이 뛰는 횟수의 하한. 통통 뛰어간다 (한 번에 날아가지 않는다).
        private const int MinHops = 4;

        // 동물이 서는 자리(칸의 가운데)에서 발까지. 발은 칸의 아랫변에서 0.25 칸 위다 (그림의 피벗이 발이다. M11c S20).
        private const float FeetDrop = 0.25f;

        // 문에서 나온 동물이 내려서는 거리 (칸). 거기에서 제 자리까지 뛰어간다.
        private const float StepOut = 0.5f;

        // 딱지가 뛰었다고 보는 높이 (월드 단위. 0.07 까지 뜬다) 와, 한 주기(1.3 초)를 넘겨 지켜보는 프레임.
        private const float BadgeHopSeen = 0.04f;
        private const int BadgeWatchFrames = 100;

        private readonly Vector2Int _belowFarmSign = new Vector2Int(15, 8);
        private readonly Vector2Int _firstStageCell = new Vector2Int(11, 10);
        private readonly Vector2Int _leftOfRanchSign = new Vector2Int(10, 10);
        private readonly Vector2Int _ranchDoor = new Vector2Int(13, 11);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        // ---- 밭 ----

        [UnityTest]
        public IEnumerator Farm_Bought_GroundSwapsInPlaceAndOnlyTheWeedsRiseWhileThePlayerKeepsWalking()
        {
            yield return LoadFarm(FarmFirstPrice, false);
            ExpansionCues cues = FindCues();
            Region region = World.CurrentRegion;
            Assert.AreEqual(0, cues.ActiveCount, "전제: 사기 전에는 연출이 없다");
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            float start = Time.time;
            Assert.IsTrue(Farm.BuyExpansion());

            // 그 호출 안에서: 열린 칸마다 한 번씩 걷힘이 걸렸다. 바탕(덮개 그대로)과 풀만 그림이 그 칸의 가운데에 짝으로 놓인다.
            Assert.AreEqual(FirstStageCells, cues.LiftCount, "열린 칸마다 한 번");
            var covers = new List<SpriteRenderer>();
            var tufts = new List<SpriteRenderer>();
            var origins = new List<Vector3>();
            foreach (SpriteRenderer renderer in cues.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!renderer.enabled)
                {
                    continue;
                }

                if (renderer.name.StartsWith(CoverPrefix, StringComparison.Ordinal))
                {
                    covers.Add(renderer);
                    origins.Add(renderer.transform.position);
                    StringAssert.StartsWith(WeedSpritePrefix, renderer.sprite.name, "바탕의 그림이 봄의 덮개가 아니다");
                    Vector2Int cell = region.WorldToCell(renderer.transform.position);
                    Assert.IsTrue(cell.x >= 11 && cell.x <= 14 && cell.y >= 10 && cell.y <= 12, "방금 열린 칸이 아닌 곳에서 걷힌다: " + cell);
                    Assert.Less(
                        Vector2.Distance(region.CellToWorld(cell), renderer.transform.position), Tolerance, "칸의 가운데가 아니다: " + cell);
                }
                else if (renderer.name.StartsWith(TuftPrefix, StringComparison.Ordinal))
                {
                    tufts.Add(renderer);
                    StringAssert.StartsWith(WeedTuftSpritePrefix, renderer.sprite.name, "떠오르는 그림이 봄의 풀만 그림이 아니다");
                }
            }

            Assert.AreEqual(FirstStageCells, covers.Count, "걷히는 덮개의 바탕의 수");
            Assert.AreEqual(FirstStageCells, tufts.Count, "떠오르는 풀의 수");
            for (int i = 0; i < covers.Count; i++)
            {
                // 같은 번호끼리 같은 칸의 짝이다: 풀만 그림은 그 덮개에서 바탕만 뺀 것이다 (이름의 끝이 같은 변형이다).
                Assert.Less(Vector2.Distance(covers[i].transform.position, tufts[i].transform.position), Tolerance, "풀이 제 덮개의 자리가 아니다");
                Assert.AreEqual(
                    covers[i].sprite.name.Substring(WeedSpritePrefix.Length), tufts[i].sprite.name.Substring(WeedTuftSpritePrefix.Length),
                    "풀만 그림이 그 칸의 덮개와 다른 변형이다");
            }

            // 고양이가 넓어진 쪽(왼쪽 위)을 보고 기쁨을 그린다. 입력은 그대로다.
            CatAnimator cat = Player.GetComponent<CatStateDriver>().Animator;
            Assert.AreEqual(1, cues.CelebrateCount, "고양이가 기뻐하지 않았다");
            Assert.IsTrue(cat.IsPlayingOnce, "기쁨이 걸리지 않았다");
            Assert.AreEqual(CatAnimState.Happy, cat.State);
            Assert.IsTrue(cat.IsFacingLeft, "넓어진 쪽(왼쪽)을 보지 않는다");

            // 보여 주기만 한다: 창도 흐름도 없고, 열린 칸은 그 프레임부터 밭이고, 걸음도 그대로다.
            Assert.IsFalse(Cycle.IsBusy, "연출이 흐름을 잡았다");
            Assert.IsTrue(Player.enabled, "연출이 입력을 껐다");
            Assert.AreEqual(FarmAction.Till, Farm.GetAction(_firstStageCell), "열린 칸이 바로 밭이 아니다");
            Vector3 from = Player.transform.position;
            HoldStick(Vector2.right);
            int frames = 0;
            float highest = 0f;
            float liftedBy = -1f;
            bool sawCloud = false;
            while (cues.ActiveCount > 0)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "연출이 끝나지 않는다");
                bool isLifting = false;
                for (int i = 0; i < covers.Count; i++)
                {
                    // 바탕 든 네모는 사라질 때까지 제자리, 제 크기다 (초록 카드가 떠오르지 않는다).
                    Assert.Less(Vector3.Distance(origins[i], covers[i].transform.position), Tolerance, "덮개의 바탕이 움직였다");
                    Assert.AreEqual(Vector3.one, covers[i].transform.localScale, "덮개의 바탕의 크기가 바뀌었다");
                    isLifting |= covers[i].enabled || tufts[i].enabled;
                    if (tufts[i].enabled && tufts[i].color.a > 0f)
                    {
                        highest = Mathf.Max(highest, tufts[i].transform.position.y - origins[i].y);
                    }
                }

                foreach (SpriteRenderer renderer in cues.GetComponentsInChildren<SpriteRenderer>())
                {
                    sawCloud |= renderer.enabled && renderer.sprite != null && renderer.sprite.name == CloudSpriteName && renderer.color.a > 0f;
                }

                if (!isLifting && liftedBy < 0f)
                {
                    liftedBy = Time.time - start;
                }
            }

            ReleaseStick();
            Assert.Greater(highest, RiseSeen, "풀이 떠오르지 않았다");
            Assert.IsTrue(sawCloud, "칸을 덮는 먼지가 피지 않았다");
            Assert.IsTrue(liftedBy >= 0f && liftedBy < FarmRevealLimitSeconds, "걷힘이 길다: " + liftedBy);
            Assert.Less(Time.time - start, FarmTailLimitSeconds, "여운이 길다");
            Assert.Greater(Player.transform.position.x - from.x, 1f, "연출 동안 걷지 못했다");
            foreach (SpriteRenderer renderer in cues.GetComponentsInChildren<SpriteRenderer>())
            {
                Assert.IsFalse(renderer.enabled, "끝난 뒤에 남은 조각: " + renderer.name);
            }
        }

        [UnityTest]
        public IEnumerator Farm_BoughtThenWalkedAtOnce_DropsTheCheerInsteadOfSlidingInIt()
        {
            yield return LoadFarm(FarmFirstPrice, false);
            CatAnimator cat = Player.GetComponent<CatStateDriver>().Animator;
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            Assert.IsTrue(Farm.BuyExpansion());
            Assert.AreEqual(CatAnimState.Happy, cat.State, "전제: 산 순간 기쁨을 그린다");

            // 서 있는 동안은 기쁨을 그대로 그린다.
            for (int i = 0; i < StandFrames; i++)
            {
                yield return null;
                Assert.IsTrue(cat.IsPlayingOnce, "서 있는데 기쁨이 끊겼다");
                Assert.AreEqual(CatAnimState.Happy, cat.State);
            }

            // 기쁨이 한참 남았을 때 걷는다: 자리가 움직이는 프레임에는 걷는 그림이다.
            // 상태를 정하는 쪽이 걸음보다 먼저 도는 프레임 하나는 봐준다 (가만히 → 걷기도 같은 한 프레임이 늦다).
            Vector3 from = Player.transform.position;
            Vector3 last = from;
            HoldStick(Vector2.right);
            int frames = 0;
            int slidFrames = 0;
            while (Player.transform.position.x - from.x < 1f)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "걷지 못했다");
                Vector3 now = Player.transform.position;
                bool hasMoved = Vector3.Distance(last, now) > Tolerance;
                last = now;
                if (hasMoved && cat.State != CatAnimState.Walk)
                {
                    slidFrames++;
                }
            }

            Assert.LessOrEqual(slidFrames, 1, "기쁨 자세인 채로 미끄러진 프레임의 수");
            Assert.Less(frames * FrameSeconds, CheerLeftSeconds, "전제: 기쁨이 끝나기 전에 한 칸을 걸었다");
            Assert.IsFalse(cat.IsPlayingOnce, "걷는데 기쁨이 남아 있다");
            Assert.AreEqual(CatAnimState.Walk, cat.State);
            Assert.AreSame(cat.Poses.GetSprite(CatPose.Walk), cat.Renderer.sprite, "걷는 그림이 아니다");

            // 멈추면 가만히다. 끊긴 기쁨이 되살아나지 않는다.
            ReleaseStick();
            yield return PlayModeTestHelpers.WaitUntil(() => cat.State != CatAnimState.Walk, "멈춤");
            Assert.AreEqual(CatAnimState.Idle, cat.State, "멈춘 뒤에 끊긴 기쁨이 되살아났다");
            Assert.IsFalse(cat.IsPlayingOnce);
        }

        [UnityTest]
        public IEnumerator Farm_LastStageBought_LiftsTheBottomRowAndTheSignShrinksAway()
        {
            yield return LoadFarm(FarmFirstPrice + FarmSecondPrice, false);
            ExpansionCues cues = FindCues();
            ExpansionSign sign = FindFarmSign();
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            Assert.IsTrue(Farm.BuyExpansion());
            Assert.AreEqual(FirstStageCells, cues.LiftCount);
            Assert.AreEqual(0, cues.RetireCount, "넓힐 단계가 남았는데 표지판이 퇴장했다");
            Assert.IsTrue(sign.isActiveAndEnabled, "넓힐 단계가 남았는데 표지판이 꺼졌다");
            Vector3 feet = sign.Picture.transform.position;
            Sprite board = sign.Picture.sprite;

            Assert.IsTrue(Farm.BuyExpansion());
            Assert.AreEqual(FirstStageCells + SecondStageCells, cues.LiftCount, "2 단계의 줄");

            // 다 넓혔다: 표지판은 그 호출 안에서 꺼지고 (칸을 지나갈 수 있다), 본뜬 그림이 제자리에서 줄어든다.
            Assert.AreEqual(1, cues.RetireCount, "다 넓혔는데 표지판의 퇴장이 걸리지 않았다");
            Assert.IsFalse(sign.gameObject.activeSelf, "다 넓혔는데 표지판이 켜져 있다");
            SpriteRenderer ghost = null;
            int ghosts = 0;
            foreach (SpriteRenderer renderer in cues.GetComponentsInChildren<SpriteRenderer>())
            {
                if (renderer.enabled && renderer.name.StartsWith(GhostPrefix, StringComparison.Ordinal))
                {
                    ghosts++;
                    ghost = renderer.sprite == board ? renderer : ghost;
                }
            }

            Assert.AreEqual(2, ghosts, "판과 딱지를 본뜬 그림의 수");
            Assert.IsNotNull(ghost, "판을 본뜬 그림이 없다");
            Assert.Less(Vector3.Distance(feet, ghost.transform.position), Tolerance, "본뜬 판이 표지판의 자리가 아니다");

            float largest = ghost.transform.lossyScale.x;
            float smallest = largest;
            int frames = 0;
            while (ghost.enabled)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "표지판의 퇴장이 끝나지 않는다");
                if (ghost.enabled)
                {
                    // 발(피벗)로 줄어든다: 본뜬 판의 발은 그 자리 그대로다.
                    smallest = Mathf.Min(smallest, ghost.transform.lossyScale.x);
                    Assert.Less(Vector3.Distance(feet, ghost.transform.position), Tolerance, "줄어드는 판의 발이 움직였다");
                }
            }

            Assert.Less(smallest, largest * 0.5f, "판이 줄어들지 않고 사라졌다");
            Assert.Less(frames * FrameSeconds, 0.3f, "표지판의 퇴장이 길다");
        }

        [UnityTest]
        public IEnumerator Farm_LeavingTheRegion_DropsTheCuesAndElsewhereNothingPlays()
        {
            yield return LoadFarm(FarmFirstPrice + FarmSecondPrice, true);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Farm.BuyExpansion());
            Assert.Greater(cues.ActiveCount, 0, "전제: 연출이 걸려 있다");

            // 지역을 떠나면 옛 지역의 자리에 남은 조각을 새 지역에 그리지 않는다.
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId));
            Assert.AreEqual(0, cues.ActiveCount, "지역을 떠났는데 조각이 남았다");

            // 다른 지역에서 넓어지면 (지금은 그런 길이 없지만 Expand 는 어디서나 된다) 걷힐 덮개가 화면에 없다. 고양이도 기뻐하지 않고 표지판의 퇴장도 없다.
            int lifts = cues.LiftCount;
            int cheers = cues.CelebrateCount;
            Assert.IsTrue(Farm.Expand());
            Assert.AreEqual(lifts, cues.LiftCount, "농장 밖에서 걷힘이 걸렸다");
            Assert.AreEqual(cheers, cues.CelebrateCount, "농장 밖에서 고양이가 기뻐했다");
            Assert.AreEqual(0, cues.RetireCount, "농장 밖에서 표지판의 퇴장이 걸렸다");
            Assert.AreEqual(0, cues.ActiveCount);
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            Assert.AreEqual(0, cues.ActiveCount, "돌아왔을 때 조각이 있다");
            yield return null;
        }

        // ---- 축사 ----

        [UnityTest]
        public IEnumerator Ranch_Bought_OnlyTheNewAnimalsHopOutOfTheBarnDoorAndCanBeTendedAtOnce()
        {
            yield return LoadBarn(RanchFirstPrice, false);
            ExpansionCues cues = FindCues();
            Region region = World.CurrentRegion;
            Animal old = AnimalObject(0);
            // 크기와 자리는 그림의 틀이 갖는다 (M11c S21): 오는 연출은 틀을 움직이고, 그림에는 숨·기쁨의 트윈이 걸린다.
            Vector3 oldScale = old.PictureFrame.localScale;
            Vector3 oldPosition = old.PictureFrame.localPosition;
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            float start = Time.time;
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.AreEqual(FirstStageAnimals, Ranch.AnimalCount);

            // 있던 동물은 그대로고, 새로 온 둘만 문에서 크기 0 으로 시작한다. 문은 고양이가 보는 화면 안이다.
            for (int i = 0; i < BaseAnimals; i++)
            {
                Assert.IsFalse(cues.IsArriving(AnimalObject(i)), "있던 동물이 다시 나타난다: " + i);
            }

            Assert.AreEqual(oldScale, old.PictureFrame.localScale);
            Assert.AreEqual(FirstStageAnimals - BaseAnimals, cues.ArriveCount, "새 동물마다 한 번");
            Vector3 door = region.CellToWorld(_ranchDoor);
            Camera camera = Object.FindAnyObjectByType<CameraFollow>().GetComponent<Camera>();
            Vector3 doorOnScreen = camera.WorldToViewportPoint(door);
            Assert.IsTrue(
                doorOnScreen.x > 0f && doorOnScreen.x < 1f && doorOnScreen.y > 0f && doorOnScreen.y < 1f, "축사 문이 화면 밖이다: " + doorOnScreen);
            for (int i = BaseAnimals; i < FirstStageAnimals; i++)
            {
                Animal animal = AnimalObject(i);
                Assert.IsTrue(animal.gameObject.activeInHierarchy, "새 동물이 꺼져 있다: " + i);
                Assert.IsTrue(cues.IsArriving(animal), "새 동물이 그냥 나타났다: " + i);
                Assert.AreEqual(0f, animal.PictureFrame.localScale.x, Tolerance, "0 에서 시작하지 않는다: " + i);
                Vector3 picture = animal.PictureFrame.position;
                Assert.AreEqual(door.x, picture.x, Tolerance, "문에서 시작하지 않는다 (x): " + i);
                Assert.AreEqual(door.y - FeetDrop, picture.y, Tolerance, "문의 발치에서 시작하지 않는다 (y): " + i);

                // 동물은 이미 제 자리에 있다 (그림만 문에 있다).
                Assert.Less(
                    Vector2.Distance(region.CellToWorld(RanchData.GetAnimalCell(i)), animal.transform.position), Tolerance, "동물이 제 칸에 없다: " + i);
            }

            // 고양이가 문 쪽(오른쪽)을 보고 기뻐한다.
            CatAnimator cat = Player.GetComponent<CatStateDriver>().Animator;
            Assert.AreEqual(1, cues.CelebrateCount, "고양이가 기뻐하지 않았다");
            Assert.AreEqual(CatAnimState.Happy, cat.State);
            Assert.IsFalse(cat.IsFacingLeft, "문 쪽(오른쪽)을 보지 않는다");

            // 오는 동안에도 돌볼 수 있다 (그림만의 일이다).
            Assert.IsTrue(Ranch.Tend(BaseAnimals), "오는 동물을 돌보지 못했다");
            Assert.IsFalse(Cycle.IsBusy, "연출이 흐름을 잡았다");
            Assert.IsTrue(Player.enabled, "연출이 입력을 껐다");

            // 같은 종류의 있던 동물과 견준다: 첫 새 동물은 닭이고 0 번도 닭이다. 문 앞에서 제 자리까지의 곧은 길 위로 뜬 높이로 뜀을 센다.
            Animal chick = AnimalObject(BaseAnimals);
            Vector3 feet = chick.transform.position;
            Vector3 front = door + Vector3.down * StepOut;
            float largest = 0f;
            int hops = 0;
            bool isUp = false;
            float arrivedBy = -1f;
            int frames = 0;
            while (cues.IsBusy)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "등장이 끝나지 않는다");
                largest = Mathf.Max(largest, chick.PictureFrame.localScale.x);
                Vector3 at = chick.PictureFrame.position;
                float along = Mathf.InverseLerp(front.x, feet.x, at.x);
                float lift = at.y - (Mathf.Lerp(front.y, feet.y, along) - FeetDrop);
                bool isUpNow = at.x < front.x - Tolerance && lift > HopSeen;
                hops += isUpNow && !isUp ? 1 : 0;
                isUp = isUpNow;
                if (arrivedBy < 0f && !cues.IsArriving(chick) && !cues.IsArriving(AnimalObject(FirstStageAnimals - 1)))
                {
                    arrivedBy = Time.time - start;
                }
            }

            Assert.IsTrue(arrivedBy >= 0f && arrivedBy < RanchArriveLimitSeconds, "등장이 길다: " + arrivedBy);
            Assert.Less(Time.time - start, RanchCuesLimitSeconds, "등장의 먼지가 길다");
            Assert.Greater(largest, oldScale.x * OvershootRatio, "통 튀지 않았다 (제 크기를 넘지 않았다)");
            Assert.GreaterOrEqual(hops, MinHops, "제 자리까지 통통 뛰어가지 않았다");
            Assert.AreEqual(oldScale.x, chick.PictureFrame.localScale.x, Tolerance, "끝난 뒤의 크기가 있던 닭과 다르다");
            Assert.Less(Vector3.Distance(oldPosition, chick.PictureFrame.localPosition), Tolerance, "끝난 뒤의 자리가 있던 닭과 다르다");
            Assert.IsTrue(Ranch.IsTendedToday(BaseAnimals));
        }

        [UnityTest]
        public IEnumerator Ranch_LastStageBought_TheSignShrinksAway()
        {
            yield return LoadBarn(RanchFirstPrice + RanchSecondPrice, true);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.AreEqual(0, cues.RetireCount, "넓힐 단계가 남았는데 표지판이 퇴장했다");
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.AreEqual(1, cues.RetireCount, "다 넓혔는데 표지판의 퇴장이 걸리지 않았다");
            Assert.AreEqual(AllAnimals - BaseAnimals, cues.ArriveCount);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ranch_LeftMidArrival_ComesBackAtFullSizeOnItsCell()
        {
            yield return LoadBarn(RanchFirstPrice + RanchSecondPrice, true);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.AreEqual(AllAnimals, Ranch.AnimalCount);
            Animal last = AnimalObject(AllAnimals - 1);
            Assert.IsTrue(cues.IsArriving(last), "전제: [정지] 라 등장이 걸려 있다");

            // 목장을 떠났다 돌아오면 문 앞에 반쯤 나온 채로 남지 않는다. 있던 소(2 번)와 크기도 그림의 자리도 같다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, "FromRanch"));
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, "FromFarm"));
            yield return null;
            Assert.IsTrue(last.gameObject.activeInHierarchy);
            Assert.IsFalse(cues.IsArriving(last), "돌아왔는데 아직 오는 중이다");
            Transform cow = AnimalObject(BaseAnimals - 1).PictureFrame;
            Assert.AreEqual(cow.localScale.x, last.PictureFrame.localScale.x, Tolerance, "돌아온 뒤의 크기");
            Assert.Less(Vector3.Distance(cow.localPosition, last.PictureFrame.localPosition), Tolerance, "돌아온 뒤의 그림의 자리");
        }

        [UnityTest]
        public IEnumerator Ranch_ArrivalDust_IsSmallerThanTheAnimalAndSitsBesideItsFeet()
        {
            // 있던 닭 한 마리를 문에서 다시 오게 해 그 먼지만 본다 (S8 의 먼지는 닭보다 컸다).
            yield return LoadBarn(RanchFirstPrice, false);
            ExpansionCues cues = FindCues();
            Region region = World.CurrentRegion;
            Animal chick = AnimalObject(0);
            float scale = RanchData.GetAnimal(0).Height;
            Vector2 body = Vector2.Scale(VisibleSize(chick.Picture.sprite), chick.PictureFrame.lossyScale);
            Vector3 feet = chick.transform.position;
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            cues.Arrive(chick, region.CellToWorld(_ranchDoor), feet, scale, 0f);
            int puffs = 0;
            bool sawLeft = false;
            bool sawRight = false;
            int frames = 0;
            var seen = new List<SpriteRenderer>();
            while (cues.IsBusy)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "등장이 끝나지 않는다");
                foreach (SpriteRenderer renderer in cues.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (!renderer.enabled || renderer.color.a <= 0f || renderer.sprite == null || renderer.sprite.name != DustSpriteName)
                    {
                        continue;
                    }

                    Assert.IsTrue(renderer.name.StartsWith(BitPrefix, StringComparison.Ordinal));
                    Vector2 size = Vector2.Scale(VisibleSize(renderer.sprite), renderer.transform.lossyScale);
                    Assert.Less(size.x, body.x, "발밑 먼지가 동물보다 넓다");
                    Assert.Less(size.y, body.y, "발밑 먼지가 동물보다 높다");
                    if (!seen.Contains(renderer))
                    {
                        seen.Add(renderer);
                        puffs++;
                    }

                    // 닿은 자리의 먼지는 발의 양옆, 발 높이다 (동물의 몸 위에 피지 않는다).
                    if (!cues.IsArriving(chick))
                    {
                        float dx = renderer.transform.position.x - feet.x;
                        sawLeft |= dx < 0f;
                        sawRight |= dx > 0f;
                        Assert.Less(renderer.transform.position.y, feet.y - FeetDrop + body.y, "먼지가 발밑이 아니다");
                    }
                }
            }

            Assert.AreEqual(4, puffs, "나올 때와 닿을 때 양옆에 하나씩");
            Assert.IsTrue(sawLeft && sawRight, "닿은 자리의 먼지가 발의 양옆이 아니다");
        }

        // 그림에서 보이는 것의 폭과 키 (그림의 단위). 동물의 캔버스는 몸보다 훨씬 커서 bounds 로는 잴 수 없다. 몸을 감싼 메시 (Tight) 의 꼭짓점으로 잰다.
        private static Vector2 VisibleSize(Sprite sprite)
        {
            Vector2 min = sprite.vertices[0];
            Vector2 max = min;
            foreach (Vector2 vertex in sprite.vertices)
            {
                min = Vector2.Min(min, vertex);
                max = Vector2.Max(max, vertex);
            }

            return max - min;
        }

        // ---- 표지판의 딱지 ----

        [UnityTest]
        public IEnumerator Badge_OnlyWhenAffordable_IsGreenAndHops()
        {
            // 한 푼 모자라게 켠다: 회색이고 가만히 있다.
            yield return LoadFarm(FarmFirstPrice + FarmSecondPrice - 1, false);
            ExpansionSign sign = FindFarmSign();
            Transform badge = sign.Badge.transform;
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            // 1 단계는 살 수 있다: 초록이고 한 주기 안에 통통 뛰었다가 제자리로 돌아온다.
            Assert.IsTrue(sign.IsAffordable, "1 단계의 값이 있는데 살 수 없다고 한다");
            Assert.AreEqual(BadgeOnSpriteName, sign.Badge.sprite.name);
            Vector3 rest = badge.localPosition;
            float highest = 0f;
            float lowest = float.MaxValue;
            for (int i = 0; i < BadgeWatchFrames; i++)
            {
                yield return null;
                highest = Mathf.Max(highest, badge.localPosition.y);
                lowest = Mathf.Min(lowest, badge.localPosition.y);
                Assert.AreEqual(rest.x, badge.localPosition.x, Tolerance, "딱지가 옆으로 움직였다");
            }

            Assert.Greater(highest - lowest, BadgeHopSeen, "살 수 있는데 딱지가 뛰지 않는다");

            // 사고 나면 다음 값 (2 단계의 값) 에 한 푼 모자란다: 그 호출 안에서 회색이 되고 제자리에 가만히 있다.
            Assert.IsTrue(Farm.BuyExpansion());
            Assert.IsTrue(sign.isActiveAndEnabled, "전제: 넓힐 단계가 남아 표지판이 서 있다");
            Assert.IsFalse(sign.IsAffordable, "값이 모자란데 살 수 있다고 한다");
            Assert.AreEqual(BadgeOffSpriteName, sign.Badge.sprite.name);
            Assert.Less(Vector3.Distance(new Vector3(rest.x, lowest, rest.z), badge.localPosition), Tolerance, "모자란데 딱지가 제자리가 아니다");
            Vector3 still = badge.localPosition;
            for (int i = 0; i < BadgeWatchFrames; i++)
            {
                yield return null;
                Assert.Less(Vector3.Distance(still, badge.localPosition), Tolerance, "모자란데 딱지가 움직인다");
            }

            // 뛰는 것도 가만히 있는 것도 할당하지 않는다.
            Action update = PrivateAction(sign, "Update");
            update();
            Assert.That(() => update(), Is.Not.AllocatingGCMemory());
        }

        // ---- 할당 ----

        [UnityTest]
        public IEnumerator Cues_WhilePlaying_DoNotAllocate()
        {
            // 시간이 흐르는 채로 산 직후: 사라지는 바탕, 떠오르는 풀, 먼지, 아직 기다리는 것이 섞여 있다.
            yield return LoadFarm(FarmFirstPrice, false);
            ExpansionCues cues = FindCues();
            ExpansionSign sign = FindFarmSign();
            Assert.IsTrue(Farm.BuyExpansion());
            yield return null;
            Assert.Greater(cues.ActiveCount, 0, "전제: 연출이 돌고 있다");

            Action lateUpdate = PrivateAction(cues, "LateUpdate");
            lateUpdate();
            Assert.That(() => lateUpdate(), Is.Not.AllocatingGCMemory());

            // 살 수 있는 딱지가 뛰는 Update 도 할당하지 않는다.
            Action update = PrivateAction(sign, "Update");
            update();
            Assert.That(() => update(), Is.Not.AllocatingGCMemory());

            // 거는 길도 할당하지 않는다 (넓히는 호출 안에서 칸마다 불린다).
            Vector3 position = Player.transform.position;
            Sprite sprite = Player.GetComponentInChildren<SpriteRenderer>().sprite;
            TestDelegate lift = () => cues.Lift(position, sprite, sprite, 0f, true);
            for (int i = 0; i < WarmUpCalls; i++)
            {
                lift();
            }

            Assert.That(lift, Is.Not.AllocatingGCMemory());
            TestDelegate sparkle = () => cues.Sparkle(position, 0f);
            sparkle();
            Assert.That(sparkle, Is.Not.AllocatingGCMemory());
            TestDelegate retire = () => cues.Retire(sign.Picture, sign.Badge);
            for (int i = 0; i < WarmUpCalls; i++)
            {
                retire();
            }

            Assert.That(retire, Is.Not.AllocatingGCMemory());
            TestDelegate celebrate = () => cues.Celebrate(position + Vector3.left);
            celebrate();
            Assert.That(celebrate, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Cues_WhileAnAnimalArrives_DoNotAllocate()
        {
            yield return LoadBarn(RanchFirstPrice, false);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Ranch.BuyExpansion());
            Animal animal = AnimalObject(BaseAnimals);
            yield return null;
            Assert.IsTrue(cues.IsArriving(animal), "전제: 오는 중이다");

            Action lateUpdate = PrivateAction(cues, "LateUpdate");
            lateUpdate();
            Assert.That(() => lateUpdate(), Is.Not.AllocatingGCMemory());

            // 거는 길도 할당하지 않는다.
            Vector3 feet = animal.transform.position;
            Vector3 door = World.CurrentRegion.CellToWorld(_ranchDoor);
            TestDelegate arrive = () => cues.Arrive(animal, door, feet, 1f, 0f);
            for (int i = 0; i < WarmUpCalls; i++)
            {
                arrive();
            }

            Assert.That(arrive, Is.Not.AllocatingGCMemory());
        }

        // ---- 도우미 ----

        // 그 컴포넌트의 private Unity 메시지를 부르는 델리게이트 (할당을 잴 때 프레임을 기다리지 않고 직접 부른다).
        private static Action PrivateAction(MonoBehaviour target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, target.GetType().Name + " 에 " + methodName + " 가 없다");
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }

        private static ExpansionSign FindFarmSign()
        {
            foreach (ExpansionSign sign in Object.FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include))
            {
                if (sign.name == FarmSignName)
                {
                    return sign;
                }
            }

            Assert.Fail("게임 씬에 밭의 표지판이 없다");
            return null;
        }

        private static ExpansionCues FindCues()
        {
            ExpansionCues cues = Object.FindAnyObjectByType<ExpansionCues>();
            Assert.IsNotNull(cues, "게임 씬에 ExpansionCues 가 없다");
            return cues;
        }

        // 넓히지 않은 밭과 그 재화를 심고 표지판 아래에서 켠다 (첫날, 봄).
        private IEnumerator LoadFarm(int coins, bool isFrozen)
        {
            return LoadGameOnDay(
                isFrozen, SeededDay, SeededMinute, FarmRegionId, _belowFarmSign,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(coins));
        }

        // 넓히지 않은 축사와 그 재화를 심고, 되살린 목장의 표지판 왼쪽에서 켠다 (날 2).
        private IEnumerator LoadBarn(int coins, bool isFrozen)
        {
            return LoadWild(
                isFrozen, PlayModeTestHelpers.RanchRegionId, _leftOfRanchSign, StartDay, SeededMinute, null,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, PlayModeTestHelpers.RanchJson(),
                EconomySectionId, PlayModeTestHelpers.EconomyJson(coins));
        }
    }
}
