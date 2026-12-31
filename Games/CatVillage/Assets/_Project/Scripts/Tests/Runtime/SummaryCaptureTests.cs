using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 정산 판 (M10h S4) 을 폰 화면 셋 × 두 손 × 두 언어로 남긴다: 쉰 날, 보통 날, 가장 긴 날, 억지 잠, 그동안. 처음 집과 넓힌 집.
    /// 고양이는 실제 잠의 흐름으로 침대에 눕고, 판의 글만 보일 정산으로 바꿔 띄운다. 어두워지고 걷히는 도중의 틀도 남긴다 (세 털색은 BedSleepCaptureTests).
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class SummaryCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10h-s4-summary-";
        private const string PngExtension = ".png";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const int ExpandedLevel = 1;

        // 예를 누른 뒤 (검어지는 0.6 초, 밤이 드러나는 0.3 초) 와 판을 닫은 뒤 (0.4 초) 를 나눠 찍는 때 (초).
        private static readonly float[] s_nightTimes = { 0.3f, 0.55f, 0.75f, 0.85f };
        private static readonly float[] s_morningTimes = { 0.1f, 0.2f, 0.3f };

        private readonly Vector2Int _wakeCell = new Vector2Int(1, 4);
        private readonly Vector2Int _bedCell = new Vector2Int(1, 5);

        [UnityTest]
        public IEnumerator Capture_Contents(
            [ValueSource(typeof(SummaryPanelTests), nameof(SummaryPanelTests.Screens))] Vector3Int screen,
            [Values(false, true)] bool isMirrored,
            [Values(KoreanCode, EnglishCode)] string locale,
            [Values(0, ExpandedLevel)] int level)
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(locale == KoreanCode ? SystemLanguage.Korean : SystemLanguage.English);
            yield return LoadHome(true, _wakeCell, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(level));
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return Settle(view, screen, isMirrored);
                RequestSleep(true);
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
                PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !SummaryPanel.IsOpen, "흐름의 판이 닫힘");
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "흐름이 끝남");

                // 흐름 없이 밤의 방을 다시 만들고 (조작을 잠그고 침대에 눕힌다) 판만 갈아 끼운다.
                Assert.IsTrue(World.CurrentRegion.TryFindInteractable(out Bed bed), "집에 침대가 없다");
                Player.enabled = false;
                Player.GetComponent<CatStateDriver>().SetPictureHidden(true);
                bed.SleepSpot.Show(bed.SleepSpot.Cat.sprite, false);
                Night.Show();
                Night.LightBed(bed.transform.position);
                string prefix = screen.x + (isMirrored ? "-left" : "-right") + "-home" + level + "-" + locale + "-";
                foreach (KeyValuePair<string, DaySummary> summary in Summaries(GameText.CurrentTable()))
                {
                    yield return OpenSummary(summary.Value);
                    Save(view, directory, prefix + summary.Key);
                    yield return CloseSummary();
                }

                Night.Hide();
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_Transition()
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return LoadHome(false, _wakeCell, null);
            PhoneView view = PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight);
            try
            {
                yield return Settle(view, new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1), false);
                StandFacing(_wakeCell, _bedCell - _wakeCell);
                yield return null;
                Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
                yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
                Save(view, directory, "transition-0-confirm");
                PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
                yield return ShootAt(view, directory, "transition-1-night", s_nightTimes);
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
                yield return null;
                Save(view, directory, "transition-2-summary");
                PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
                yield return ShootAt(view, directory, "transition-3-morning", s_morningTimes);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "흐름이 끝남");
                Save(view, directory, "transition-4-awake");
            }
            finally
            {
                view.End();
            }
        }

        // 찍을 정산들. 이름은 파일 이름의 끝에 붙는다.
        private static IEnumerable<KeyValuePair<string, DaySummary>> Summaries(StringTable table)
        {
            yield return Pair("rest", new DaySummary(3, 1290, false));

            var usual = new DaySummary(5, 1290, false);
            AddCounts(usual, table, TextKeys.SummaryLineHarvested, 6, TextKeys.SummaryLineGrew, 4, TextKeys.SummaryLineShipped, 8);
            usual.AddCoinsEarned(320);
            yield return Pair("usual", usual);

            var longest = new DaySummary(28, 1410, false);
            AddCounts(
                longest, table, TextKeys.SummaryLineHarvested, 24, TextKeys.SummaryLineGrew, 26, TextKeys.SummaryLineOutOfSeason, 12,
                TextKeys.SummaryLineForaged, 5, TextKeys.SummaryLineCaught, 4, TextKeys.SummaryLineCollected, 3, TextKeys.SummaryLineShipped, 38,
                TextKeys.SummaryLineBrought, 8, TextKeys.SummaryLineWages, 90, TextKeys.SummaryLineSkipped, 1, TextKeys.SummaryLineAtelierWaiting, 6);
            longest.AddCoinsEarned(12480);
            yield return Pair("longest", longest);

            var forced = new DaySummary(9, 1440, true);
            AddCounts(forced, table, TextKeys.SummaryLineHarvested, 3, TextKeys.SummaryLineGrew, 7);
            yield return Pair("forced", forced);

            DaySummary away = DaySummary.CreateAway(12, 900, 3);
            AddCounts(
                away, table, TextKeys.SummaryLineGrew, 9, TextKeys.SummaryLineShipped, 4, TextKeys.SummaryLineBrought, 12, TextKeys.SummaryLineWages, 30);
            away.AddCoinsEarned(140);
            yield return Pair("away", away);
        }

        private static KeyValuePair<string, DaySummary> Pair(string name, DaySummary summary)
        {
            return new KeyValuePair<string, DaySummary>(name, summary);
        }

        // 글자 키와 수를 번갈아 받는다.
        private static void AddCounts(DaySummary summary, StringTable table, params object[] keysAndCounts)
        {
            for (int i = 0; i < keysAndCounts.Length; i += 2)
            {
                summary.AddCount(GameText.Get(table, (string)keysAndCounts[i]), (int)keysAndCounts[i + 1], 0);
            }
        }

        private static IEnumerator Settle(PhoneView view, Vector3Int screen, bool isMirrored)
        {
            yield return view.Settle(screen.z != 0);
            Object.FindAnyObjectByType<HudMirror>().SetMirrored(isMirrored);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
        }

        private static IEnumerator ShootAt(PhoneView view, string directory, string name, float[] times)
        {
            float start = Time.realtimeSinceStartup;
            foreach (float time in times)
            {
                while (Time.realtimeSinceStartup - start < time)
                {
                    yield return null;
                }

                Save(view, directory, name + "-" + Mathf.RoundToInt(time * 1000f).ToString("000"));
            }
        }

        private static void Save(PhoneView view, string directory, string name)
        {
            view.Save(Path.Combine(directory, FilePrefix + name + PngExtension));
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
