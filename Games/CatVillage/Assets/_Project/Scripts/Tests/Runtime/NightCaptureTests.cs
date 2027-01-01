using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 정산 때의 밤 (M10h S8c: 푸른 곱하기와 침대 곁의 달빛) 을 남긴다: 세 털색 × 화면 셋 × 두 손 × 집 둘의 실제 잠의 흐름과, 밤이 걷히는 알파의 다섯 걸음.
    /// 정산의 글과 줄의 배치는 SummaryCaptureTests, 내려앉고 깨는 틀은 BedSleepCaptureTests 가 남긴다.
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class NightCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10h-s8c-night-";
        private const string PngExtension = ".png";
        private const string FurSectionId = "fur";
        private const int ExpandedLevel = 1;

        // 밤이 걷히는 도중의 묶음의 알파. 1 이 다 덮인 밤, 0 이 낮이다.
        private static readonly float[] s_fadeAlphas = { 1f, 0.75f, 0.5f, 0.25f, 0f };

        private readonly Vector2Int _elsewhere = new Vector2Int(5, 3);

        [UnityTest]
        public IEnumerator Capture_Night(
            [Values("CheeseTabby", "Tuxedo", "GreyTabby")] string fur,
            [ValueSource(typeof(SummaryPanelTests), nameof(SummaryPanelTests.Screens))] Vector3Int screen,
            [Values(false, true)] bool isMirrored,
            [Values(0, ExpandedLevel)] int level)
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return LoadHome(
                false, _elsewhere, null, FurSectionId, FurJson(fur), PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(level));
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return Settle(view, screen, isMirrored);
                RequestSleep(true);
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
                yield return null;
                Assert.IsTrue(Night.HasMoonlight, "침대 곁에 달빛이 없다");
                view.Save(Path.Combine(directory, FilePrefix + fur + "-" + screen.x + (isMirrored ? "-left" : "-right") + "-home" + level + PngExtension));
                yield return DismissSummary();
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_Fade([Values("CheeseTabby", "Tuxedo", "GreyTabby")] string fur)
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return LoadHome(false, _elsewhere, null, FurSectionId, FurJson(fur));
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return Settle(view, new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0), false);
                RequestSleep(true);
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
                yield return null;

                // 밤의 층만 걷는다 (HUD 는 꺼진 채다): 같은 방이 밤에서 낮으로 가는 색의 길만 본다.
                var group = Night.GetComponent<CanvasGroup>();
                foreach (float alpha in s_fadeAlphas)
                {
                    group.alpha = alpha;
                    string step = Mathf.RoundToInt(alpha * 100f).ToString("000", CultureInfo.InvariantCulture);
                    view.Save(Path.Combine(directory, FilePrefix + "fade-" + fur + "-" + step + PngExtension));
                }

                group.alpha = 1f;
                yield return DismissSummary();
            }
            finally
            {
                view.End();
            }
        }

        private static IEnumerator Settle(PhoneView view, Vector3Int screen, bool isMirrored)
        {
            yield return view.Settle(screen.z != 0);
            Object.FindAnyObjectByType<HudMirror>().SetMirrored(isMirrored);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
            Object.FindAnyObjectByType<CameraFollow>().SnapToTarget();
        }

        private static string FurJson(string furId)
        {
            return "{\"_furId\":\"" + furId + "\"}";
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
    }
}
