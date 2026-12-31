using System;
using System.Collections;
using System.Threading;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.UI;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>정산 판 (M10h S4) 을 보는 도우미: 판에 뜬 글과 번 재화, 밤의 바탕, 그리고 정산 하나를 실제로 띄워 보는 배치 검사.</summary>
    public abstract partial class SceneTestBase
    {
        /// <summary>제목의 날짜가 가장 넓은 계절 끝 날 (해 8929 의 여름 28일). 다음 계절의 줄도 붙는다.</summary>
        protected const int WidestSeasonEndDay = (8928 * 112) + 56;

        // 판의 위아래에 비워 두는 여백, 글자를 비교할 때 봐주는 오차 (캔버스 단위. 빌더의 값과 같다).
        private const float SummaryScreenMargin = 24f;
        private const float SummaryTolerance = 0.5f;
        private const int MaxLeadLines = 2;

        // 판의 줄들의 이름, 위에서 아래로.
        private static readonly string[] s_summaryRowNames = { "Title", "Lead", "Coins", "Divider", "Body", "Gift", "Hint" };

        /// <summary>정산 판의 글을 채우는 컴포넌트.</summary>
        protected DaySummaryPanel SummaryWindow { get; private set; }

        /// <summary>정산 판의 바탕: 어두운 방과 꺼진 HUD.</summary>
        protected NightBackdrop Night { get; private set; }

        /// <summary>
        /// 정산 판에 보이는 글, 위에서 아래로: 첫 줄, 그 아래의 줄들, 받은 선물의 한 줄 (받은 밤에만. 판에서는 줄들과 떨어진 그림 옆의 제 줄이다, SummaryGift).
        /// 제목과 번 재화 (SummaryCoins) 는 빠진다.
        /// </summary>
        protected string SummaryText
        {
            get
            {
                string text = SummaryWindow.LeadText;
                text += SummaryPanel.BodyText.Length > 0 ? "\n" + SummaryPanel.BodyText : string.Empty;
                text += SummaryGift.Length > 0 ? "\n" + SummaryGift : string.Empty;
                return text;
            }
        }

        /// <summary>정산 판의 선물 줄의 글. 받은 것이 없으면 빈 문자열이다.</summary>
        protected string SummaryGift => SummaryWindow.GiftText;

        /// <summary>정산 판의 번 재화 ("+50"). 번 것이 없으면 빈 문자열이다.</summary>
        protected string SummaryCoins => SummaryWindow.CoinsText;

        private void FindSummary()
        {
            SummaryPanel = PlayModeTestHelpers.FindPanel(HudCanvasName, DaySummaryName);
            SummaryWindow = SummaryPanel.GetComponent<DaySummaryPanel>();
            Assert.IsNotNull(SummaryWindow, DaySummaryName + " 에 DaySummaryPanel 이 없다. 월드 빌더를 다시 돌린다");
            Night = Object.FindAnyObjectByType<NightBackdrop>(FindObjectsInactive.Include);
            Assert.IsNotNull(Night, "게임 씬에 NightBackdrop 이 없다. 월드 빌더를 다시 돌린다");
        }

        /// <summary>정산이 끝난 뒤나 흐름이 도중에 끝난 뒤: 검은 막도 밤도 남지 않고 HUD 가 다 보인다.</summary>
        protected void AssertNightIsOver()
        {
            Assert.AreEqual(0f, FaderAlpha, "검은 막이 남았다");
            Assert.IsFalse(Night.IsShown, "밤의 어둠이 남았다");
            Assert.AreEqual(1f, Night.HudAlpha, "HUD 가 꺼진 채다");
        }

        /// <summary>
        /// 줄들의 글 ("Harvested: 792\nWages: 3") 로 정산을 만든다. 억지 잠이거나 그동안이고, 끝난 날은 제목이 가장 넓은 계절 끝 날이라 계절의 줄이 저절로 붙는다.
        /// </summary>
        protected static DaySummary CreateWidestSummary(bool isAway, string lines, int coins)
        {
            DaySummary summary = isAway
                ? DaySummary.CreateAway(WidestSeasonEndDay, 600, 44)
                : new DaySummary(WidestSeasonEndDay, 1440, true);
            if (lines.Length > 0)
            {
                foreach (string line in lines.Split('\n'))
                {
                    string[] parts = line.Split(new[] { ": " }, StringSplitOptions.None);
                    summary.AddLine(parts[0], parts.Length > 1 ? parts[1] : null);
                }
            }

            if (coins > 0)
            {
                summary.AddCoinsEarned(coins);
            }

            return summary;
        }

        /// <summary>그 정산을 실제로 띄우고 (지금 언어, 지금 화면) 배치를 본 뒤 닫는다.</summary>
        protected IEnumerator AssertSummaryFits(DaySummary summary)
        {
            yield return OpenSummary(summary);
            AssertSummaryLayout();
            yield return CloseSummary();
        }

        /// <summary>흐름 없이 정산 판만 띄우고, 한 번 그려질 때까지 기다린다.</summary>
        protected IEnumerator OpenSummary(DaySummary summary)
        {
            SummaryWindow.ShowAsync(summary, PlayModeTestHelpers.FindLoadedAsset<DaySettings>().ClockStepMinutes, Seasons.DaysPerSeason, CancellationToken.None);
            Assert.IsTrue(SummaryPanel.IsOpen, "정산 판이 뜨지 않았다");
            yield return null;
        }

        /// <summary>OpenSummary 로 띄운 판을 닫는다.</summary>
        protected IEnumerator CloseSummary()
        {
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !SummaryPanel.IsOpen, "정산 판이 닫힘");
        }

        /// <summary>
        /// 떠 있는 정산 판의 배치: 줄들은 접히지 않고 (첫 줄만 둘까지), 글이 제 칸을 넘지 않고, 줄끼리 겹치지 않고 판 안에 있으며, 판은 Safe Area 안에 여백을 두고 든다.
        /// </summary>
        protected void AssertSummaryLayout()
        {
            RectTransform window = SummaryWindow.Window;
            string content = SummaryText;
            foreach (TMP_Text text in window.GetComponentsInChildren<TMP_Text>())
            {
                text.ForceMeshUpdate();
                Rect box = text.rectTransform.rect;
                Vector2 needed = text.GetPreferredValues(text.text, box.width, float.PositiveInfinity);
                Assert.LessOrEqual(needed.y, box.height + SummaryTolerance, text.name + " 이 제 칸보다 높다: " + text.text);
                Assert.LessOrEqual(needed.x, box.width + SummaryTolerance, text.name + " 이 제 칸보다 넓다: " + text.text);
                Assert.IsFalse(text.isTextOverflowing, text.name + " 이 넘친다: " + text.text);
                int lines = text.text.Split('\n').Length;
                int allowed = text.name == "Lead" ? MaxLeadLines : lines;
                Assert.LessOrEqual(text.textInfo.lineCount, allowed, text.name + " 의 줄이 접혔다: " + text.text);
            }

            // 위에서 아래로: 앞 줄의 아랫변보다 다음 줄의 윗변이 아래다. 모두 판 안이다.
            Rect inside = window.rect;
            float bottom = inside.yMax;
            foreach (string rowName in s_summaryRowNames)
            {
                Transform child = window.Find(rowName);
                Assert.IsNotNull(child, "정산 판에 없다: " + rowName);
                if (!child.gameObject.activeSelf)
                {
                    continue;
                }

                var row = (RectTransform)child;
                Vector3 position = row.localPosition;
                Assert.Less(position.y + row.rect.yMax, bottom + SummaryTolerance, rowName + " 이 앞 줄과 겹친다: " + content);
                Assert.GreaterOrEqual(position.x + row.rect.xMin, inside.xMin, rowName + " 이 판의 왼쪽으로 나간다");
                Assert.LessOrEqual(position.x + row.rect.xMax, inside.xMax, rowName + " 이 판의 오른쪽으로 나간다");
                bottom = position.y + row.rect.yMin;
            }

            Assert.Greater(bottom, inside.yMin, "닫는 법이 판의 아래로 나간다: " + content);

            // 판은 Safe Area 에서 위아래로 여백만큼 안쪽이다 (루트 캔버스의 좌표).
            var canvas = (RectTransform)window.GetComponentInParent<Canvas>().rootCanvas.transform;
            Vector4 insets = canvas.GetComponent<SafeAreaFitter>().AppliedInsets;
            Vector3 low = canvas.InverseTransformPoint(window.TransformPoint(new Vector3(inside.xMin, inside.yMin, 0f)));
            Vector3 high = canvas.InverseTransformPoint(window.TransformPoint(new Vector3(inside.xMax, inside.yMax, 0f)));
            Rect screen = canvas.rect;
            float margin = SummaryScreenMargin - SummaryTolerance;
            Assert.GreaterOrEqual(low.y, screen.yMin + insets.y + margin, "판이 Safe Area 의 아래로 나간다: " + content);
            Assert.LessOrEqual(high.y, screen.yMax - insets.w - margin, "판이 Safe Area 의 위로 나간다: " + content);
            Assert.GreaterOrEqual(low.x, screen.xMin + insets.x + margin, "판이 Safe Area 의 왼쪽으로 나간다");
            Assert.LessOrEqual(high.x, screen.xMax - insets.z - margin, "판이 Safe Area 의 오른쪽으로 나간다");
        }
    }
}
