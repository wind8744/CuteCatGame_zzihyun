using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 지도(M10c S6)의 배치 실수를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// UI_Hud 는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 포함과 겹침은 월드 모서리로, 크기는 캔버스 단위인 로컬 rect 로 잰다.
    /// </summary>
    public sealed class MapLayoutTests : SceneTestBase
    {
        private const string MapButtonName = "Map";
        private const string GearName = "Settings";
        private const string ClockName = "Clock";
        private const string MapPanelName = "UI_Map";
        private const string ContentName = "Content";
        private const string WindowPath = "Content/Window";
        private const string CardNamePrefix = "Card";
        private const string LockName = "Lock";
        private const string HereName = "Here";
        private const string FaceNamePrefix = "Face";
        private const string EnglishCode = "en";
        private const string KoreanCode = "ko";

        private const float LayoutTolerance = 0.5f;

        // 손가락으로 누르기 좋은 한 변의 하한 (캔버스 단위). 가장 좁은 19.5:9 폰(844 × 390 pt)에서 1 pt 는 약 2.5 캔버스 단위라
        // 44 pt 는 약 110 이다. 핫바의 칸과 같은 하한이다 (HotbarLayoutTests.MinSlotSize).
        private const float MinTapSize = 110f;

        // 가장 낮은 캔버스: 19.5:9 폰의 화면(2532 × 1170 px)과 그 홈 막대(390 pt 중 21 pt).
        private const float WidePhoneWidth = 2532f;
        private const float WidePhoneHeight = 1170f;
        private const float HomeBarRatio = 21f / 390f;

        // 화면 한가운데에서 이만큼 안쪽이면 19.5:9 폰의 노치와 둥근 모서리에 걸리지 않는다 (캔버스 단위, SettingsLayoutTests 와 같다).
        // 지도 버튼과 창은 위·아래 가운데에 붙으므로 좌우 여백은 캔버스가 가장 넓은 폰에서만 문제다. 테스트 화면(4:3)은 노치가 없는 패드의 비율이다.
        private const float SafeHalfWidthAtNineteenHalfByNine = 913f;

        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopRight = 2;
        private const float UnboundedSize = 100000f;

        [UnityTest]
        public IEnumerator MapButton_HitArea_IsAtLeastFingerSize()
        {
            yield return LoadGameFrozen();
            RectTransform button = HudChild(MapButtonName);
            Assert.IsTrue(button.TryGetComponent(out Image image), MapButtonName + " 에 Image 가 없다");
            Assert.IsTrue(image.raycastTarget, MapButtonName + " 이 탭을 받지 않는다");
            Assert.IsTrue(button.TryGetComponent(out Button _), MapButtonName + " 에 Button 이 없다");

            // raycastPadding 은 음수가 바깥으로 넓힌다 (왼쪽, 아래, 오른쪽, 위).
            Vector4 padding = image.raycastPadding;
            float width = button.rect.width - padding.x - padding.z;
            float height = button.rect.height - padding.y - padding.w;
            Assert.GreaterOrEqual(width, MinTapSize, MapButtonName + " 의 누르는 폭");
            Assert.GreaterOrEqual(height, MinTapSize, MapButtonName + " 의 누르는 높이");

            // 톱니의 누르는 영역과 겹치지 않는다 (겹치면 뒤에 그려지는 지도 버튼이 톱니의 가장자리 탭을 가져간다).
            Rect mapHit = HitRect(button);
            Rect gearHit = HitRect(HudChild(GearName));
            Assert.LessOrEqual(gearHit.xMax, mapHit.xMin + LayoutTolerance, GearName + " 과 " + MapButtonName + " 의 누르는 영역이 겹친다");
        }

        // 부모(UI_Hud) 좌표의 누르는 영역: 사각형을 raycastPadding 만큼 넓힌 것 (음수가 바깥).
        private static Rect HitRect(RectTransform rect)
        {
            Vector4 padding = rect.GetComponent<Image>().raycastPadding;
            Vector2 min = (Vector2)rect.localPosition + rect.rect.min + new Vector2(padding.x, padding.y);
            Vector2 max = (Vector2)rect.localPosition + rect.rect.max - new Vector2(padding.z, padding.w);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        [UnityTest]
        public IEnumerator MapButtonAndWindow_WithSafeArea_StayInsideAndClear()
        {
            yield return LoadGameFrozen();
            RectTransform canvas = HudCanvas();
            SafeAreaFitter fitter = canvas.GetComponent<SafeAreaFitter>();
            Assert.IsNotNull(fitter, HudCanvasName + " 에 SafeAreaFitter 가 없다. 월드 빌더를 다시 돌린다");
            Rect original = fitter.AppliedSafeArea;
            MapPanel panel = HudChild(MapPanelName).GetComponent<MapPanel>();
            GameObject content = panel.transform.Find(ContentName).gameObject;

            // 홈 막대만큼 아래를 비운 Safe Area (노치가 없는 패드의 가로).
            float bottom = Screen.height * HomeBarRatio;
            var notch = new Rect(0f, bottom, Screen.width, Screen.height - bottom);
            try
            {
                fitter.Apply(notch);
                content.SetActive(true);
                Canvas.ForceUpdateCanvases();

                RectTransform button = HudChild(MapButtonName);
                RectTransform window = (RectTransform)panel.transform.Find(WindowPath);
                AssertInsideRect(button, notch);
                AssertInsideRect(window, notch);
                AssertInsideSafeHalfWidth(canvas, button);
                AssertInsideSafeHalfWidth(canvas, window);

                // 버튼은 톱니, 시계와 겹치지 않는다. 창은 접힌 핫바(오른쪽 아래)와 겹치지 않는다.
                AssertNoOverlap(button, HudChild(GearName));
                AssertNoOverlap(button, HudChild(ClockName));
                AssertNoOverlap(button, HudChild(CoinsName));
                AssertNoOverlap(window, (RectTransform)HotbarToggle());
            }
            finally
            {
                content.SetActive(false);
                fitter.Apply(original);
            }
        }

        [UnityTest]
        public IEnumerator MapWindow_OnWidestPhone_FitsBelowTopEdge()
        {
            yield return LoadGameFrozen();
            RectTransform canvas = HudCanvas();
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler, HudCanvasName + " 에 CanvasScaler 가 없다");
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, scaler.screenMatchMode, "전제: 너비·높이 맞춤");

            // CanvasScaler 의 MatchWidthOrHeight 와 같은 계산 (로그 평균).
            Vector2 reference = scaler.referenceResolution;
            float logWidth = Mathf.Log(WidePhoneWidth / reference.x, 2f);
            float logHeight = Mathf.Log(WidePhoneHeight / reference.y, 2f);
            float scale = Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));
            float canvasHeight = WidePhoneHeight / scale;

            // 창은 아래 가운데에 붙는다. Safe Area 가 홈 막대만큼 올려도 윗변이 캔버스 안이다.
            RectTransform window = (RectTransform)HudChild(MapPanelName).Find(WindowPath);
            Assert.AreEqual(0f, window.anchorMin.y, "창은 아래에 붙는다");
            float top = window.anchoredPosition.y + window.rect.height * (1f - window.pivot.y);
            float homeBar = canvasHeight * HomeBarRatio;
            Assert.LessOrEqual(top + homeBar, canvasHeight, "가장 낮은 캔버스에서 지도 창의 윗변이 화면 밖이다");
        }

        [UnityTest]
        public IEnumerator MapLabels_InEnglishAndKorean_FitTheirBoxes()
        {
            yield return LoadGameFrozen();
            MapPanel panel = HudChild(MapPanelName).GetComponent<MapPanel>();
            Transform window = panel.transform.Find(WindowPath);

            // 꺼진 채 저장된 것(내용, 잠김, 여기, 얼굴)을 모두 켜고 잰다.
            panel.transform.Find(ContentName).gameObject.SetActive(true);
            for (int i = 0; i < window.childCount; i++)
            {
                Transform card = window.GetChild(i);
                if (!card.name.StartsWith(CardNamePrefix, System.StringComparison.Ordinal))
                {
                    continue;
                }

                card.Find(LockName).gameObject.SetActive(true);
                card.Find(HereName).gameObject.SetActive(true);
                for (int slot = 0; slot < panel.FacesPerCard; slot++)
                {
                    card.Find(FaceNamePrefix + slot).gameObject.SetActive(true);
                }
            }

            foreach (string code in new[] { EnglishCode, KoreanCode })
            {
                SelectLocale(code);
                yield return null;
                TMP_Text[] labels = window.GetComponentsInChildren<TMP_Text>(true);
                Assert.Greater(labels.Length, 0, "지도 창에 글자가 없다");
                foreach (TMP_Text label in labels)
                {
                    AssertFits(label, PlayModeTestHelpers.PathOf(label.transform) + " (" + code + ")");
                }
            }

            panel.transform.Find(ContentName).gameObject.SetActive(false);
        }

        // 글자가 세로로 넘치지 않고, 줄바꿈이 꺼져 있으면 한 줄이 칸의 폭에 든다. 줄바꿈이 켜져 있으면 칸의 폭에서 접은 높이가 칸 안이다.
        private static void AssertFits(TMP_Text label, string where)
        {
            Assert.IsFalse(string.IsNullOrEmpty(label.text), where + " 이 비었다");
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing, where + " 이 넘친다: " + label.text);
            Rect box = label.rectTransform.rect;
            if (label.textWrappingMode == TextWrappingModes.Normal)
            {
                float height = label.GetPreferredValues(label.text, box.width, UnboundedSize).y;
                Assert.LessOrEqual(height, box.height + LayoutTolerance, where + " 이 세로로 넘친다: " + label.text);
                return;
            }

            float width = label.GetPreferredValues(label.text, UnboundedSize, UnboundedSize).x;
            Assert.LessOrEqual(width, box.width + LayoutTolerance, where + " 이 가로로 넘친다 (폭 " + width + "): " + label.text);
        }

        private static RectTransform HudCanvas()
        {
            GameObject canvasObject = GameObject.Find(HudCanvasName);
            Assert.IsTrue(canvasObject != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            return (RectTransform)canvasObject.GetComponent<Canvas>().rootCanvas.transform;
        }

        private static RectTransform HudChild(string childName)
        {
            Transform child = HudCanvas().Find(childName);
            Assert.IsTrue(child != null, HudCanvasName + " 아래에 없다: " + childName);
            return (RectTransform)child;
        }

        private static void AssertInsideRect(RectTransform rect, Rect area)
        {
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            string prefix = rect.name + " 이 Safe Area 의 ";
            for (int i = 0; i < CornerCount; i++)
            {
                Assert.GreaterOrEqual(corners[i].x, area.xMin - LayoutTolerance, prefix + "왼쪽으로 나간다");
                Assert.LessOrEqual(corners[i].x, area.xMax + LayoutTolerance, prefix + "오른쪽으로 나간다");
                Assert.GreaterOrEqual(corners[i].y, area.yMin - LayoutTolerance, prefix + "아래로 나간다");
                Assert.LessOrEqual(corners[i].y, area.yMax + LayoutTolerance, prefix + "위로 나간다");
            }
        }

        // 양쪽 변이 화면 가운데에서 19.5:9 폰의 Safe Area 반폭 안이다 (캔버스 단위).
        private static void AssertInsideSafeHalfWidth(RectTransform canvas, RectTransform rect)
        {
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            for (int i = 0; i < CornerCount; i++)
            {
                float fromCenter = canvas.InverseTransformPoint(corners[i]).x - canvas.rect.center.x;
                Assert.LessOrEqual(Mathf.Abs(fromCenter), SafeHalfWidthAtNineteenHalfByNine, rect.name + " 이 19.5:9 폰의 Safe Area 밖이다");
            }
        }

        private static void AssertNoOverlap(RectTransform a, RectTransform b)
        {
            var ac = new Vector3[CornerCount];
            var bc = new Vector3[CornerCount];
            a.GetWorldCorners(ac);
            b.GetWorldCorners(bc);
            bool separate = ac[TopRight].x <= bc[BottomLeft].x + LayoutTolerance
                || bc[TopRight].x <= ac[BottomLeft].x + LayoutTolerance
                || ac[TopRight].y <= bc[BottomLeft].y + LayoutTolerance
                || bc[TopRight].y <= ac[BottomLeft].y + LayoutTolerance;
            Assert.IsTrue(separate, a.name + " 가 " + b.name + " 와 겹친다");
        }
    }
}
