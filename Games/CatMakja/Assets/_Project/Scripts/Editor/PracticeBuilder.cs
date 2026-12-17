using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.UI;
using CatGames.UI;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>연습의 안내(`UI_Practice`)를 만든다. 판과 조작의 위에 뜨고, 건너뛰기 말고는 손가락을 받지 않는다.</summary>
    internal static class PracticeBuilder
    {
        internal const string CanvasName = "UI_Practice";

        private const int Order = 5;
        private const int SceneCount = 5;
        private const float DotGap = 62f;
        private const float DotsPad = 26f;
        private const float DotsHeight = 72f;
        private const float LineFont = 80f;
        private const float NoteFont = 40f;
        private const float BehindAlpha = 0.35f;

        // 안내 글과 칭찬은 건너뛰기의 줄 바로 밑에 붙는다. 막는 장면의 내 고양이는 화면 높이의 70 % 에 서고 머리 위의 화살까지가 84 % 다:
        // 글의 아랫변이 그 위에 있어야 한다. 고양이 아래에는 둘 자리가 없다 (두 고양이가 화면의 가운데에서 만난다).
        private static readonly Vector2 DotsPosition = new Vector2(30f, -88f);
        private static readonly Vector2 CaptionPosition = new Vector2(0f, -238f);
        private static readonly Vector2 LineSize = new Vector2(920f, 130f);
        private static readonly Vector2 PraisePosition = new Vector2(0f, -250f);
        private static readonly Vector2 PraiseSize = new Vector2(460f, 220f);

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Vector2 HandSize = new Vector2(190f, 230f);

        public static void Build()
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, Order, true);
            RectTransform content = SceneKit.CreateRect(canvas, CardBuilder.ContentName, Vector2.zero, Vector2.zero, Vector2.zero);
            content.anchorMax = Vector2.one;

            Button skip = SceneKit.CreateButton(
                content, "SkipButton", MakjaStrings.PracticeSkip, CardBuilder.Secondary, SoundId.UiBack, HudBuilder.TopLeft, new Vector2(170f, -88f),
                new Vector2(290f, CardBuilder.MinTouch), CardBuilder.SmallFont, UiPalette.Ink);
            CanvasGroup skipKey = Caption(content, "SkipKey", MakjaStrings.PracticeSkipKey, HudBuilder.Top, new Vector2(272f, -88f), new Vector2(170f, 56f), 36f);

            // 건너뛰어도 잃는 것이 없다는 것을 누르기 전에 안다 (다시 하는 길은 타이틀의 설정에만 있다)
            CanvasGroup skipNote = Caption(content, "SkipNote", MakjaStrings.PracticeSkipNote, HudBuilder.TopLeft, new Vector2(615f, -142f), new Vector2(580f, 60f), NoteFont);
            skipNote.alpha = 1f;

            // 진행 점은 길목의 담 그림 위에 선다: 건너뛰기 단추와 같은 크림색 알약을 깔아 묻히지 않게 한다
            RectTransform dots = SceneKit.CreateRect(content, "Dots", HudBuilder.Top, DotsPosition, Vector2.zero);
            HudBuilder.Strip(dots, "Plate", Middle, Vector2.zero, new Vector2(SceneCount * DotGap + DotsPad, DotsHeight)).color = UiPalette.Cream;
            var pips = new Object[SceneCount];
            for (int i = 0; i < SceneCount; i++)
            {
                pips[i] = SceneKit.CreateImage(
                    dots, "Dot" + i, "SPR_UseDot_On", Middle, new Vector2((i - (SceneCount - 1) * 0.5f) * DotGap, 0f), new Vector2(46f, 46f));
            }

            // PracticeGoal 의 순서
            string[] keys = { MakjaStrings.PracticeMove, MakjaStrings.PracticePass, MakjaStrings.PracticeCharge, MakjaStrings.PracticeBreak, MakjaStrings.PracticeBlock };
            string[] keyboard = { MakjaStrings.KeysMove, MakjaStrings.KeysShove, MakjaStrings.KeysCharge, MakjaStrings.KeysCharge, MakjaStrings.KeysShove };
            RectTransform caption = SceneKit.CreateRect(content, "Caption", HudBuilder.Top, CaptionPosition, Vector2.zero);
            var lines = new Object[keys.Length];
            var keyLines = new Object[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                lines[i] = Caption(caption, "Line" + i, keys[i], Middle, Vector2.zero, LineSize, LineFont);
                keyLines[i] = Caption(caption, "Keys" + i, keyboard[i], Middle, new Vector2(0f, -106f), new Vector2(640f, 72f), CardBuilder.SmallFont);
            }

            CanvasGroup armored = Caption(caption, "Armored", MakjaStrings.PracticeArmored, Middle, Vector2.zero, LineSize, LineFont);
            CanvasGroup wait = Caption(caption, "Wait", MakjaStrings.PracticeWait, Middle, Vector2.zero, LineSize, LineFont);
            CanvasGroup now = Caption(caption, "Now", MakjaStrings.PracticeNow, Middle, Vector2.zero, LineSize, LineFont * 1.15f);
            CanvasGroup passed = Caption(caption, "Passed", MakjaStrings.PracticePassed, Middle, Vector2.zero, LineSize, LineFont);

            // 밀려난 고양이가 글 밑으로 들어오면 글까지 비친다: 연습에서는 글보다 고양이가 먼저다
            HudBuilder.AddPeek(canvas, ((CanvasGroup)lines[0]).GetComponent<RectTransform>(), caption.gameObject.AddComponent<CanvasGroup>(), BehindAlpha);

            // 칭찬은 안내 글의 자리에 선다: 판의 가운데에 뜨면 막는 장면의 주인공을 가린다
            RectTransform praiseSpot = SceneKit.CreateRect(content, "PraiseSpot", HudBuilder.Top, PraisePosition, Vector2.zero);
            Image burst = SceneKit.CreateImage(praiseSpot, "Praise", MakjaViewBuilder.LoadSprite("Fx", "SPR_WordSticker_Burst"), Middle, Vector2.zero, PraiseSize);
            CardBuilder.Label(burst.transform, "Label", MakjaStrings.PracticePraise, Vector2.zero, HudBuilder.BurstText(burst, 110f), 88f, UiPalette.Ink);
            HudBuilder.AddPeek(canvas, burst.rectTransform, praiseSpot.gameObject.AddComponent<CanvasGroup>(), BehindAlpha);

            RectTransform stickHand = Hand(content, "StickHand", Vector2.zero, HudBuilder.StickHintPosition, out CanvasGroup stickGroup);
            RectTransform shoveHand = Hand(content, "ShoveHand", new Vector2(1f, 0f), HudBuilder.ShovePosition, out CanvasGroup shoveGroup);

            var panel = new SerializedObject(canvas.gameObject.AddComponent<PracticePanel>());
            SceneKit.SetObject(panel, "_content", content.gameObject);
            SceneKit.SetObject(panel, "_fitter", canvas.GetComponent<SafeAreaFitter>());
            SceneKit.SetObjects(panel, "_lines", lines);
            SceneKit.SetObjects(panel, "_keys", keyLines);
            SceneKit.SetObject(panel, "_armoredLine", armored);
            SceneKit.SetObject(panel, "_waitLine", wait);
            SceneKit.SetObject(panel, "_nowLine", now);
            SceneKit.SetObject(panel, "_passedLine", passed);
            SceneKit.SetObject(panel, "_praise", HudBuilder.Group(burst, 0f));
            SceneKit.SetObjects(panel, "_dots", pips);
            SceneKit.SetObject(panel, "_skipButton", skip);
            SceneKit.SetObject(panel, "_skipKey", skipKey);
            SceneKit.SetObject(panel, "_stickHand", stickHand);
            SceneKit.SetObject(panel, "_shoveHand", shoveHand);
            SceneKit.SetObject(panel, "_stickGroup", stickGroup);
            SceneKit.SetObject(panel, "_shoveGroup", shoveGroup);
            SceneKit.Find(panel, "_dotOn").colorValue = Color.white;
            SceneKit.Find(panel, "_dotOff").colorValue = UiPalette.DotOff;
            panel.ApplyModifiedPropertiesWithoutUndo();

            // 방향키는 고양이를 움직이는 키다: 단추를 옮겨 다니지 않고 Enter 만 듣는다
            SceneKit.AddKeyMenu(content, skip, null);
            SceneKit.Fit(canvas, skip, skipKey, skipNote, dots, caption, praiseSpot, stickHand.parent, shoveHand.parent);

            // 손가락은 줄어든 단추를 그대로 짚는다
            HudBuilder.AddSizer(canvas, null, new Object[] { stickHand.parent, shoveHand.parent }, new Object[0]);
            content.gameObject.SetActive(false);
        }

        private static CanvasGroup Caption(Transform parent, string name, string key, Vector2 anchor, Vector2 position, Vector2 size, float font)
        {
            Image strip = SceneKit.CreateImage(parent, name, "SPR_Caption_Strip", anchor, position, size);
            Vector2 area = size - new Vector2(60f, 10f);

            // 막는 장면에서는 내 고양이가 바로 뒤에 선다: 판은 비치고 글자는 제 테두리로 읽힌다
            for (int i = 0; i < HudBuilder.CaptionRimSides; i++) CardBuilder.Label(strip.transform, "Rim" + i, key, HudBuilder.RimOffset(i), area, font, UiPalette.Ink);
            CardBuilder.Label(strip.transform, "Label", key, Vector2.zero, area, font, Color.white);
            return HudBuilder.Group(strip, 0f);
        }

        // 자리는 부모가, 움직임은 손이 맡는다. 손가락 끝이 그 자리의 가운데를 짚는다.
        private static RectTransform Hand(Transform parent, string name, Vector2 anchor, Vector2 position, out CanvasGroup group)
        {
            RectTransform at = SceneKit.CreateRect(parent, name, anchor, position, Vector2.zero);
            Image hand = SceneKit.CreateImage(at, "Hand", "SPR_Hand_Point", Middle, Vector2.zero, HandSize);
            hand.rectTransform.pivot = new Vector2(hand.sprite.pivot.x / hand.sprite.rect.width, hand.sprite.pivot.y / hand.sprite.rect.height);
            hand.rectTransform.anchoredPosition = Vector2.zero;
            group = HudBuilder.Group(at, 0f);
            return hand.rectTransform;
        }
    }
}
