using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 접는 핫바(M10c S5)의 접힘·펼침과 화면 아래로 내린 대사 창을 영어·한국어로 PNG 로 남긴다. 사람이 눈으로 볼 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class HotbarCaptureTests : SceneTestBase
    {
        private const string EnglishPrefix = "m10c-en-";
        private const string KoreanPrefix = "m10c-ko-";
        private const string CollapsedFileName = "hotbar-collapsed.png";
        private const string ExpandedFileName = "hotbar-expanded.png";
        private const string DialogueFileName = "dialogue-beside.png";

        // 고른 칸: 캣닢 씨앗 (수량이 보이는 칸).
        private const int SeedSlotIndex = 2;

        // Mochi 의 아침 칸 (8, 16) 의 오른쪽 옆 칸.
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        [UnityTest]
        public IEnumerator Capture_HotbarAndDialogue_InEnglish()
        {
            string directory = RequireDirectory();
            yield return CaptureAll(directory, EnglishPrefix);
        }

        [UnityTest]
        public IEnumerator Capture_HotbarAndDialogue_InKorean()
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return CaptureAll(directory, KoreanPrefix);
        }

        private IEnumerator CaptureAll(string directory, string prefix)
        {
            yield return LoadGameFrozen();
            TapSlot(SeedSlotIndex);

            // 접힘: 길이 가려지지 않는다. 안내가 아래 가운데에 뜬 모습도 함께 본다.
            Services.Get<EventBus>().Publish(new InventoryFull());
            yield return null;
            SaveShot(directory, prefix + CollapsedFileName);

            // 펼침: 지금 든 칸 위의 6 × 2 판.
            ExpandHotbar();
            yield return null;
            SaveShot(directory, prefix + ExpandedFileName);
            Hotbar.Collapse();

            // 대사 창: 옆에 선 두 고양이가 창 위로 보인다.
            StandAt(_rightOfMochi);
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            yield return null;
            SaveShot(directory, prefix + DialogueFileName);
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
