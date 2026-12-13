using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 대사 창의 "주기" 버튼(M10c R1)을 영어·한국어로 PNG 로 남긴다: 수확물을 들고 말을 건 창(주기 버튼과 든 것의 그림), 주기를 누른 뒤의 고마움 대사.
    /// 사람이 눈으로 글자 넘침과 자리를 볼 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class GiftCaptureTests : SceneTestBase
    {
        private const string EnglishPrefix = "m10c-r1-en-";
        private const string KoreanPrefix = "m10c-r1-ko-";
        private const string OfferFileName = "dialogue-give.png";
        private const string GivenFileName = "dialogue-given.png";
        private const string VillageRegionId = "Village";
        private const string PumpkinItemId = "Pumpkin";
        private const int CarriedPumpkinCount = 2;
        private const int FirstDay = 1;
        private const int WakeMinute = 360;

        // Village 의 스폰 Start 와, Mochi 의 아침 칸 바로 오른쪽.
        private readonly Vector2Int _start = new Vector2Int(7, 2);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        [UnityTest]
        public IEnumerator Capture_GiveButton_InEnglish()
        {
            string directory = RequireDirectory();
            yield return CaptureAll(directory, EnglishPrefix);
        }

        [UnityTest]
        public IEnumerator Capture_GiveButton_InKorean()
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return CaptureAll(directory, KoreanPrefix);
        }

        private IEnumerator CaptureAll(string directory, string prefix)
        {
            string bag = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedPumpkinCount));
            yield return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _start, bag, null);
            StandAt(_rightOfMochi);
            SelectItem(PumpkinItemId);

            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            Assert.IsTrue(DialoguePanel.IsSecondaryShown, "수확물을 들었는데 주기 버튼이 없다");
            yield return null;
            SaveShot(directory, prefix + OfferFileName);

            yield return GiveInDialogue();
            yield return null;
            SaveShot(directory, prefix + GivenFileName);
            yield return CloseDialogue();
        }

        private static string RequireDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
