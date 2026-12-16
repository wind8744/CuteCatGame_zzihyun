using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>설정 화면(`UI_Settings`)을 만든다. Title 과 Game 두 씬이 같은 것을 쓰고, 다른 화면으로 가는 단추 셋은 Title 에만 있다.</summary>
    internal static class SettingsBuilder
    {
        internal const string CanvasName = "UI_Settings";

        private const int Order = 25;
        private const int VolumeSteps = 5;
        private const float CardWidth = 980f;
        private const float RowWidth = 868f;
        private const int RowCount = 8;
        private const float RowHeight = 130f;
        private const float RowGap = 12f;
        private const float TitleHeight = 130f;
        private const float LinkHeight = 140f;
        private const float CloseHeight = 164f;
        private const float SectionGap = 24f;
        private const float Edge = 56f;
        private const float LabelX = -210f;
        private const float LabelFont = 52f;
        private const string ArrowSprite = "SPR_PlayerArrow_Idle";

        // 줄 안의 단추는 줄의 테두리에서 이만큼 떨어진다. 누르는 자리는 줄의 높이 그대로다.
        private static readonly Vector2 ArrowInset = new Vector2(12f, 12f);
        private static readonly Vector2 ToneInset = new Vector2(8f, 12f);

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Vector2 LabelSize = new Vector2(380f, 72f);

        public static SettingsPanel Build(bool hasLinks)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, Order, true);
            RectTransform content = CardBuilder.Screen(canvas, CardBuilder.ContentName);
            Image dim = content.GetComponentInChildren<Image>();
            dim.raycastTarget = true;

            // 타이틀에서는 뒤가 빈 바탕이라 어둡게 하면 얼룩으로 보인다
            if (hasLinks) dim.color = Color.clear;

            float height = Edge * 2f + TitleHeight + RowCount * (RowHeight + RowGap) + SectionGap + CloseHeight + (hasLinks ? LinkHeight + SectionGap : 0f);
            Image card = CardBuilder.Card(content, Vector2.zero, new Vector2(CardWidth, height));
            Transform root = card.transform;
            float y = height * 0.5f - Edge;
            CardBuilder.Label(root, "Title", MakjaStrings.SettingsTitle, new Vector2(0f, Next(ref y, TitleHeight, 0f)), new Vector2(700f, 110f), CardBuilder.TitleFont * 0.9f, UiPalette.Ink);

            Button[] languages = Languages(root, Next(ref y, RowHeight, RowGap));
            SettingVolume music = Volume(root, "Music", MakjaStrings.SettingsMusic, Next(ref y, RowHeight, RowGap), out Button musicLess, out Button musicMore);
            SettingVolume sfx = Volume(root, "Sfx", MakjaStrings.SettingsSfx, Next(ref y, RowHeight, RowGap), out Button sfxLess, out Button sfxMore);
            SettingToggle leftHanded = Toggle(root, "LeftHanded", MakjaStrings.SettingsLeftHanded, Next(ref y, RowHeight, RowGap));
            SettingToggle vibration = Toggle(root, "Vibration", MakjaStrings.SettingsVibration, Next(ref y, RowHeight, RowGap));
            SettingToggle reduceShake = Toggle(root, "ReduceShake", MakjaStrings.SettingsReduceShake, Next(ref y, RowHeight, RowGap));
            SettingToggle aimAssist = Toggle(root, "AimAssist", MakjaStrings.SettingsAimAssist, Next(ref y, RowHeight, RowGap));
            Button[] tones = Tones(root, Next(ref y, RowHeight, RowGap));
            y -= SectionGap;

            var component = canvas.gameObject.AddComponent<SettingsPanel>();
            var panel = new SerializedObject(component);
            var buttons = new System.Collections.Generic.List<Button>(languages)
            {
                musicLess, musicMore, sfxLess, sfxMore,
                leftHanded.GetComponent<Button>(), vibration.GetComponent<Button>(), reduceShake.GetComponent<Button>(), aimAssist.GetComponent<Button>(),
            };
            buttons.AddRange(tones);
            if (hasLinks)
            {
                float linkY = Next(ref y, LinkHeight, SectionGap);
                Button practice = Link(root, "PracticeButton", MakjaStrings.SettingsPractice, -1, linkY);
                Button fur = Link(root, "FurButton", MakjaStrings.SettingsFur, 0, linkY);
                Button credits = Link(root, "CreditsButton", MakjaStrings.SettingsCredits, 1, linkY);
                SceneKit.SetObject(panel, "_practiceButton", practice);
                SceneKit.SetObject(panel, "_furButton", fur);
                SceneKit.SetObject(panel, "_creditsButton", credits);
                buttons.AddRange(new[] { practice, fur, credits });
            }

            Button close = SceneKit.CreateButton(
                root, "CloseButton", MakjaStrings.SettingsClose, CardBuilder.Primary, SoundId.UiBack, Middle,
                new Vector2(0f, Next(ref y, CloseHeight, 0f)), new Vector2(560f, CloseHeight), CardBuilder.ButtonFont, UiPalette.Ink);
            buttons.Add(close);

            SceneKit.SetObject(panel, "_content", content.gameObject);
            SceneKit.SetObject(panel, "_music", music);
            SceneKit.SetObject(panel, "_sfx", sfx);
            SceneKit.SetObject(panel, "_leftHanded", leftHanded);
            SceneKit.SetObject(panel, "_vibration", vibration);
            SceneKit.SetObject(panel, "_reduceShake", reduceShake);
            SceneKit.SetObject(panel, "_aimAssist", aimAssist);
            SceneKit.SetObject(panel, "_closeButton", close);
            panel.ApplyModifiedPropertiesWithoutUndo();

            // 일시정지의 Esc 는 경기를 잇는다 (GameSession). 타이틀에서는 설정을 닫는다.
            SceneKit.AddKeyMenu(content, close, hasLinks ? close : null, buttons.ToArray());
            SceneKit.Fit(canvas, card);
            content.gameObject.SetActive(false);
            return component;
        }

        // 위에서부터 줄을 하나씩 쌓는다. 돌려주는 것은 그 줄의 가운데다.
        private static float Next(ref float y, float height, float gap)
        {
            float middle = y - height * 0.5f;
            y -= height + gap;
            return middle;
        }

        private static Image Row(Transform parent, string name, string key, float y)
        {
            Image row = SceneKit.CreateImage(parent, name, CardBuilder.InnerPanel, Middle, new Vector2(0f, y), new Vector2(RowWidth, RowHeight));
            TextMeshProUGUI label = CardBuilder.Label(row.transform, "Label", key, new Vector2(LabelX, 0f), LabelSize, LabelFont, UiPalette.Ink);
            label.alignment = TextAlignmentOptions.CaplineLeft;
            return row;
        }

        private static Button[] Languages(Transform root, float y)
        {
            string[] codes = MakjaStrings.LocaleCodes();
            var buttons = new Button[codes.Length];
            float width = (RowWidth - RowGap * (codes.Length - 1)) / codes.Length;
            for (int i = 0; i < codes.Length; i++)
            {
                float x = (i - (codes.Length - 1) * 0.5f) * (width + RowGap);
                buttons[i] = SceneKit.CreateButton(
                    root, MakjaSceneBuilder.LanguageButtonPrefix + codes[i], MakjaStrings.LanguagePrefix + codes[i], CardBuilder.Secondary, SoundId.UiTap,
                    Middle, new Vector2(x, y), new Vector2(width, RowHeight), LabelFont, UiPalette.Ink, codes[i]);
            }

            var picker = new SerializedObject(root.gameObject.AddComponent<LanguagePicker>());
            SceneKit.SetObjects(picker, "_buttons", buttons);
            SceneKit.SetStrings(picker, "_localeCodes", codes);
            SceneKit.Find(picker, "_idleColor").colorValue = Color.white;
            SceneKit.Find(picker, "_pickedColor").colorValue = UiPalette.Mint;
            picker.ApplyModifiedPropertiesWithoutUndo();
            return buttons;
        }

        // 중계의 말투: 읽자마자 차이가 보이게 두 말을 나란히 둔다. 켜고 끄는 것이 아니라 고르는 것이라 언어 단추와 같은 꼴이다.
        private static Button[] Tones(Transform root, float y)
        {
            const float Width = 232f;
            const float Aside = 4f;
            Image row = Row(root, "Commentary", MakjaStrings.SettingsCommentary, y);
            string[] keys = { MakjaStrings.SettingsToneSolemn, MakjaStrings.SettingsToneExcited };
            var buttons = new Button[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float x = RowWidth * 0.5f - Aside - Width * (keys.Length - i - 0.5f);
                buttons[i] = SceneKit.CreateInsetButton(
                    row.transform, "ToneButton_" + (CommentaryTone)i, MakjaViewBuilder.LoadSprite("UI", CardBuilder.Secondary), SoundId.UiTap,
                    new Vector2(x, 0f), new Vector2(Width, RowHeight), ToneInset);
                SceneKit.AddButtonLabel(buttons[i].targetGraphic.transform, RowHeight - ToneInset.y * 2f, keys[i], LabelFont * 0.82f, UiPalette.Ink);
            }

            var picker = new SerializedObject(row.gameObject.AddComponent<TonePicker>());
            SceneKit.SetObjects(picker, "_buttons", buttons);
            SceneKit.Find(picker, "_idleColor").colorValue = Color.white;
            SceneKit.Find(picker, "_pickedColor").colorValue = UiPalette.Mint;
            picker.ApplyModifiedPropertiesWithoutUndo();
            return buttons;
        }

        private static SettingVolume Volume(Transform root, string name, string key, float y, out Button less, out Button more)
        {
            Image row = Row(root, name, key, y);
            less = Arrow(row.transform, "LessButton", 40f, -90f);
            more = Arrow(row.transform, "MoreButton", 364f, 90f);
            var pips = new Object[VolumeSteps];
            for (int i = 0; i < VolumeSteps; i++)
            {
                pips[i] = SceneKit.CreateImage(row.transform, "Pip" + i, CardBuilder.InnerPanel, Middle, new Vector2(202f + (i - (VolumeSteps - 1) * 0.5f) * 36f, 0f), new Vector2(30f, 72f));
                ((Image)pips[i]).pixelsPerUnitMultiplier = 3f;
            }

            var component = row.gameObject.AddComponent<SettingVolume>();
            var volume = new SerializedObject(component);
            SceneKit.SetObject(volume, "_lessButton", less);
            SceneKit.SetObject(volume, "_moreButton", more);
            SceneKit.SetObjects(volume, "_pips", pips);
            SceneKit.Find(volume, "_onColor").colorValue = UiPalette.Gold;
            SceneKit.Find(volume, "_offColor").colorValue = UiPalette.Tray;
            volume.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        private static Button Arrow(Transform row, string name, float x, float angle)
        {
            Button button = SceneKit.CreateInsetButton(
                row, name, MakjaViewBuilder.LoadSprite("UI", CardBuilder.InnerPanel), SoundId.UiTap, new Vector2(x, 0f), new Vector2(RowHeight, RowHeight), ArrowInset);
            Image arrow = SceneKit.CreateImage(button.targetGraphic.transform, "Arrow", MakjaViewBuilder.LoadSprite("Fx", ArrowSprite), Middle, Vector2.zero, new Vector2(58f, 50f));
            arrow.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            return button;
        }

        private static SettingToggle Toggle(Transform root, string name, string key, float y)
        {
            Image row = Row(root, name, key, y);
            SceneKit.AddPlainButton(row, SoundId.UiTap);
            Image track = SceneKit.CreateImage(row.transform, "Track", CardBuilder.InnerPanel, Middle, new Vector2(330f, 0f), new Vector2(150f, 78f));
            Image knob = SceneKit.CreateImage(track.transform, "Knob", "SPR_Stick_Knob", Middle, new Vector2(36f, 0f), new Vector2(72f, 72f));

            var component = row.gameObject.AddComponent<SettingToggle>();
            var toggle = new SerializedObject(component);
            SceneKit.SetObject(toggle, "_track", track);
            SceneKit.SetObject(toggle, "_knob", knob.rectTransform);
            SceneKit.Find(toggle, "_onColor").colorValue = UiPalette.Mint;
            SceneKit.Find(toggle, "_offColor").colorValue = UiPalette.Tray;
            toggle.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        private static Button Link(Transform root, string name, string key, int column, float y)
        {
            const float Gap = 14f;
            float width = (RowWidth - Gap * 2f) / 3f;
            return SceneKit.CreateButton(
                root, name, key, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(column * (width + Gap), y), new Vector2(width, LinkHeight), 46f, UiPalette.Ink);
        }
    }
}
