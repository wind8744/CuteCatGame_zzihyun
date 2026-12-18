using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.UI;
using CatGames.UI;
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
        private const string DialogueWindowPath = "UI_Dialogue/Window";
        private const string ClockName = "Clock";
        private const string MapPanelName = "UI_Map";
        private const string ContentName = "Content";
        private const string WindowPath = "Content/Window";
        private const string CardNamePrefix = "Card";
        private const string LockName = "Lock";
        private const string HereName = "Here";
        private const string FaceNamePrefix = "Face";
        private const string PictureName = "Picture";
        private const string NamePlateName = "NamePlate";
        private const string HerePillPath = "Here/Pill";

        // 아트 리뷰의 하한: 1334 × 750 캡처에서 얼굴의 지름 (px).
        private const float MinCaptureFaceSize = 48f;
        private const string EnglishCode = "en";
        private const string KoreanCode = "ko";

        private const float LayoutTolerance = 0.5f;

        // 19.5:9 폰의 홈 막대(390 pt 중 21 pt). 가장 낮은 캔버스에서 창이 드는지는 CenterWindowLayoutTests 가 본다.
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

            // 하한은 지원하는 가장 작은 화면(16:9, 667 × 375 pt)의 44 pt 다 (M10c R1 에서 19.5:9 의 110 에서 올렸다).
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(button.GetComponentInParent<CanvasScaler>());
            Vector2 hit = PlayModeTestHelpers.HitSize(image);
            Assert.GreaterOrEqual(hit.x, minTapSize, MapButtonName + " 의 누르는 폭");
            Assert.GreaterOrEqual(hit.y, minTapSize, MapButtonName + " 의 누르는 높이");

            // 엄지 자리 (M10c R2, UX 리뷰): 접힌 핫바 칸의 왼쪽에 같은 줄로 놓인다. 원래(R1 까지)는 위 가운데 톱니 옆이었고
            // 이 테스트는 톱니와의 순서를 봤다. 지도는 자주 여는 창이라 한 손 엄지가 닿는 아래로 옮겼다.
            RectTransform toggle = (RectTransform)HotbarToggle();
            var mapCorners = new Vector3[CornerCount];
            var toggleCorners = new Vector3[CornerCount];
            button.GetWorldCorners(mapCorners);
            toggle.GetWorldCorners(toggleCorners);
            Assert.AreEqual(toggleCorners[BottomLeft].y, mapCorners[BottomLeft].y, LayoutTolerance, MapButtonName + " 의 아랫변이 접힌 칸과 같은 줄이 아니다");
            Assert.LessOrEqual(mapCorners[TopRight].x, toggleCorners[BottomLeft].x, MapButtonName + " 이 접힌 칸의 왼쪽이 아니다");

            // 접힌 칸(Toggle)의 누르는 영역과 겹치지 않는다 (겹치면 한쪽이 다른 쪽의 가장자리 탭을 가져간다).
            Rect mapHit = WorldHitRect(button, image);
            Rect toggleHit = WorldHitRect(toggle, toggle.GetComponent<Image>());
            Assert.LessOrEqual(mapHit.xMax, toggleHit.xMin + LayoutTolerance, MapButtonName + " 과 접힌 칸의 누르는 영역이 겹친다");
        }

        // 화면 좌표의 누르는 영역: 월드 모서리를 raycastPadding (캔버스 단위, 음수가 바깥) 만큼 넓힌 것.
        private static Rect WorldHitRect(RectTransform rect, Image image)
        {
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            float scale = rect.lossyScale.x;
            Vector4 padding = image.raycastPadding * scale;
            return Rect.MinMaxRect(
                corners[BottomLeft].x + padding.x, corners[BottomLeft].y + padding.y,
                corners[TopRight].x - padding.z, corners[TopRight].y - padding.w);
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

                // 버튼은 위의 톱니·시계·동전, 옆의 접힌 칸, 펼친 판, 아래 가운데의 안내, 대사 창과 겹치지 않는다 (M10c R2 에 아래로 옮겼다).
                // 창은 접힌 핫바(오른쪽 아래)와 겹치지 않는다.
                AssertNoOverlap(button, HudChild(GearName));
                AssertNoOverlap(button, HudChild(ClockName));
                AssertNoOverlap(button, HudChild(CoinsName));
                AssertNoOverlap(button, (RectTransform)HotbarToggle());
                AssertNoOverlap(button, (RectTransform)Hotbar.transform.Find(HotbarPanelName));
                AssertNoOverlap(button, HudChild(NoticeName));
                AssertNoOverlap(button, (RectTransform)HudCanvas().Find(DialogueWindowPath));
                AssertNoOverlap(window, (RectTransform)HotbarToggle());
            }
            finally
            {
                content.SetActive(false);
                fitter.Apply(original);
            }
        }

        // 지도 카드 (M10c R2, 아트 리뷰): 그림은 카드의 위를 가득 채우고, 이름과 주민 얼굴은 그 아래 띠에 있어 그림을 가리지 않는다.
        // 얼굴의 지름은 1334 × 750 캡처에서 48 px 이상이다. 여기 표시(얼굴이 든 알약)는 카드 안이다.
        [UnityTest]
        public IEnumerator MapCards_NameAndFacesSitBelowPicture_FacesBigEnough()
        {
            yield return LoadGameFrozen();
            MapPanel panel = HudChild(MapPanelName).GetComponent<MapPanel>();
            Transform window = panel.transform.Find(WindowPath);
            panel.transform.Find(ContentName).gameObject.SetActive(true);
            // 캡처(1334 × 750)는 기준 해상도와 같은 16:9 라 캔버스의 높이가 기준 해상도의 높이다.
            float captureCanvasHeight = HudCanvas().GetComponent<CanvasScaler>().referenceResolution.y;
            float minFaceSize = MinCaptureFaceSize * captureCanvasHeight / PlayModeTestHelpers.CaptureHeight;
            int cardCount = 0;
            try
            {
                for (int i = 0; i < window.childCount; i++)
                {
                    Transform card = window.GetChild(i);
                    if (!card.name.StartsWith(CardNamePrefix, System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    cardCount++;
                    var cardRect = (RectTransform)card;
                    card.Find(HereName).gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    Rect picture = LocalRect(cardRect, card.Find(PictureName));
                    Assert.AreEqual(cardRect.rect.width, picture.width, LayoutTolerance, card.name + " 의 그림이 카드 폭을 채우지 않는다");
                    Assert.AreEqual(cardRect.rect.yMax, picture.yMax, LayoutTolerance, card.name + " 의 그림이 카드 위에 붙지 않는다");

                    Rect name = LocalRect(cardRect, card.Find(NamePlateName));
                    Assert.LessOrEqual(name.yMax, picture.yMin + LayoutTolerance, card.name + " 의 이름이 그림을 가린다");
                    for (int slot = 0; slot < panel.FacesPerCard; slot++)
                    {
                        Rect face = LocalRect(cardRect, card.Find(FaceNamePrefix + slot));
                        Assert.LessOrEqual(face.yMax, picture.yMin + LayoutTolerance, card.name + " 의 얼굴 " + slot + " 이 그림을 가린다");
                        Assert.GreaterOrEqual(face.width, minFaceSize, card.name + " 의 얼굴 " + slot + " 이 작다");
                        Assert.IsFalse(face.Overlaps(name), card.name + " 의 얼굴 " + slot + " 이 이름과 겹친다");
                        AssertInside(face, cardRect.rect, card.name + " 의 얼굴 " + slot);
                    }

                    AssertInside(LocalRect(cardRect, card.Find(HerePillPath)), cardRect.rect, card.name + " 의 여기 알약");
                    card.Find(HereName).gameObject.SetActive(false);
                }
            }
            finally
            {
                panel.transform.Find(ContentName).gameObject.SetActive(false);
            }

            Assert.Greater(cardCount, 0, "지도에 카드가 없다");
        }

        // 그 자식의 사각형을 카드 좌표로 (회전이 없다).
        private static Rect LocalRect(RectTransform card, Transform child)
        {
            Assert.IsNotNull(child, card.name + " 아래에 찾는 것이 없다");
            var rect = (RectTransform)child;
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            Vector3 min = card.InverseTransformPoint(corners[BottomLeft]);
            Vector3 max = card.InverseTransformPoint(corners[TopRight]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void AssertInside(Rect inner, Rect outer, string where)
        {
            Assert.GreaterOrEqual(inner.xMin, outer.xMin - LayoutTolerance, where + " 이 카드 왼쪽으로 나간다");
            Assert.LessOrEqual(inner.xMax, outer.xMax + LayoutTolerance, where + " 이 카드 오른쪽으로 나간다");
            Assert.GreaterOrEqual(inner.yMin, outer.yMin - LayoutTolerance, where + " 이 카드 아래로 나간다");
            Assert.LessOrEqual(inner.yMax, outer.yMax + LayoutTolerance, where + " 이 카드 위로 나간다");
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
