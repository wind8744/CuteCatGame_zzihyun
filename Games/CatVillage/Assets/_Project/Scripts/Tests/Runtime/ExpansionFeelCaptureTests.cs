using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 넓어지는 순간을 이어진 프레임으로 남긴다 (M11 S8, R1): 밭을 산 뒤 덮개가 걷히는 모습 (봄, 겨울) 과 그동안의 카메라,
    /// 축사를 산 뒤 새 동물이 문에서 나와 뛰어가는 모습, 큰길을 걷는 동안의 카메라 (16:9, 19.5:9).
    /// 시간은 60 fps 로 고정하고 폰 화면으로 찍는다. 카메라를 찍을 때마다 다시 맞추지 않는다 (미끄러지는 중간이 그대로 보인다).
    /// 사람과 리뷰어가 볼 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class ExpansionFeelCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string EconomySectionId = "economy";
        private const string PngExtension = ".png";
        private const string FarmFilePrefix = "m11_r1_reveal_";
        private const string RanchFilePrefix = "m11_r1_arrive_level";
        private const string RoadFilePrefix = "m11_r1_road_";
        private const string LevelWord = "_level";
        private const string SmallWord = "16x9";
        private const string WideWord = "19x9";
        private const string EastWord = "_east";
        private const string WestWord = "_west";
        private const string FrameWord = "_f";
        private const string FrameFormat = "D3";

        private const int FarmCoins = 8000;
        private const int RanchCoins = 12000;
        private const int NothingHarvested = 0;
        private const int FirstDay = 1;
        private const int StartDay = 2;
        private const int NoonMinute = 720;
        private const float FrameSeconds = 1f / 60f;

        // 산 프레임을 0 으로 세어 찍는 프레임들. 60 fps 라 6 프레임이 0.1 초다.
        private static readonly int[] s_farmFrames = { 0, 2, 4, 6, 8, 11, 14, 18, 23, 29, 36, 48, 62, 76 };
        private static readonly int[] s_ranchFrames = { 0, 4, 8, 12, 16, 21, 26, 32, 40, 50, 62, 76, 92, 110 };

        // 큰길을 걷는 동안 찍는 프레임 (15 프레임이 한 칸이다) 과, 서쪽으로 걷기 시작하는 칸 (연못 아래).
        private static readonly int[] s_roadFrames = { 0, 15, 30, 45, 60, 75, 90, 105 };
        private const int WinterDay = 85;

        private readonly Vector2Int _belowFarmSign = new Vector2Int(15, 8);
        private readonly Vector2Int _eastOnRoad = new Vector2Int(22, 8);
        private readonly Vector2Int _leftOfRanchSign = new Vector2Int(10, 10);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator Capture_FarmReveal_FramesAfterBuyingEachLevel([Values(SeededDay, WinterDay)] int day)
        {
            string directory = RequireCaptureDirectory();
            yield return LoadGameOnDay(
                false, day, NoonMinute, FarmRegionId, _belowFarmSign,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(FarmCoins));
            string season = Seasons.GetSeason(day).ToString();
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            yield return view.Settle(false);
            Time.captureDeltaTime = FrameSeconds;
            for (int level = 1; level <= Farm.MaxLevel; level++)
            {
                StandFacing(_belowFarmSign, Vector2Int.up);
                yield return null;
                yield return null;
                string prefix = FarmFilePrefix + season + LevelWord + level;
                view.SaveAsIs(Path.Combine(directory, prefix + "_before" + PngExtension));
                Assert.IsTrue(Farm.BuyExpansion(), level + " 단계를 사지 못했다");
                yield return ShootFrames(view, directory, prefix, s_farmFrames);
                yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "넓어졌다는 알림이 사라짐");
            }

            view.End();
        }

        [UnityTest]
        public IEnumerator Capture_FarmRoad_FramesWhileWalkingEastAndWest([Values(false, true)] bool isWide)
        {
            // 표지판 아래에서 동쪽으로, 연못 아래에서 서쪽으로 큰길을 걷는다. 카메라가 밭을 놓고 잡는 동안의 화면이다 (S8 은 여기서 휙 돌았다).
            string directory = RequireCaptureDirectory();
            yield return LoadGameOnDay(
                false, SeededDay, NoonMinute, FarmRegionId, _belowFarmSign,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(FarmCoins));
            PhoneView view = isWide
                ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight)
                : PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            yield return view.Settle(false);
            Time.captureDeltaTime = FrameSeconds;
            string prefix = RoadFilePrefix + (isWide ? WideWord : SmallWord);

            StandFacing(_belowFarmSign, Vector2Int.right);
            yield return null;
            yield return null;
            HoldStick(Vector2.right);
            yield return ShootFrames(view, directory, prefix + EastWord, s_roadFrames);
            ReleaseStick();

            StandFacing(_eastOnRoad, Vector2Int.left);
            yield return view.Settle(false);
            yield return null;
            HoldStick(Vector2.left);
            yield return ShootFrames(view, directory, prefix + WestWord, s_roadFrames);
            ReleaseStick();
            view.End();
        }

        [UnityTest]
        public IEnumerator Capture_RanchArrival_FramesAfterBuyingEachLevel()
        {
            string directory = RequireCaptureDirectory();
            string yesterday = PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0);
            yield return LoadWild(
                false, PlayModeTestHelpers.RanchRegionId, _leftOfRanchSign, StartDay, NoonMinute, null,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, PlayModeTestHelpers.RanchJson(yesterday, yesterday, yesterday),
                EconomySectionId, PlayModeTestHelpers.EconomyJson(RanchCoins));
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            yield return view.Settle(false);
            Time.captureDeltaTime = FrameSeconds;
            for (int level = 1; level <= Ranch.MaxLevel; level++)
            {
                StandFacing(_leftOfRanchSign, Vector2Int.right);
                yield return null;
                yield return null;
                Assert.IsTrue(Ranch.BuyExpansion(), level + " 단계를 사지 못했다");
                yield return ShootFrames(view, directory, RanchFilePrefix + level, s_ranchFrames);
                yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "넓어졌다는 알림이 사라짐");
            }

            view.End();
        }

        // frames 의 프레임마다 (산 프레임이 0) 지금 그대로의 화면을 남긴다.
        private static IEnumerator ShootFrames(PhoneView view, string directory, string prefix, int[] frames)
        {
            int frame = 0;
            for (int i = 0; i < frames.Length; i++)
            {
                while (frame < frames[i])
                {
                    yield return null;
                    frame++;
                }

                view.SaveAsIs(Path.Combine(directory, prefix + FrameWord + frames[i].ToString(FrameFormat) + PngExtension));
            }
        }

        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없어(-nographics) 그릴 수 없다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
