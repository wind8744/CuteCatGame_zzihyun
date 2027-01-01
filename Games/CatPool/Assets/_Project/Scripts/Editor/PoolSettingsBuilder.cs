using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.UI;
using CatGames.UI.SceneBuilding;
using TMPro;

namespace CatGames.CatPool.Editor
{
    /// <summary>설정과 크레딧의 화면을 짠다 (허브 §16). 크기와 자리는 타이틀의 320×560 상자의 pt 다.</summary>
    internal static class PoolSettingsBuilder
    {
        private const float RowsTop = 195f;
        private const float RowStep = 46f;
        private const float RowHeight = 44f;
        private const float RowWidth = 300f;
        private const float LabelLeft = -142f;
        private const float RowTextSize = 18f;

        private static Color On => PoolPalette.Of(MatchPlay.Me);
        private static Color Off => PoolPalette.Slot;

        internal static SettingsPanel AddSettings(Transform content, PoolShapesAsset shapes)
        {
            RectTransform root = PoolTitleBuilder.AddPanel(content, "Settings", GameText.SettingsTitle, "설정", shapes, out RectTransform box, out Button back);
            const int Rows = 8;
            PoolUi.AddPlate(box, "SettingsPlate", PoolUi.Middle, new Vector2(0f, RowsTop - RowStep * (Rows - 1) * 0.5f), new Vector2(314f, RowStep * Rows + 12f), out _);
            RectTransform language = AddRow(box, 0, "Language", GameText.SettingsLanguage, "언어", 90f);
            ChoiceButton korean = AddLanguage(language, shapes, "KoreanButton", "한국어", PoolStrings.KoreanCode, -2f);
            ChoiceButton english = AddLanguage(language, shapes, "EnglishButton", "English", PoolStrings.EnglishCode, 94f);
            SettingVolume music = AddVolume(box, 1, "Music", GameText.SettingsMusic, "음악", shapes);
            SettingVolume effects = AddVolume(box, 2, "Effects", GameText.SettingsEffects, "효과음", shapes);
            SettingToggle vibration = AddToggle(box, 3, "Vibration", GameText.SettingsVibration, "진동", shapes);
            SettingToggle calm = AddToggle(box, 4, "Calm", GameText.SettingsCalm, "흔들림 줄이기", shapes);
            SettingToggle leftHand = AddToggle(box, 5, "LeftHand", GameText.SettingsLeftHand, "띠를 왼쪽으로 당기기", shapes);
            SettingToggle fineAim = AddToggle(box, 6, "FineAim", GameText.SettingsFineAim, "더 곱게 겨누기", shapes);
            SettingToggle alwaysFast = AddToggle(box, 7, "AlwaysFast", GameText.SettingsAlwaysFast, "늘 빨리 감기", shapes);
            Button credits = PoolUi.AddButton(box, "CreditsButton", PoolUi.Middle, new Vector2(0f, -194f), new Vector2(240f, 52f), GameText.SettingsCredits, "크레딧과 라이선스", 20f);
            TMP_Text unsaved = PoolUi.AddLabel(box, "Unsaved", new Vector2(0f, -234f), new Vector2(304f, 22f), GameText.SaveFailed, "저장하지 못했다.", 15f);
            var panel = root.gameObject.AddComponent<SettingsPanel>();
            SceneFields.Fill(
                panel,
                ("_back", back),
                ("_credits", credits),
                ("_unsaved", unsaved.gameObject),
                ("_sounds", PoolArtBuilder.Load<SoundSetAsset>(PoolPaths.SoundSet)),
                ("_korean", korean),
                ("_english", english),
                ("_music", music),
                ("_effects", effects),
                ("_vibration", vibration),
                ("_calm", calm),
                ("_leftHand", leftHand),
                ("_fineAim", fineAim),
                ("_alwaysFast", alwaysFast));
            root.gameObject.SetActive(false);
            return panel;
        }

        internal static CreditsPages AddCredits(Transform content, PoolShapesAsset shapes)
        {
            const float ButtonsY = -250f;
            const float LawTextSize = 13f;
            RectTransform root = PoolTitleBuilder.AddPanel(content, "Credits", GameText.CreditsTitle, "크레딧", shapes, out RectTransform box, out Button back);
            PoolUi.AddPlate(box, "CreditsPlate", PoolUi.Middle, new Vector2(0f, 2f), new Vector2(314f, 444f), out _);
            RectTransform credits = UiSceneKit.CreateRect(box, "CreditsPage", PoolUi.Middle, Vector2.zero, Vector2.zero);
            PoolSceneBuilder.AddCredits(credits);

            RectTransform view = UiSceneKit.CreateRect(box, "LicenseView", PoolUi.Middle, new Vector2(0f, 2f), new Vector2(290f, 420f));
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Color.clear;
            RectTransform page = UiSceneKit.CreateRect(view, "LicenseText", Vector2.up, Vector2.zero, Vector2.zero);
            page.anchorMax = Vector2.one;
            page.pivot = new Vector2(0.5f, 1f);

            // 법의 글은 영어뿐이고 작게 많이 보인다. 가는 획의 한글 글꼴이 더 잘 읽힌다.
            TMP_Text text = PoolUi.Labels.AddNumber(page, PoolStrings.KoreanCode, LawTextSize, PoolUi.Ink);
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.TopLeft;
            page.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = page;
            scroll.viewport = view;
            scroll.horizontal = false;

            Button previous = AddTurn(box, "PreviousPageButton", -84f, true, shapes);
            Button next = AddTurn(box, "NextPageButton", 84f, false, shapes);
            PoolUi.AddPlate(box, "PageNumberPlate", PoolUi.Middle, new Vector2(0f, ButtonsY), new Vector2(92f, 40f), out _);
            TMP_Text number = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(box, "PageNumber", PoolUi.Middle, new Vector2(0f, ButtonsY), new Vector2(76f, 28f)), PoolStrings.EnglishCode, 18f, PoolUi.Ink);
            var pages = root.gameObject.AddComponent<CreditsPages>();
            SceneFields.Fill(
                pages,
                ("_back", back),
                ("_previous", previous),
                ("_next", next),
                ("_number", number),
                ("_credits", credits.gameObject),
                ("_reader", view.gameObject),
                ("_text", text),
                ("_scroll", scroll));
            SceneFields.FillArray(pages, "_files", System.Array.ConvertAll(PoolPaths.Licenses, path => (Object)PoolArtBuilder.Load<TextAsset>(path)));
            root.gameObject.SetActive(false);
            return pages;
        }

        /// <param name="picture">얻어야 하는 것이면 그 그림. 못 얻은 동안 흐려지고 자물쇠가 선다.</param>
        internal static ChoiceButton AddChoice(Image plate, PoolShapesAsset shapes, Vector2 mark, Image picture = null)
        {
            // 둥근 모서리의 테두리와 글 사이에 든다
            const float MarkSize = 13f;
            UiSceneKit.AddButton(plate).transition = Selectable.Transition.None;
            Image paw = PoolUi.AddImage(plate.transform, "ChosenMark", mark, Vector2.one * MarkSize, shapes.PawPrint, PoolUi.Ink);
            ChoiceButton choice = AddChoice(plate.GetComponent<Button>(), paw);
            if (picture != null) SceneFields.Fill(choice, ("_picture", picture), ("_lock", PoolUi.AddImage(plate.transform, "Lock", Vector2.zero, Vector2.one * 28f, PoolArtBuilder.Shape("Lock"), Color.white)));
            return choice;
        }

        /// <summary>벌써 있는 단추를 고르는 단추로 만든다: 고르면 노랗고 발자국이 찍힌다.</summary>
        internal static ChoiceButton AddChoice(Button button, Image paw)
        {
            var choice = button.gameObject.AddComponent<ChoiceButton>();
            SceneFields.Fill(choice, ("_plate", button.image), ("_mark", paw));
            SetColor(choice, "_chosenColor", PoolPalette.Lamp);
            return choice;
        }

        private static Button AddTurn(Transform box, string name, float x, bool isBack, PoolShapesAsset shapes)
        {
            PoolUi.AddPlate(box, name, PoolUi.Middle, new Vector2(x, -250f), new Vector2(60f, 48f), out Image plate);
            Image mark = PoolUi.AddImage(plate.transform, name + "Mark", Vector2.zero, Vector2.one * 20f, shapes.Chevron, PoolUi.Ink);
            if (isBack) mark.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            return UiSceneKit.AddButton(plate);
        }

        private static RectTransform AddRow(Transform box, int index, string name, string key, string preview, float labelWidth)
        {
            RectTransform row = UiSceneKit.CreateRect(box, name + "Row", PoolUi.Middle, new Vector2(0f, RowsTop - RowStep * index), new Vector2(RowWidth, RowHeight));
            TMP_Text label = PoolUi.AddLabel(row, name + "Label", new Vector2(LabelLeft + labelWidth * 0.5f, 0f), new Vector2(labelWidth, 26f), key, preview, RowTextSize);
            label.alignment = TextAlignmentOptions.CaplineLeft;
            return row;
        }

        // 말의 이름은 그 말로, 그 말의 글꼴로 적는다: 지금 말을 못 읽는 사람이 찾는 단추다
        private static ChoiceButton AddLanguage(Transform row, PoolShapesAsset shapes, string name, string word, string code, float x)
        {
            PoolUi.AddPlate(row, name, PoolUi.Middle, new Vector2(x, 0f), new Vector2(92f, RowHeight), out Image plate);
            TMP_Text text = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(plate.transform, name + "Text", PoolUi.Middle, Vector2.zero, new Vector2(64f, 26f)), code, 16f, PoolUi.Ink);
            text.text = word;
            return AddChoice(plate, shapes, new Vector2(-34f, 11f));
        }

        private static SettingToggle AddToggle(Transform box, int index, string name, string key, string preview, PoolShapesAsset shapes)
        {
            const float TrackX = 112f;
            const float KnobX = 14f;
            RectTransform row = AddRow(box, index, name, key, preview, 210f);
            var touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UiSceneKit.AddButton(touch).transition = Selectable.Transition.None;
            Image track = PoolUi.AddImage(row, name + "Track", new Vector2(TrackX, 0f), new Vector2(60f, 32f), shapes.Plate, Off);
            track.type = Image.Type.Sliced;
            track.pixelsPerUnitMultiplier = shapes.Plate.rect.height / shapes.Plate.pixelsPerUnit * 100f / 32f;
            Image knob = PoolUi.AddImage(track.transform, name + "Knob", Vector2.zero, Vector2.one * 24f, shapes.Disc, Color.white);
            var toggle = row.gameObject.AddComponent<SettingToggle>();
            SceneFields.Fill(toggle, ("_track", track), ("_knob", knob.rectTransform));
            SetColor(toggle, "_onColor", On);
            SetColor(toggle, "_offColor", Off);
            SetNumber(toggle, "_knobX", KnobX);
            return toggle;
        }

        private static SettingVolume AddVolume(Transform box, int index, string name, string key, string preview, PoolShapesAsset shapes)
        {
            const int Steps = 5;
            const float PipStep = 13f;
            const float PipsMiddle = 72f;
            RectTransform row = AddRow(box, index, name, key, preview, 140f);
            Button less = AddStep(row, name + "LessButton", PipsMiddle - 56f, false, shapes);
            Button more = AddStep(row, name + "MoreButton", PipsMiddle + 56f, true, shapes);
            var pips = new Object[Steps];
            for (int i = 0; i < Steps; i++) pips[i] = PoolUi.AddImage(row, name + "Pip" + i, new Vector2(PipsMiddle + (i - (Steps - 1) * 0.5f) * PipStep, 0f), new Vector2(9f, 26f), shapes.Square, Off);
            var volume = row.gameObject.AddComponent<SettingVolume>();
            SceneFields.Fill(volume, ("_lessButton", less), ("_moreButton", more));
            SceneFields.FillArray(volume, "_pips", pips);
            SetColor(volume, "_onColor", On);
            SetColor(volume, "_offColor", Off);
            return volume;
        }

        private static Button AddStep(Transform row, string name, float x, bool isMore, PoolShapesAsset shapes)
        {
            PoolUi.AddPlate(row, name, PoolUi.Middle, new Vector2(x, 0f), Vector2.one * RowHeight, out Image plate);
            PoolUi.AddImage(plate.transform, name + "Bar", Vector2.zero, new Vector2(16f, 4f), shapes.Square, PoolUi.Ink);
            if (isMore) PoolUi.AddImage(plate.transform, name + "Post", Vector2.zero, new Vector2(4f, 16f), shapes.Square, PoolUi.Ink);
            return UiSceneKit.AddButton(plate);
        }

        private static void SetColor(Object target, string field, Color value)
        {
            var serialized = new SerializedObject(target);
            SceneFields.Find(serialized, field).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetNumber(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            SceneFields.Find(serialized, field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
