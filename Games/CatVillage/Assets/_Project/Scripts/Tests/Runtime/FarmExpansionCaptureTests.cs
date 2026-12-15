using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 밭 넓히기의 화면을 PNG 로 남긴다 (M11 S3): 계절마다의 잠긴 칸의 덮개, 0·1·2 단계의 밭, 표지판과 동작 버튼, 확인 창 (넉넉할 때, 모자랄 때, 두 언어).
    /// 사람이 덮개가 계절 그림과 맞는지, 사기 전후가 어떻게 달라지는지 눈으로 볼 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class FarmExpansionCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string PngExtension = ".png";

        private const string FieldFilePrefix = "m11_s3_field_";
        private const string SignFilePrefix = "m11_s3_sign_";
        private const string ConfirmFilePrefix = "m11_s3_confirm_";
        private const string NoticeFileName = "m11_s3_notice_ko.png";
        private const string LevelWord = "_level";
        private const string BagFullWord = "bagfull_";

        private const int FirstPrice = PlayModeTestHelpers.FarmFirstPrice;
        private const int SecondPrice = PlayModeTestHelpers.FarmSecondPrice;
        private const int ShortCoins = 1500;
        private const int NothingHarvested = 0;
        private const int NoonMinute = 720;

        // 계절의 첫날들 (한 계절은 28 일).
        private const int FirstSummerDay = 29;
        private const int FirstAutumnDay = 57;
        private const int FirstWinterDay = 85;

        // 표지판을 쓰는 자리 (큰길에서 위를 본다) 와, 밭 전체가 보이는 자리 (밭 아래 큰길의 가운데).
        private readonly Vector2Int _belowSign = new Vector2Int(15, 8);
        private readonly Vector2Int _belowField = new Vector2Int(10, 8);

        [UnityTest]
        public IEnumerator Capture_FieldAndSign_EveryLevelAndSeason()
        {
            string directory = RequireCaptureDirectory();

            // 재화는 두 단계를 다 살 만큼. 시각을 직접 정해 찍으므로 [정지] 로 불러온다.
            yield return LoadFarm(FirstPrice + SecondPrice);

            // 0 단계: 네 계절의 덮개. 계절의 풀·나무와 덮개가 한 화면에 있다.
            yield return ShootField(directory, SeededDay, Season.Spring);
            yield return ShootField(directory, FirstSummerDay, Season.Summer);
            yield return ShootField(directory, FirstAutumnDay, Season.Autumn);
            yield return ShootField(directory, FirstWinterDay, Season.Winter);
            yield return ShootSign(directory, FirstAutumnDay, Season.Autumn);
            yield return ShootSign(directory, SeededDay, Season.Spring);

            // 1 단계와 2 단계: 네 계절 (M11 S8). 사는 길 그대로 (값을 치른다) 넓힌다.
            for (int level = 1; level <= Farm.MaxLevel; level++)
            {
                Cycle.SetTime(SeededDay, NoonMinute);
                Assert.IsTrue(Farm.BuyExpansion(), level + " 단계를 사지 못했다");
                yield return LetExpansionCuesFinish();
                yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "넓어졌다는 알림이 사라짐");
                yield return ShootField(directory, SeededDay, Season.Spring);
                yield return ShootField(directory, FirstSummerDay, Season.Summer);
                yield return ShootField(directory, FirstAutumnDay, Season.Autumn);
                yield return ShootField(directory, FirstWinterDay, Season.Winter);
                yield return ShootSign(directory, SeededDay, Season.Spring);
            }
        }

        [UnityTest]
        public IEnumerator Capture_ConfirmWindow_EnoughAndShortInBothLocales()
        {
            string directory = RequireCaptureDirectory();
            string[] codes = { EnglishCode, KoreanCode };

            // 재화가 모자란 창 (첫 버튼이 꺼지고 모자란 수가 보인다).
            yield return LoadFarm(ShortCoins);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return OpenConfirm(confirm);
                Assert.IsFalse(confirm.IsPrimaryInteractable, "전제: 모자란 창");
                SaveShot(directory, ConfirmFilePrefix + "short_" + code + PngExtension, true);
                PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            }

            // 재화가 넉넉한 창, 그리고 산 직후의 알림.
            SelectLocale(EnglishCode);
            yield return LoadFarm(FirstPrice);
            confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return OpenConfirm(confirm);
                Assert.IsTrue(confirm.IsPrimaryInteractable, "전제: 넉넉한 창");
                SaveShot(directory, ConfirmFilePrefix + "enough_" + code + PngExtension, true);
                if (code == KoreanCode)
                {
                    break;
                }

                PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            }

            // 한국어 창에서 사고, 그 알림을 찍는다. 앞의 캡처로 길어진 프레임이 알림의 남은 시간을 깎지 않게 뜬 직후에 찍는다.
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "넓히기로 창이 닫힘");
            Assert.IsTrue(Notice.IsVisible, "알림을 찍기 전에 사라졌다");
            SaveShot(directory, NoticeFileName, true);
            SelectLocale(EnglishCode);
        }

        [UnityTest]
        public IEnumerator Capture_ConfirmWindow_GiftDoesNotFitInBothLocales()
        {
            string directory = RequireCaptureDirectory();
            string[] codes = { EnglishCode, KoreanCode };

            // 재화는 넉넉한데 덤으로 받을 씨앗이 가방에 들어가지 않는 창 (M11 R2): 값 아래에 까닭이 있고 첫 버튼이 꺼진다.
            yield return LoadGameOnDay(
                true, SeededDay, NoonMinute, FarmRegionId, _belowSign,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(FirstPrice));
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return OpenConfirm(confirm);
                Assert.IsFalse(confirm.IsPrimaryInteractable, "전제: 덤이 들어가지 않는 창");
                SaveShot(directory, ConfirmFilePrefix + BagFullWord + code + PngExtension, true);
                PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            }

            SelectLocale(EnglishCode);
        }

        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        // 넓히지 않은 밭과 그 재화를 심고 표지판 아래에서 [정지] 로 켠다.
        private IEnumerator LoadFarm(int coins)
        {
            return LoadGameOnDay(
                true, SeededDay, NoonMinute, FarmRegionId, _belowSign,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(coins));
        }

        // 그 날의 낮에, 밭 아래 큰길의 가운데에서 UI 없이 밭 전체를 찍는다.
        private IEnumerator ShootField(string directory, int day, Season season)
        {
            Cycle.SetTime(day, NoonMinute);
            StandFacing(_belowField, Vector2Int.up);
            yield return null;
            yield return null;
            SaveShot(directory, FieldFilePrefix + season + LevelWord + Farm.Level + PngExtension, false);
        }

        // 그 날의 낮에, 표지판 아래에서 위를 보고 UI 와 함께 찍는다 (동작 버튼의 그림과 대상 꺾쇠가 보인다).
        private IEnumerator ShootSign(string directory, int day, Season season)
        {
            Cycle.SetTime(day, NoonMinute);
            StandFacing(_belowSign, Vector2Int.up);
            yield return null;
            yield return null;
            SaveShot(directory, SignFilePrefix + season + LevelWord + Farm.Level + PngExtension, true);
        }

        // 넓어지는 순간의 연출 (걷히는 덮개, 나타나는 동물) 은 게임 시간으로 돈다. [정지] 에서는 끝나지 않으므로 잠깐 시간을 흘려 다 끝낸 뒤에 찍는다.
        private static IEnumerator LetExpansionCuesFinish()
        {
            ExpansionCues cues = Object.FindAnyObjectByType<ExpansionCues>();
            Assert.IsNotNull(cues, "게임 씬에 ExpansionCues 가 없다");
            Time.timeScale = 1f;
            yield return PlayModeTestHelpers.WaitUntil(() => !cues.IsBusy, "넓어지는 연출이 끝남");
            Time.timeScale = 0f;
        }

        private IEnumerator OpenConfirm(ModalPanel confirm)
        {
            StandFacing(_belowSign, Vector2Int.up);
            yield return null;
            Assert.IsTrue(Act(), "표지판의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "넓히기 확인 창이 열림");
            yield return null;
        }

        private static void SaveShot(string directory, string fileName, bool includeUi)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, includeUi);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
