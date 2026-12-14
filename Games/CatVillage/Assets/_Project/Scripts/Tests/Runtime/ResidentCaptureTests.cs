using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 아침의 주민 셋, 대사 창, 선물의 반응, 저녁의 자리를 PNG 로 남긴다. 사람이 색과 배치를 눈으로 확인할 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class ResidentCaptureTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string PumpkinItemId = "Pumpkin";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";

        // 선물 가방에 든 수확물의 수.
        private const int CarriedPumpkinCount = 2;
        private const int CarriedCatnipCount = 1;
        private const int CarriedCarrotCount = 1;

        private const int FirstDay = 1;
        private const int SecondDay = 2;

        // 일어나는 시각과, 세 마리가 다 저녁 자리에 있는 시각 (18:30).
        private const int WakeMinute = 360;
        private const int EveningMinute = 1110;

        private const string VillageMorningFileName = "m5-village-morning.png";
        private const string DialogueFileName = "m5-dialogue.png";
        private const string GiftFileName = "m5-gift.png";
        private const string VillageEveningFileName = "m5-village-evening.png";
        private const string DialogueBesideFileName = "m10c-dialogue-beside.png";

        // Village 의 스폰 Start.
        private readonly Vector2Int _start = new Vector2Int(7, 2);

        // 아침의 Nabi·Kkami (32, 16), (34, 16) 가 한 화면에 드는 칸과, 저녁의 Mochi·Kkami (12, 12), (12, 8) 가 드는 칸.
        // 지도를 넓힌 뒤(M10b S4g)로는 세 마리가 한 화면에 들지 않는다.
        private readonly Vector2Int _morningView = new Vector2Int(33, 15);
        private readonly Vector2Int _eveningView = new Vector2Int(12, 11);

        // Mochi 의 아침 칸 (8, 16) 의 오른쪽. 선물을 건넬 때 서는 칸이다.
        private readonly Vector2Int _mochiMorning = new Vector2Int(8, 16);
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        // Mochi 에게서 세 칸 오른쪽. 여기서 탭하면 창 뒤에서 걸어온다.
        private readonly Vector2Int _farFromMochi = new Vector2Int(11, 16);

        [UnityTest]
        public IEnumerator Capture_ResidentScreens_SavesWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);

            // 시각을 정해 찍으므로 [정지] 다. 패널은 실제 시간으로 돈다. 테스트가 연 창은 버튼으로 닫는다.

            // 아침: 세 마리가 집 앞에 서 있다.
            yield return LoadGameFrozen();
            StandAt(_morningView);
            yield return null;
            SaveShot(directory, VillageMorningFileName);

            // 대사 창: 이름, 대사, 호감도.
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            yield return null;
            SaveShot(directory, DialogueFileName);
            yield return CloseDialogue();

            // 선물: 아주 좋아하는 것을 받은 반응.
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedPumpkinCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCatnipCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCarrotCount));
            yield return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _start, bag, null);
            StandAt(_rightOfMochi);
            SelectItem(PumpkinItemId);
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            yield return GiveInDialogue();
            Assert.AreEqual(CarriedPumpkinCount - 1, Bag.CountOf(PumpkinItemId), "선물한 것이 하나 줄지 않았다");
            yield return null;
            SaveShot(directory, GiftFileName);
            yield return CloseDialogue();

            // 저녁: 날짜를 바꿔 세 마리를 저녁 자리에 놓는다 (같은 날이면 [정지] 라 걷지 못하고 제자리다).
            Cycle.SetTime(SecondDay, EveningMinute);
            StandAt(_eveningView);
            yield return null;
            SaveShot(directory, VillageEveningFileName);
        }

        [UnityTest]
        public IEnumerator Capture_DialogueAfterWalkingBeside_SavesWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);

            // 탭한 프레임에 창이 뜨고 고양이가 창 뒤에서 주민 옆까지 걸어와 서로 본다 (M10c S2). 걸어야 하므로 [정지] 가 아니다.
            yield return LoadGame();
            StandAt(_farFromMochi);
            Assert.IsTrue(UseCell(_mochiMorning), "주민 동작이 받아들여지지 않았다");
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 주민 옆에 도착함");
            Assert.AreEqual(_rightOfMochi, PlayerCell, "주민 옆 칸에 서지 않았다");
            yield return null;
            SaveShot(directory, DialogueBesideFileName);
            yield return CloseDialogue();
        }

        // UI 를 포함해 기본 크기로 찍는다.
        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
