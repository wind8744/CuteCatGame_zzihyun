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
    /// 넓어지는 순간을 이어진 프레임으로 남긴다 (M11 S8): 밭을 산 뒤 덮개가 걷히는 모습과 그동안의 카메라, 축사를 산 뒤 새 동물이 나타나는 모습.
    /// 시간은 60 fps 로 고정하고 폰 화면(16:9)으로 찍는다. 카메라를 찍을 때마다 다시 맞추지 않는다 (미끄러지는 중간이 그대로 보인다).
    /// 사람과 리뷰어가 볼 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class ExpansionFeelCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string EconomySectionId = "economy";
        private const string PngExtension = ".png";
        private const string FarmFilePrefix = "m11_s8_reveal_level";
        private const string RanchFilePrefix = "m11_s8_arrive_level";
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
        private static readonly int[] s_farmFrames = { 0, 3, 8, 14, 20, 28, 38, 60, 100 };
        private static readonly int[] s_ranchFrames = { 0, 4, 9, 14, 19, 25, 34, 48 };

        private readonly Vector2Int _belowFarmSign = new Vector2Int(15, 8);
        private readonly Vector2Int _leftOfRanchSign = new Vector2Int(10, 11);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator Capture_FarmReveal_FramesAfterBuyingEachLevel()
        {
            string directory = RequireCaptureDirectory();
            yield return LoadGameOnDay(
                false, SeededDay, NoonMinute, FarmRegionId, _belowFarmSign,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(FarmCoins));
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            yield return view.Settle(false);
            Time.captureDeltaTime = FrameSeconds;
            for (int level = 1; level <= Farm.MaxLevel; level++)
            {
                StandFacing(_belowFarmSign, Vector2Int.up);
                yield return null;
                yield return null;
                view.SaveAsIs(Path.Combine(directory, FarmFilePrefix + level + "_before" + PngExtension));
                Assert.IsTrue(Farm.BuyExpansion(), level + " 단계를 사지 못했다");
                yield return ShootFrames(view, directory, FarmFilePrefix + level, s_farmFrames);
                yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "넓어졌다는 알림이 사라짐");
            }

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
