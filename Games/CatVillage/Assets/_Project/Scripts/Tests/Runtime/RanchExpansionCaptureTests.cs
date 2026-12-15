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
    /// 사람과 리뷰어가 보는 화면을 남긴다 (M11 S4): 축사의 단계 0·1·2 의 목장 (봄과 가을, 지역을 통째로), 표지판 앞에 선 화면,
    /// 넓히기 확인 창 (재화가 넉넉한 때와 모자란 때, 두 언어), 다 넓힌 뒤의 닭의 마당과 소의 풀밭. CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class RanchExpansionCaptureTests : SceneTestBase
    {
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string EconomySectionId = "economy";
        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string PngExtension = ".png";

        private const string RanchFilePrefix = "m11_s4_ranch_";
        private const string SignFilePrefix = "m11_s4_sign_";
        private const string ConfirmFilePrefix = "m11_s4_confirm_";
        private const string YardFilePrefix = "m11_s4_yard_";
        private const string NoticeFileName = "m11_s4_notice_ko.png";
        private const string LevelWord = "_level";

        private const int FirstPrice = PlayModeTestHelpers.RanchFirstPrice;
        private const int SecondPrice = PlayModeTestHelpers.RanchSecondPrice;
        private const int ShortCoins = 2500;
        private const int FirstDay = 1;
        private const int StartDay = 2;
        private const int NoonMinute = 720;
        private const int FirstAutumnDay = 57;
        private const int AllAnimalCount = 8;

        // 지역을 통째로 찍는 크기 (칸마다 픽셀) 와, 위 가장자리의 나무가 솟는 만큼 더 찍는 높이 (칸).
        private const int WholePixelsPerUnit = 60;
        private const float TopMargin = 2f;
        private const int DepthBits = 24;
        private const float Half = 0.5f;

        // 표지판을 쓰는 자리 (왼쪽에서 오른쪽을 본다), 닭의 마당과 소의 풀밭이 보이는 자리.
        private readonly Vector2Int _leftOfSign = new Vector2Int(10, 10);
        private readonly Vector2Int _chickenYard = new Vector2Int(7, 10);
        private readonly Vector2Int _cowPasture = new Vector2Int(18, 7);

        [UnityTest]
        public IEnumerator Capture_Ranch_EveryLevelInSpringAndAutumn()
        {
            string directory = RequireCaptureDirectory();

            // 재화는 두 단계를 다 살 만큼. 있는 동물은 전부 어제 돌봤다: 오늘 산출물이 놓여 있다.
            yield return LoadBarn(FirstPrice + SecondPrice);
            for (int level = 0; level <= Ranch.MaxLevel; level++)
            {
                if (level > 0)
                {
                    Cycle.SetTime(StartDay, NoonMinute);
                    Assert.IsTrue(Ranch.BuyExpansion(), level + " 단계를 사지 못했다");
                    yield return LetExpansionCuesFinish();
                    yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "넓어졌다는 알림이 사라짐");
                }

                yield return ShootRanch(directory, StartDay, Season.Spring);
                yield return ShootRanch(directory, FirstAutumnDay, Season.Autumn);
                if (level < Ranch.MaxLevel)
                {
                    yield return ShootSign(directory);
                }
            }

            // 다 넓힌 목장을 화면 그대로 (UI 와 함께): 닭 넷의 마당과 소 넷의 풀밭. 몇 마리는 오늘 돌봐 하트가 보인다.
            Cycle.SetTime(StartDay, NoonMinute);
            Assert.AreEqual(AllAnimalCount, Ranch.AnimalCount, "전제: 여덟 마리");
            Assert.IsTrue(Ranch.Tend(0));
            Assert.IsTrue(Ranch.Tend(AllAnimalCount - 1));
            yield return ShootYard(directory, _chickenYard, "chickens");
            yield return ShootYard(directory, _cowPasture, "cows");
        }

        [UnityTest]
        public IEnumerator Capture_ConfirmWindow_EnoughAndShortInBothLocales()
        {
            string directory = RequireCaptureDirectory();
            string[] codes = { EnglishCode, KoreanCode };

            // 재화가 모자란 창 (첫 버튼이 꺼지고 모자란 수가 보인다).
            yield return LoadBarn(ShortCoins);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return OpenConfirm(confirm);
                Assert.IsFalse(confirm.IsPrimaryInteractable, "전제: 모자란 창");
                SaveShot(directory, ConfirmFilePrefix + "short_" + code + PngExtension);
                PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            }

            // 재화가 넉넉한 창, 그리고 산 직후의 알림.
            SelectLocale(EnglishCode);
            yield return LoadBarn(FirstPrice);
            confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return OpenConfirm(confirm);
                Assert.IsTrue(confirm.IsPrimaryInteractable, "전제: 넉넉한 창");
                SaveShot(directory, ConfirmFilePrefix + "enough_" + code + PngExtension);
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
            SaveShot(directory, NoticeFileName);
            SelectLocale(EnglishCode);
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

        // 넓히지 않은 축사와 그 재화를 심고, 되살린 목장의 표지판 왼쪽에서 [정지] 로 켠다 (날 2 의 낮). 처음부터 있는 세 마리는 어제 돌봤다.
        private IEnumerator LoadBarn(int coins)
        {
            string yesterday = PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0);
            return LoadWild(
                true, PlayModeTestHelpers.RanchRegionId, _leftOfSign, StartDay, NoonMinute, null,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, PlayModeTestHelpers.RanchJson(yesterday, yesterday, yesterday),
                EconomySectionId, PlayModeTestHelpers.EconomyJson(coins));
        }

        // 그 날의 낮에 UI 없이 목장을 통째로 찍는다. 고양이는 표지판 왼쪽에 둔다.
        private IEnumerator ShootRanch(string directory, int day, Season season)
        {
            Cycle.SetTime(day, NoonMinute);
            StandFacing(_leftOfSign, Vector2Int.left);
            yield return null;
            yield return null;
            RenderWholeRegion(Path.Combine(directory, RanchFilePrefix + season + LevelWord + Ranch.Level + PngExtension));
        }

        // 봄의 낮에, 표지판 왼쪽에서 오른쪽을 보고 UI 와 함께 찍는다 (동작 버튼의 그림과 대상 꺾쇠가 보인다).
        private IEnumerator ShootSign(string directory)
        {
            Cycle.SetTime(StartDay, NoonMinute);
            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            yield return null;
            SaveShot(directory, SignFilePrefix + LevelWord + Ranch.Level + PngExtension);
        }

        // 그 자리에 서서 화면 그대로 찍는다.
        private IEnumerator ShootYard(string directory, Vector2Int stand, string name)
        {
            StandFacing(stand, Vector2Int.down);
            yield return null;
            yield return null;
            StandAt(stand);
            yield return null;
            SaveShot(directory, YardFilePrefix + name + PngExtension);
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
            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "표지판의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "넓히기 확인 창이 열림");
            yield return null;
        }

        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        // 카메라를 잠시 지역 전체가 보이는 자리·크기로 옮겨 그리고 되돌린다. 따라가기는 그동안 끈다 (VillageArtCaptureTests 와 같은 방식).
        private void RenderWholeRegion(string path)
        {
            Bounds bounds = World.CurrentRegion.WorldBounds;
            bounds.Expand(new Vector3(0f, TopMargin, 0f));
            int width = Mathf.RoundToInt(bounds.size.x * WholePixelsPerUnit);
            int height = Mathf.RoundToInt(bounds.size.y * WholePixelsPerUnit);

            Camera camera = Camera.main;
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            Vector3 position = camera.transform.position;
            float size = camera.orthographicSize;
            follow.enabled = false;

            var renderTexture = new RenderTexture(width, height, DepthBits);
            RenderTexture previousActive = RenderTexture.active;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, position.z);
            camera.orthographicSize = bounds.size.y * Half;
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            camera.transform.position = position;
            camera.orthographicSize = size;
            follow.enabled = true;
            Object.Destroy(texture);
            renderTexture.Release();
            Object.Destroy(renderTexture);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
