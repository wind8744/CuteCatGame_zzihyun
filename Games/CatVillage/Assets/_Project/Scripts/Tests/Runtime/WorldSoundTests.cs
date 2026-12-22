using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Settings;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>실제 월드를 보고 내는 소리 (M10e S5): 가까이 온 고양이에게 하는 인사, 화면 안 동물의 가끔 소리, 바닥마다 다른 걸음.</summary>
    public sealed class WorldSoundTests : SoundTestBase
    {
        private const string StepPrefix = "SFX_Step_";
        private const string PathStep = "SFX_Step_Path";
        private const string GrassStep = "SFX_Step_Grass";
        private const string WoodStep = "SFX_Step_Wood";
        private const string GearName = "Settings";
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const int Day = 2;
        private const int WakeMinute = 360;
        private const float WatchSeconds = 0.8f;
        private const float SpeakSeconds = 2f;
        private const float VolumeTolerance = 0.001f;

        // 지도의 한 변보다 넉넉한 칸 수
        private const int MapLimit = 64;

        // 목장의 길은 x 1–13, 그 오른쪽은 풀이다
        private readonly Vector2Int _pathStart = new Vector2Int(2, 7);
        private readonly Vector2Int _pathEnd = new Vector2Int(11, 7);
        private readonly Vector2Int _grassStart = new Vector2Int(15, 7);
        private readonly Vector2Int _grassEnd = new Vector2Int(20, 7);
        private readonly Vector2Int _besideTrees = new Vector2Int(1, 8);
        private readonly Vector2Int _homeStart = new Vector2Int(2, 2);
        private readonly Vector2Int _homeEnd = new Vector2Int(6, 2);
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _besideMochi = new Vector2Int(9, 16);
        private readonly Vector2Int _farFromMochi = new Vector2Int(11, 16);

        [TearDown]
        public void TearDown()
        {
            StopListening();
        }

        [UnityTest]
        public IEnumerator Walking_PlaysTheFloorUnderThePaws()
        {
            yield return OpenRanch(false, _pathStart);
            yield return WalkToCell(_pathEnd);
            string[] onPath = Steps();
            Assert.IsNotEmpty(onPath, "길을 걸었는데 걸음이 없다");
            Assert.IsTrue(onPath.All(clip => clip.StartsWith(PathStep, StringComparison.Ordinal)), string.Join(", ", onPath));

            // 발이 땅에 닿을 때마다 하나다: 걸은 거리에 견주어 너무 잦지 않다
            int most = Mathf.CeilToInt((_pathEnd.x - _pathStart.x) / Board.Audio.StepMinDistance);
            Assert.That(onPath.Length, NUnit.Framework.Is.InRange(3, most), "아홉 칸의 걸음 수");

            StandAt(_grassStart);
            yield return Settle();
            ClearPlayed();
            yield return WalkToCell(_grassEnd);
            string[] onGrass = Steps();
            Assert.IsNotEmpty(onGrass, "풀을 걸었는데 걸음이 없다");
            Assert.IsTrue(onGrass.All(clip => clip.StartsWith(GrassStep, StringComparison.Ordinal)), string.Join(", ", onGrass));
        }

        [UnityTest]
        public IEnumerator Walking_Indoors_IsOnWood()
        {
            yield return LoadHome(false, _homeStart, null);
            yield return Listen();
            yield return WalkToCell(_homeEnd);
            string[] steps = Steps();
            Assert.IsNotEmpty(steps, "집 안을 걸었는데 걸음이 없다");
            Assert.IsTrue(steps.All(clip => clip.StartsWith(WoodStep, StringComparison.Ordinal)), string.Join(", ", steps));
        }

        [UnityTest]
        public IEnumerator NotWalking_IsSilent()
        {
            yield return OpenRanch(false, _besideTrees);

            // 서 있다
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);
            Assert.IsEmpty(Steps(), "서 있는데 걸음이 났다");

            // 나무에 막혀 민다. 처음 반 칸은 걸을 수 있다
            HoldStick(Vector2.left);
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);
            ClearPlayed();
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);
            Assert.IsEmpty(Steps(), "막혀 있는데 걸음이 났다");
            ReleaseStick();

            // 옮겨 놓인 것은 걸은 것이 아니다
            StandAt(_grassEnd);
            yield return Settle();
            Assert.IsEmpty(Steps(), "순간 이동에 걸음이 났다");

            // 창이 떠 있으면 스틱을 밀어도 조용하다
            PlayModeTestHelpers.Click(GameObject.Find(HudCanvasName).transform, GearName);
            HoldStick(Vector2.left);
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);
            Assert.IsEmpty(Steps(), "창이 떠 있는데 걸음이 났다");
            ReleaseStick();
        }

        [UnityTest]
        public IEnumerator EveryWalkableCell_InEveryRegion_HasAStep()
        {
            foreach (string regionId in new[] { FarmRegionId, PlayModeTestHelpers.VillageRegionId, HomeRegionId, PlayModeTestHelpers.RanchRegionId })
            {
                yield return LoadWild(true, regionId, _homeStart, Day, WakeMinute, null);
                AudioSetAsset audio = Object.FindAnyObjectByType<SoundBoard>().Audio;
                Region region = World.CurrentRegion;
                int walkable = 0;
                for (int x = 0; x < MapLimit; x++)
                {
                    for (int y = 0; y < MapLimit; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (!region.WalkGrid.IsWalkable(cell))
                        {
                            continue;
                        }

                        walkable++;
                        Assert.IsTrue(
                            audio.TryGetStep(region.GetGroundTile(cell), out SoundId _),
                            regionId + " " + cell + " 의 바닥에 걸음 소리가 없다: " + region.GetGroundTile(cell));
                    }
                }

                Assert.Greater(walkable, 0, regionId + " 에 걸을 칸이 없다");
            }
        }

        [UnityTest]
        public IEnumerator Neighbor_ComingNear_GreetsOnceThenRests()
        {
            yield return OpenVillage();
            StandAt(_besideMochi);
            yield return Settle();
            AssertGreeted(1, "가까이 왔는데 인사하지 않는다");
            Assert.IsTrue(IsHopping(MochiId), "인사하는데 몸짓이 없다");
            Assert.IsFalse(IsHopping(NabiId), "멀리 있는 이웃이 몸짓을 했다");
            Assert.IsTrue(Board.Audio.TryGetCatVoice(MochiId, out CatVoiceEntry mochi));
            float expected = mochi.Voice.Get(Cats.CatVoiceId.Trill).Volume * Board.Audio.CatVoiceScale * Board.Audio.CallScale;
            Assert.AreEqual(expected, PlayedVolumes[0], VolumeTolerance, "인사의 크기");

            // 나갔다 다시 와도 쉬는 동안은 조용하다
            yield return LeaveAndReturn();
            AssertGreeted(1, "쉬는 시간 안에 또 인사했다");

            // 쉬는 시간이 지나면 다시 인사한다
            StandAt(_farFromMochi);
            yield return Settle();
            StandAt(_besideMochi);
            Object.FindAnyObjectByType<NeighborGreetings>().Watch(Time.realtimeSinceStartupAsDouble + Board.Audio.GreetRestSeconds + 1f);
            yield return Settle();
            AssertGreeted(2, "쉬고 난 뒤에 인사하지 않는다");
        }

        [UnityTest]
        public IEnumerator Neighbor_ComingNearWithSoundOff_StillHops()
        {
            yield return OpenVillage();
            Services.Get<DeviceSettings>().SetSfxVolume(0f);
            StandAt(_besideMochi);
            yield return null;
            Assert.IsTrue(IsHopping(MochiId), "소리를 끄면 인사가 없다");
        }

        [UnityTest]
        public IEnumerator Neighbor_WhileLockedOrJustTalked_DoesNotGreet()
        {
            yield return OpenVillage();

            // 나비와 말하는 동안에는 모찌 옆에 있어도 조용하다. 창이 닫히면 인사한다
            RequestTalk(NabiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창");
            StandAt(_besideMochi);
            yield return PlayModeTestHelpers.WaitForRealSeconds(SpeakSeconds);
            AssertGreeted(0, "대사 창이 떠 있는데 인사했다");
            yield return CloseDialogue();
            yield return Settle();
            AssertGreeted(1, "창이 닫힌 뒤에 인사하지 않는다");
        }

        [UnityTest]
        public IEnumerator Neighbor_AfterTalk_DoesNotGreetAgain()
        {
            yield return OpenVillage();
            RequestTalk(MochiId);
            yield return PlayModeTestHelpers.WaitForRealSeconds(SpeakSeconds);
            yield return CloseDialogue();
            ClearPlayed();
            StandAt(_besideMochi);
            yield return Settle();
            AssertGreeted(0, "방금 말한 고양이가 또 인사했다");
        }

        [UnityTest]
        public IEnumerator Animals_InView_CallOnceInAWhile()
        {
            yield return OpenRanch(true, new Vector2Int(8, 7));
            var calls = Object.FindAnyObjectByType<AnimalCalls>();
            calls.Advance(Board.Audio.CallMinSeconds - 2f);
            yield return Settle();
            Assert.IsEmpty(PlayedClips, "너무 일찍 울었다");

            calls.Advance(Board.Audio.CallMaxSeconds);
            yield return Settle();
            Assert.AreEqual(1, PlayedClips.Count, "보이는 동물 하나가 울어야 한다: " + string.Join(", ", PlayedClips));
            StringAssert.IsMatch("^SFX_(Chicken_Cluck|Cow_Moo)", PlayedClips[0]);
            float volume = Board.Audio.Get(SoundId.CowMoo).GetCue(0).Volume * Board.Audio.CallScale;
            Assert.AreEqual(volume, PlayedVolumes[0], VolumeTolerance, "가끔 소리의 크기");
        }

        [UnityTest]
        public IEnumerator Animals_OutOfView_AreSilent()
        {
            yield return OpenRanch(true, new Vector2Int(8, 7));
            var calls = Object.FindAnyObjectByType<AnimalCalls>();
            Camera.main.transform.position += Vector3.right * 100f;
            for (int i = 0; i < 3; i++)
            {
                calls.Advance(Board.Audio.CallMaxSeconds);
                yield return Settle();
            }

            Assert.IsEmpty(PlayedClips, "화면 밖의 동물이 울었다");
        }

        [UnityTest]
        public IEnumerator Watching_EveryFrame_DoesNotAllocate()
        {
            yield return OpenRanch(true, _pathStart);
            StopListening();
            var greetings = Object.FindAnyObjectByType<NeighborGreetings>();
            var calls = Object.FindAnyObjectByType<AnimalCalls>();
            var steps = (Action)Delegate.CreateDelegate(typeof(Action), Object.FindAnyObjectByType<Footsteps>(), "LateUpdate");
            Region region = World.CurrentRegion;
            double now = Time.realtimeSinceStartupAsDouble;
            TestDelegate frame = () =>
            {
                greetings.Watch(now);
                calls.Advance(0.01f);
                steps();
                Board.Audio.TryGetStep(region.GetDecorTile(_pathStart), out SoundId _);
                Board.Audio.TryGetStep(region.GetGroundTile(_pathStart), out SoundId _);
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        private IEnumerator OpenRanch(bool isFrozen, Vector2Int cell)
        {
            yield return LoadRanch(isFrozen, cell, Day, null, null);
            yield return Listen();
        }

        // 시계를 멈춰 두어 몸짓이 끝나지 않는다
        private static bool IsHopping(string residentId)
        {
            return Object.FindObjectsByType<Resident>().Single(resident => resident.Id == residentId).GetComponent<Cats.CatAnimator>().IsNudging;
        }

        private IEnumerator OpenVillage()
        {
            yield return LoadGameWithResidents(true, 1, WakeMinute, PlayModeTestHelpers.VillageRegionId, _farFromMochi, null, null);
            Assert.AreEqual(_mochiMorning, ResidentCell(MochiId), "전제: 모찌의 아침 칸");
            yield return Listen();
        }

        private IEnumerator Listen()
        {
            ListenToSounds();
            yield return Settle();
            ClearPlayed();
        }

        private IEnumerator LeaveAndReturn()
        {
            StandAt(_farFromMochi);
            yield return PlayModeTestHelpers.WaitForRealSeconds(SpeakSeconds);
            StandAt(_besideMochi);
            yield return Settle();
        }

        private string[] Steps()
        {
            return PlayedClips.Where(clip => clip.StartsWith(StepPrefix, StringComparison.Ordinal)).ToArray();
        }

        private void AssertGreeted(int expected, string message)
        {
            Assert.AreEqual(
                expected, PlayedClips.Count(clip => clip.StartsWith("SFX_Mochi_Trill", StringComparison.Ordinal)),
                message + ": " + string.Join(", ", PlayedClips));
        }
    }
}
