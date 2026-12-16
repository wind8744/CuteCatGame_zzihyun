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

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Vector2 HandSize = new Vector2(190f, 230f);

        public static void Build()
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, Order, true);
            RectTransform content = SceneKit.CreateRect(canvas, CardBuilder.ContentName, Vector2.zero, Vector2.zero, Vector2.zero);
            content.anchorMax = Vector2.one;

            Button skip = SceneKit.CreateButton(
                content, "SkipButton", MakjaStrings.PracticeSkip, CardBuilder.Secondary, SoundId.UiBack, HudBuilder.TopLeft, new Vector2(170f, -88f), new Vector2(290f, 134f),
                CardBuilder.SmallFont, UiPalette.Ink);
            CanvasGroup skipKey = Caption(content, "SkipKey", MakjaStrings.PracticeSkipKey, HudBuilder.TopLeft, new Vector2(170f, -186f), new Vector2(190f, 56f), 36f);

            RectTransform dots = SceneKit.CreateRect(content, "Dots", HudBuilder.Top, new Vector2(30f, -88f), Vector2.zero);
            var pips = new Object[SceneCount];
            for (int i = 0; i < SceneCount; i++)
            {
                pips[i] = SceneKit.CreateImage(
                    dots, "Dot" + i, "SPR_UseDot_On", Middle, new Vector2((i - (SceneCount - 1) * 0.5f) * DotGap, 0f), new Vector2(46f, 46f));
            }

            // PracticeGoal 의 순서
            string[] keys = { MakjaStrings.PracticeMove, MakjaStrings.PracticePass, MakjaStrings.PracticeCharge, MakjaStrings.PracticeBreak, MakjaStrings.PracticeBlock };
            string[] keyboard = { MakjaStrings.KeysMove, MakjaStrings.KeysShove, MakjaStrings.KeysCharge, MakjaStrings.KeysCharge, MakjaStrings.KeysShove };
            RectTransform caption = SceneKit.CreateRect(content, "Caption", HudBuilder.Top, new Vector2(0f, -290f), Vector2.zero);
            var lines = new Object[keys.Length];
            var keyLines = new Object[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                lines[i] = Caption(caption, "Line" + i, keys[i], Middle, Vector2.zero, new Vector2(920f, 140f), 80f);
                keyLines[i] = Caption(caption, "Keys" + i, keyboard[i], Middle, new Vector2(0f, -112f), new Vector2(640f, 72f), CardBuilder.SmallFont);
            }

            CanvasGroup armored = Caption(caption, "Armored", MakjaStrings.PracticeArmored, Middle, Vector2.zero, new Vector2(920f, 140f), 80f);
            CanvasGroup wait = Caption(caption, "Wait", MakjaStrings.PracticeWait, Middle, Vector2.zero, new Vector2(920f, 140f), 80f);
            CanvasGroup now = Caption(caption, "Now", MakjaStrings.PracticeNow, Middle, Vector2.zero, new Vector2(920f, 140f), 96f);
            CanvasGroup passed = Caption(caption, "Passed", MakjaStrings.PracticePassed, Middle, Vector2.zero, new Vector2(920f, 140f), 80f);

            // 칭찬은 안내 글의 자리에 선다: 판의 가운데에 뜨면 막는 장면의 주인공을 가린다
            Image burst = SceneKit.CreateImage(
                content, "Praise", MakjaViewBuilder.LoadSprite("Fx", "SPR_WordSticker_Burst"), HudBuilder.Top, new Vector2(0f, -305f), new Vector2(540f, 290f));
            CardBuilder.Label(burst.transform, "Label", MakjaStrings.PracticePraise, Vector2.zero, HudBuilder.BurstText(burst, 130f), 100f, UiPalette.Ink);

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
            SceneKit.Fit(canvas, skip, skipKey, dots, caption, burst, stickHand.parent, shoveHand.parent);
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
