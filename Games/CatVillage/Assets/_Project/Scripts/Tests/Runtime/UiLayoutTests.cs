using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>화면을 사람이 보지 않아도 잡을 수 있는 배치 실수를 확인한다.</summary>
    public sealed class UiLayoutTests : SceneTestBase
    {
        private const string KoreanFontName = "FNT_Jua_SDF";
        private const string LongestClockText = "Summer 28  24:00";
        private const string LongestSummaryTitle = "Summer 28, Year 8929";
        private const string LongestSummaryBody =
            "Dozed off. A neighbor carried you home.\nShipped: +320\nHarvested: 12\nGifts: 3";
        private const string LongestNewGameLabel = "New Game";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string ContinueButtonName = "ContinueButton";
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameConfirmName = "UI_NewGameConfirm";
        private const string LabelName = "Label";
        private const string SummaryTitleName = "Title";
        private const string SummaryBodyName = "Body";
        private const float LayoutTolerance = 0.5f;
        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';

        [UnityTest]
        public IEnumerator Hud_Clock_IsAnchoredTopCenterAndFitsLongestText()
        {
            yield return LoadGameFrozen();
            ClockHud hud = Object.FindAnyObjectByType<ClockHud>();
            Assert.IsNotNull(hud);
            var rect = (RectTransform)hud.transform;
            Assert.AreEqual(new Vector2(0.5f, 1f), rect.anchorMin);
            Assert.AreEqual(new Vector2(0.5f, 1f), rect.anchorMax);
            Assert.AreEqual(new Vector2(0.5f, 1f), rect.pivot);

            TMP_Text label = hud.GetComponentInChildren<TMP_Text>(true);
            label.text = LongestClockText;
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing, "세로로 넘친다");
            Assert.LessOrEqual(label.GetPreferredValues().x, label.rectTransform.rect.width + LayoutTolerance, "가로로 넘친다");
            Assert.IsFalse(label.raycastTarget, "HUD 글자가 탭을 가린다");
            AssertInsideCanvas(rect);
        }

        [UnityTest]
        public IEnumerator Game_Panels_FitInsideCanvasAndDoNotOverflow()
        {
            yield return LoadGameFrozen();

            AssertPanelFits(SleepConfirm);

            // 정산 패널은 가장 긴 제목과 네 줄짜리 본문으로 본다.
            FindText(SummaryPanel.transform, SummaryTitleName).text = LongestSummaryTitle;
            FindText(SummaryPanel.transform, SummaryBodyName).text = LongestSummaryBody;
            AssertPanelFits(SummaryPanel);
        }

        [UnityTest]
        public IEnumerator Title_ButtonsAndPanel_FitInsideCanvas()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            GameObject canvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(canvas, "타이틀 씬에 캔버스가 없다: " + TitleCanvasName);
            Transform continueButton = FindChild(canvas.transform, ContinueButtonName);
            Transform newGameButton = FindChild(canvas.transform, NewGameButtonName);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            // 저장이 있을 때의 모습(Continue 켜짐)과 확인 패널이 뜬 모습을 한꺼번에 본다.
            continueButton.gameObject.SetActive(true);
            confirm.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            AssertRectsInsideCanvas(continueButton);
            AssertRectsInsideCanvas(newGameButton);
            AssertRectsInsideCanvas(confirm.transform);

            TMP_Text label = FindText(newGameButton, LabelName);
            label.text = LongestNewGameLabel;
            label.ForceMeshUpdate();
            Assert.LessOrEqual(label.GetPreferredValues().x, label.rectTransform.rect.width + LayoutTolerance, "가로로 넘친다");

            confirm.gameObject.SetActive(false);
        }

        [UnityTest]
        public IEnumerator Title_AllTexts_AreAscii()
        {
            yield return AssertAllTextsAreAscii(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator Game_AllTexts_AreAscii()
        {
            yield return AssertAllTextsAreAscii(SceneNames.Game);
        }

        [UnityTest]
        public IEnumerator Title_AllTextsInKorean_AreInTheirFonts()
        {
            yield return AssertAllTextsAreInTheirFonts(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator Game_AllTextsInKorean_AreInTheirFonts()
        {
            yield return AssertAllTextsAreInTheirFonts(SceneNames.Game);
        }

        // 한국어 기기로 연 씬의 모든 글자(꺼진 패널 포함)가 자기 글꼴에 글리프가 있다. 동적 글꼴이면 없는 글리프를 아틀라스에 더해 본다.
        // 꺼진 라벨은 켜지기 전까지 빌더의 영어 글자와 기본 글꼴을 들고 있어 그대로는 아무것도 검사하지 못한다.
        // 그래서 꺼진 조상을 모두 켜서 글자와 글꼴이 지금 언어의 것으로 바뀌게 한 뒤에 본다.
        private IEnumerator AssertAllTextsAreInTheirFonts(string sceneName)
        {
            UseDeviceLanguage(SystemLanguage.Korean);
            FreezeTime();
            yield return PlayModeTestHelpers.LoadScene(sceneName);

            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    for (Transform node = text.transform; node != null; node = node.parent)
                    {
                        node.gameObject.SetActive(true);
                    }
                }
            }

            yield return null;

            int checkedCount = 0;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (PlayModeTestHelpers.IsLanguageButton(text) || string.IsNullOrEmpty(text.text))
                    {
                        continue;
                    }

                    checkedCount++;
                    Assert.AreEqual(
                        KoreanFontName, text.font.name, PlayModeTestHelpers.PathOf(text.transform) + " 의 글꼴이 한국어 글꼴이 아니다");
                    Assert.IsTrue(
                        text.font.HasCharacters(text.text, out uint[] missing, false, true),
                        PlayModeTestHelpers.PathOf(text.transform) + " 의 글꼴(" + text.font.name + ")에 없는 글자가 있다: " + text.text
                        + " / " + (missing == null ? 0 : missing.Length) + "개");
                }
            }

            Assert.Greater(checkedCount, 0, "씬에 글자가 하나도 없다");
        }

        // 꺼져 있는 패널의 글자까지 전부 본다. 기본 TMP 폰트에는 한글 글리프가 없다.
        private static IEnumerator AssertAllTextsAreAscii(string sceneName)
        {
            FreezeTime();
            yield return PlayModeTestHelpers.LoadScene(sceneName);
            int checkedCount = 0;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    // 설정 창의 언어 버튼은 어느 언어에서도 자기 표기(한국어)로 남는다.
                    if (PlayModeTestHelpers.IsLanguageButton(text))
                    {
                        continue;
                    }

                    checkedCount++;
                    foreach (char c in text.text)
                    {
                        bool isAscii = c == '\n' || (c >= FirstPrintableAscii && c <= LastPrintableAscii);
                        Assert.IsTrue(isAscii, text.name + " 에 영어·숫자가 아닌 글자가 있다: " + text.text);
                    }
                }
            }

            Assert.Greater(checkedCount, 0, "씬에 글자가 하나도 없다");
        }

        private static void AssertInsideCanvas(RectTransform rect)
        {
            Canvas canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            var canvasCorners = new Vector3[4];
            var corners = new Vector3[4];
            ((RectTransform)canvas.transform).GetWorldCorners(canvasCorners);
            rect.GetWorldCorners(corners);
            for (int i = 0; i < corners.Length; i++)
            {
                Assert.GreaterOrEqual(corners[i].x, canvasCorners[0].x - LayoutTolerance, rect.name + " 왼쪽");
                Assert.LessOrEqual(corners[i].x, canvasCorners[2].x + LayoutTolerance, rect.name + " 오른쪽");
                Assert.GreaterOrEqual(corners[i].y, canvasCorners[0].y - LayoutTolerance, rect.name + " 아래");
                Assert.LessOrEqual(corners[i].y, canvasCorners[2].y + LayoutTolerance, rect.name + " 위");
            }
        }

        // 꺼져 있는 패널을 잠깐 켜서 그 아래의 모든 사각형이 캔버스 안인지, 글자가 세로로 넘치지 않는지 보고 다시 끈다.
        private static void AssertPanelFits(ModalPanel panel)
        {
            panel.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            AssertRectsInsideCanvas(panel.transform);
            TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
            Assert.Greater(texts.Length, 0, panel.name + " 에 글자가 하나도 없다");
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].ForceMeshUpdate();
                Assert.IsFalse(texts[i].isTextOverflowing, panel.name + "/" + texts[i].name + " 이 세로로 넘친다");
            }

            panel.gameObject.SetActive(false);
        }

        // root 와 그 아래의 모든 RectTransform (Window, 버튼, 글자) 의 네 모서리가 루트 캔버스 안이어야 한다.
        private static void AssertRectsInsideCanvas(Transform root)
        {
            RectTransform[] rects = root.GetComponentsInChildren<RectTransform>(true);
            Assert.Greater(rects.Length, 0, root.name + " 에 RectTransform 이 없다");
            for (int i = 0; i < rects.Length; i++)
            {
                AssertInsideCanvas(rects[i]);
            }
        }

        // 꺼져 있는 자식도 찾는다.
        private static Transform FindChild(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            Assert.IsNotNull(child, parent.name + " 아래에 없다: " + childName);
            return child;
        }

        private static TMP_Text FindText(Transform parent, string childName)
        {
            TMP_Text text = FindChild(parent, childName).GetComponent<TMP_Text>();
            Assert.IsNotNull(text, parent.name + "/" + childName + " 에 글자가 없다");
            return text;
        }
    }
}
