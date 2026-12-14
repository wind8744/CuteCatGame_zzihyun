using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 넓어지는 순간의 연출을 Game 씬에서 검증한다 (M11 S8): 밭을 산 순간 방금 열린 칸마다 덮개 그림이 떠오르며 사라지는가, 그동안 입력이 막히지 않는가,
    /// 짧게 끝나는가, 지역을 떠나면 남지 않는가. 축사를 산 순간 새로 온 동물만 통 튀며 나타나는가, 그동안에도 돌볼 수 있는가, 끝나면 제 크기와 자리인가.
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
        private const string WeedSpritePrefix = "SPR_Tile_Weeds_Spring";

        private const int FarmFirstPrice = 2000;
        private const int FarmSecondPrice = 6000;
        private const int RanchFirstPrice = 3000;
        private const int RanchSecondPrice = 9000;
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

        // 연출이 다 끝나야 하는 게임 시간 (초). 밭은 물결 0.4 + 걷힘 0.32 + 반짝임의 뒤따름 0.16 = 0.88, 축사는 사이 0.14 × 2 + 등장 0.42 = 0.70 이다.
        private const float FarmRevealLimitSeconds = 1f;
        private const float RanchArriveLimitSeconds = 0.8f;
        private const float FrameSeconds = 1f / 60f;
        private const int MaxFrames = 240;

        // 할당을 재기 전에 풀의 렌더러를 한 바퀴 넘게 돌리는 횟수 (렌더러마다 처음 그림을 받을 때의 엔진 쪽 할당을 뺀다).
        private const int WarmUpCalls = 64;

        // 크기와 자리를 견줄 때의 허용 오차.
        private const float Tolerance = 0.0001f;

        // 통 튀는 동안 한 번은 제 크기를 넘는다 (ease-out-back).
        private const float OvershootRatio = 1.02f;

        private readonly Vector2Int _belowFarmSign = new Vector2Int(15, 8);
        private readonly Vector2Int _firstStageCell = new Vector2Int(11, 10);
        private readonly Vector2Int _leftOfRanchSign = new Vector2Int(10, 11);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        // ---- 밭 ----

        [UnityTest]
        public IEnumerator Farm_Bought_LiftsEveryOpenedCoverWhileThePlayerKeepsWalking()
        {
            yield return LoadFarm(FarmFirstPrice, false);
            ExpansionCues cues = FindCues();
            Region region = World.CurrentRegion;
            Assert.AreEqual(0, cues.ActiveCount, "전제: 사기 전에는 연출이 없다");
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            float start = Time.time;
            Assert.IsTrue(Farm.BuyExpansion());

            // 그 호출 안에서: 열린 칸마다 한 번씩 걷힘이 걸렸고, 걷히는 그림은 그 칸의 가운데에 그 계절의 덮개 그대로다.
            Assert.AreEqual(FirstStageCells, cues.LiftCount, "열린 칸마다 한 번");
            int covers = 0;
            foreach (SpriteRenderer renderer in cues.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!renderer.enabled || !renderer.name.StartsWith(CoverPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                covers++;
                StringAssert.StartsWith(WeedSpritePrefix, renderer.sprite.name, "걷히는 그림이 봄의 덮개가 아니다");
                Vector2Int cell = region.WorldToCell(renderer.transform.position);
                Assert.IsTrue(cell.x >= 11 && cell.x <= 14 && cell.y >= 10 && cell.y <= 12, "방금 열린 칸이 아닌 곳에서 걷힌다: " + cell);
                Assert.Less(
                    Vector2.Distance(region.CellToWorld(cell), renderer.transform.position), Tolerance, "칸의 가운데가 아니다: " + cell);
            }

            Assert.AreEqual(FirstStageCells, covers, "걷히는 덮개의 수");
            Assert.Greater(cues.ActiveCount, FirstStageCells, "먼지가 함께 걸리지 않았다");

            // 보여 주기만 한다: 창도 흐름도 없고, 열린 칸은 그 프레임부터 밭이고, 걸음도 그대로다.
            Assert.IsFalse(Cycle.IsBusy, "연출이 흐름을 잡았다");
            Assert.IsTrue(Player.enabled, "연출이 입력을 껐다");
            Assert.AreEqual(FarmAction.Till, Farm.GetAction(_firstStageCell), "열린 칸이 바로 밭이 아니다");
            Vector3 from = Player.transform.position;
            HoldStick(Vector2.right);
            int frames = 0;
            while (cues.ActiveCount > 0)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "연출이 끝나지 않는다");
            }

            ReleaseStick();
            Assert.Less(Time.time - start, FarmRevealLimitSeconds, "연출이 길다");
            Assert.Greater(Player.transform.position.x - from.x, 1f, "연출 동안 걷지 못했다");
            foreach (SpriteRenderer renderer in cues.GetComponentsInChildren<SpriteRenderer>())
            {
                Assert.IsFalse(renderer.enabled, "끝난 뒤에 남은 조각: " + renderer.name);
            }
        }

        [UnityTest]
        public IEnumerator Farm_SecondStage_LiftsTheBottomRow()
        {
            yield return LoadFarm(FarmFirstPrice + FarmSecondPrice, true);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Farm.BuyExpansion());
            Assert.AreEqual(FirstStageCells, cues.LiftCount);
            Assert.IsTrue(Farm.BuyExpansion());
            Assert.AreEqual(FirstStageCells + SecondStageCells, cues.LiftCount, "2 단계의 줄");

            // [정지] 에서는 시간이 흐르지 않아 그대로 걸려 있다. 풀이 모자라지 않아 앞 단계의 것과 함께 다 켜져 있다.
            Assert.Greater(cues.ActiveCount, FirstStageCells + SecondStageCells);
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

            // 다른 지역에서 넓어지면 (지금은 그런 길이 없지만 Expand 는 어디서나 된다) 걷힐 덮개가 화면에 없다.
            int lifts = cues.LiftCount;
            Assert.IsTrue(Farm.Expand());
            Assert.AreEqual(lifts, cues.LiftCount, "농장 밖에서 걷힘이 걸렸다");
            Assert.AreEqual(0, cues.ActiveCount);
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            Assert.AreEqual(0, cues.ActiveCount, "돌아왔을 때 조각이 있다");
            yield return null;
        }

        // ---- 축사 ----

        [UnityTest]
        public IEnumerator Ranch_Bought_OnlyTheNewAnimalsPopInAndCanBeTendedAtOnce()
        {
            yield return LoadBarn(RanchFirstPrice, false);
            ExpansionCues cues = FindCues();
            Animal old = AnimalObject(0);
            Vector3 oldScale = old.Picture.transform.localScale;
            Vector3 oldPosition = old.Picture.transform.localPosition;
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            float start = Time.time;
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.AreEqual(FirstStageAnimals, Ranch.AnimalCount);

            // 있던 동물은 그대로고, 새로 온 둘만 0 에서 시작한다. 발밑의 먼지가 한 마리에 한 번이다.
            for (int i = 0; i < BaseAnimals; i++)
            {
                Assert.IsFalse(cues.IsArriving(AnimalObject(i)), "있던 동물이 다시 나타난다: " + i);
            }

            Assert.AreEqual(oldScale, old.Picture.transform.localScale);
            Assert.AreEqual(FirstStageAnimals - BaseAnimals, cues.PuffCount, "새 동물마다 먼지 한 번");
            for (int i = BaseAnimals; i < FirstStageAnimals; i++)
            {
                Animal animal = AnimalObject(i);
                Assert.IsTrue(animal.gameObject.activeInHierarchy, "새 동물이 꺼져 있다: " + i);
                Assert.IsTrue(cues.IsArriving(animal), "새 동물이 그냥 나타났다: " + i);
                Assert.AreEqual(0f, animal.Picture.transform.localScale.x, Tolerance, "0 에서 시작하지 않는다: " + i);
            }

            // 나타나는 동안에도 돌볼 수 있다 (그림만의 일이다).
            Assert.IsTrue(Ranch.Tend(BaseAnimals), "나타나는 동물을 돌보지 못했다");
            Assert.IsFalse(Cycle.IsBusy, "연출이 흐름을 잡았다");
            Assert.IsTrue(Player.enabled, "연출이 입력을 껐다");

            // 같은 종류의 있던 동물과 견준다: 첫 새 동물은 닭이고 0 번도 닭이다.
            Animal chick = AnimalObject(BaseAnimals);
            float largest = 0f;
            float highest = 0f;
            int frames = 0;
            while (cues.IsArriving(AnimalObject(FirstStageAnimals - 1)) || cues.IsArriving(chick) || cues.ActiveCount > 0)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "등장이 끝나지 않는다");
                largest = Mathf.Max(largest, chick.Picture.transform.localScale.x);
                highest = Mathf.Max(highest, chick.Picture.transform.localPosition.y);
            }

            Assert.Less(Time.time - start, RanchArriveLimitSeconds, "등장이 길다");
            Assert.Greater(largest, oldScale.x * OvershootRatio, "통 튀지 않았다 (제 크기를 넘지 않았다)");
            Assert.Greater(highest, oldPosition.y + Tolerance, "뛰지 않았다");
            Assert.AreEqual(oldScale.x, chick.Picture.transform.localScale.x, Tolerance, "끝난 뒤의 크기가 있던 닭과 다르다");
            Assert.AreEqual(oldPosition.y, chick.Picture.transform.localPosition.y, Tolerance, "끝난 뒤의 자리가 있던 닭과 다르다");
            Assert.IsTrue(Ranch.IsTendedToday(BaseAnimals));
        }

        [UnityTest]
        public IEnumerator Ranch_LeftMidArrival_ComesBackAtFullSize()
        {
            yield return LoadBarn(RanchFirstPrice + RanchSecondPrice, true);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.AreEqual(AllAnimals, Ranch.AnimalCount);
            Animal last = AnimalObject(AllAnimals - 1);
            Assert.IsTrue(cues.IsArriving(last), "전제: [정지] 라 등장이 걸려 있다");

            // 목장을 떠났다 돌아오면 반쯤 나타난 채로 남지 않는다. 있던 소(2 번)와 크기가 같다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, "FromRanch"));
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, "FromFarm"));
            yield return null;
            Assert.IsTrue(last.gameObject.activeInHierarchy);
            Assert.IsFalse(cues.IsArriving(last), "돌아왔는데 아직 나타나는 중이다");
            Assert.AreEqual(
                AnimalObject(BaseAnimals - 1).Picture.transform.localScale.x, last.Picture.transform.localScale.x, Tolerance, "돌아온 뒤의 크기");
        }

        // ---- 할당 ----

        [UnityTest]
        public IEnumerator Cues_WhilePlaying_DoNotAllocate()
        {
            // 시간이 흐르는 채로 산 직후: 걷히는 덮개, 먼지, 아직 기다리는 것이 섞여 있다.
            yield return LoadFarm(FarmFirstPrice, false);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Farm.BuyExpansion());
            yield return null;
            Assert.Greater(cues.ActiveCount, 0, "전제: 연출이 돌고 있다");

            Action lateUpdate = PrivateAction(cues, "LateUpdate");
            lateUpdate();
            Assert.That(() => lateUpdate(), Is.Not.AllocatingGCMemory());

            // 거는 길도 할당하지 않는다 (넓히는 호출 안에서 칸마다 불린다).
            Vector3 position = Player.transform.position;
            Sprite sprite = Player.GetComponentInChildren<SpriteRenderer>().sprite;
            TestDelegate lift = () => cues.Lift(position, sprite, 0f, true);
            for (int i = 0; i < WarmUpCalls; i++)
            {
                lift();
            }

            Assert.That(lift, Is.Not.AllocatingGCMemory());
            TestDelegate puff = () => cues.Puff(position, 0f);
            puff();
            Assert.That(puff, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Cues_WhileAnAnimalArrives_DoNotAllocate()
        {
            yield return LoadBarn(RanchFirstPrice, false);
            ExpansionCues cues = FindCues();
            Assert.IsTrue(Ranch.BuyExpansion());
            Animal animal = AnimalObject(BaseAnimals);
            yield return null;
            Assert.IsTrue(cues.IsArriving(animal), "전제: 나타나는 중이다");

            Action lateUpdate = PrivateAction(cues, "LateUpdate");
            lateUpdate();
            Assert.That(() => lateUpdate(), Is.Not.AllocatingGCMemory());

            // 거는 길도 할당하지 않는다.
            Vector3 feet = animal.transform.position;
            TestDelegate arrive = () => cues.Arrive(animal, feet, 0f);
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
