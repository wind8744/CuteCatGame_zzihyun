using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.UI;
using CatGames.UI.SceneBuilding;
using TMPro;
using static CatGames.CatGolf.Editor.GolfUiKit;

namespace CatGames.CatGolf.Editor
{
    /// <summary>설정, 오늘의 홀, 털 고르기의 창을 만든다. 설정은 타이틀과 홀의 씬에 같은 것이 하나씩 있다.</summary>
    internal static class WindowBuilder
    {
        // 가장 작은 화면에서 창이 커지면(RoomyArea) 한 줄이 44 pt 다
        private const float RowHeight = 57f;
        private const float SettingsNeed = 727f;
        private const float RowWidth = 330f;
        private const float RowText = 18f;
        private const float SwitchWidth = 156f / ArtScale;
        private const float SwitchHeight = 96f / ArtScale;
        private const float CloseLine = 44f;
        private const int VolumeSteps = 10;
        private const int WeekLength = 7;
        private const int Weeks = 4;

        // 닫기 단추가 밑의 단추들 위에 얹히므로 일시정지보다 짙게 덮는다
        private static Color Shade => new Color32(0x26, 0x20, 0x24, 0xD8);

        public static SettingsPanel AddSettings(RectTransform canvas, out RectTransform area)
        {
            WindowMotion window = AddWindow(canvas, "SettingsPanel", Shade, out area, out RectTransform body);
            RectTransform room = AddRoom(body, SettingsNeed);
            RectTransform page = AddPlate(room, "SettingsPage", Middle, new Vector2(0f, 38f), new Vector2(370f, 636f), "SPR_Book_Page");
            AddLine(UiSceneKit.CreateRect(page, "SettingsTitle", Top, new Vector2(0f, -32f), new Vector2(300f, 34f)), GolfStrings.TitleSettings, "설정", 26f);

            int row = 0;
            RectTransform language = AddRow(page, "LanguageRow", row++, GolfStrings.SettingLanguage, "언어", 100f);
            ChoiceButton korean = AddLanguage(language, "KoreanButton", -152f, GolfStrings.KoreanCode, "한국어");
            ChoiceButton english = AddLanguage(language, "EnglishButton", -50f, GolfStrings.EnglishCode, "English");
            Slider music = AddSlider(AddRow(page, "MusicRow", row++, GolfStrings.SettingMusic, "음악", 100f), "MusicSlider");
            Slider effects = AddSlider(AddRow(page, "EffectsRow", row++, GolfStrings.SettingEffects, "효과음", 100f), "EffectsSlider");
            SettingSwitch vibration = AddSwitch(page, "VibrationSwitch", row++, GolfStrings.SettingVibration, "진동");
            SettingSwitch calm = AddSwitch(page, "CalmSwitch", row++, GolfStrings.SettingCalm, "흔들림 줄이기");
            SettingSwitch leftHand = AddSwitch(page, "LeftHandSwitch", row++, GolfStrings.SettingLeftHand, "왼손으로 하기");
            SettingSwitch pull = AddSwitch(page, "PullSwitch", row++, GolfStrings.SettingPull, "당긴 쪽으로 치기");
            SettingSwitch autoSlow = AddSwitch(page, "AutoSlowSwitch", row++, GolfStrings.SettingAutoSlow, "덮칠 때 저절로 느려지기");
            SettingSwitch slower = AddSwitch(page, "SlowerSwitch", row++, GolfStrings.SettingSlower, "덮칠 때 더 느리게");
            SettingSwitch ghost = AddSwitch(page, "GhostSwitch", row, GolfStrings.SettingGhost, "어제의 나 (가장 잘한 판)");
            Button close = AddArtButton(room, "SettingsCloseButton", Bottom, new Vector2(0f, CloseLine), "SPR_CloseButton", GolfSoundId.UiBack);

            var panel = window.gameObject.AddComponent<SettingsPanel>();
            SceneFields.Fill(
                panel,
                ("_window", window),
                ("_close", close),
                ("_sounds", Sounds()),
                ("_korean", korean),
                ("_english", english),
                ("_music", music),
                ("_effects", effects),
                ("_vibration", vibration),
                ("_calm", calm),
                ("_leftHand", leftHand),
                ("_pullForward", pull),
                ("_autoSlow", autoSlow),
                ("_slower", slower),
                ("_ghost", ghost));
            window.gameObject.SetActive(false);
            return panel;
        }

        public static DailyPanel AddDaily(RectTransform canvas, out RectTransform area)
        {
            WindowMotion window = AddWindow(canvas, "DailyPanel", Shade, out area, out RectTransform body);
            RectTransform page = AddPlate(body, "DailyPage", Middle, new Vector2(0f, 34f), new Vector2(358f, 560f), "SPR_Book_Page");
            TMP_Text date = AddLine(UiSceneKit.CreateRect(page, "DailyDate", Top, new Vector2(0f, -40f), new Vector2(310f, 36f)), GameText.DateLine, "12월 24일의 홀", 26f);

            RectTransform slot = AddPlate(page, "DailySlot", Top, new Vector2(-98f, -154f), new Vector2(120f, 176f), "SPR_Book_Slot_Open");
            Image map = AddPicture(UiSceneKit.CreateRect(slot, "DailyMap", Middle, Vector2.zero, new Vector2(90f, 153f)), GolfArtBuilder.Ui("SPR_Mini_01"));
            TMP_Text room = AddText(UiSceneKit.CreateRect(page, "DailyRoom", Top, new Vector2(68f, -122f), new Vector2(188f, 56f)), GameText.HoleName(HoleNumbers.First), "첫 톡", 24f, TextAlignmentOptions.Center);
            TMP_Text record = AddText(UiSceneKit.CreateRect(page, "DailyRecord", Top, new Vector2(68f, -192f), new Vector2(188f, 64f)), GameText.DailyFresh, "아직 안 해 본 홀", 17f, TextAlignmentOptions.Center);

            StampSlot trick = AddPaw(slot, "DailyTrick", new Vector2(46f, -72f), 40f);
            var days = new Object[WeekLength * Weeks];
            for (int i = 0; i < days.Length; i++)
            {
                var place = new Vector2((i % WeekLength - (WeekLength - 1) * 0.5f) * 43f, -276f - i / WeekLength * 38f);
                days[i] = AddPicture(UiSceneKit.CreateRect(page, "Day" + i.ToString("00"), Top, place, Vector2.one * 32f), GolfArtBuilder.Ui("SPR_Daily_None"));
            }

            Button play = AddWideButton(page, "DailyPlayButton", Bottom, new Vector2(0f, 68f), new Vector2(230f, 64f), true, GolfStrings.DailyPlay, "하러 가기", GolfSoundId.UiTap, 24f);
            Button close = AddArtButton(body, "DailyCloseButton", Bottom, new Vector2(0f, CloseLine), "SPR_CloseButton", GolfSoundId.UiBack);
            var panel = window.gameObject.AddComponent<DailyPanel>();
            SceneFields.Fill(
                panel,
                ("_window", window),
                ("_close", close),
                ("_play", play),
                ("_sounds", Sounds()),
                ("_set", GolfArtBuilder.Load<DailySetAsset>(GolfPaths.DailySet)),
                ("_date", EventOf(date)),
                ("_room", EventOf(room)),
                ("_record", EventOf(record)),
                ("_map", map),
                ("_trick", trick),
                ("_holed", GolfArtBuilder.Ui("SPR_Daily_Cup")),
                ("_none", GolfArtBuilder.Ui("SPR_Daily_None")));
            SceneFields.FillArray(panel, "_maps", DailyMaps());
            SceneFields.FillArray(panel, "_days", days);
            window.gameObject.SetActive(false);
            return panel;
        }

        // 고양이가 보이게 화면의 아래만 쓴다. 위의 빈 곳을 눌러도 닫힌다.
        public static FurPanel AddFurs(RectTransform canvas, out RectTransform area)
        {
            const float Height = 200f;
            const float Depth = 80f;
            const float IconGrow = 1.3f;
            WindowMotion window = AddWindow(canvas, "FurPanel", Color.clear, out area, out RectTransform body);
            Button outside = UiSceneKit.AddButton(window.GetComponent<Image>());
            outside.transition = Selectable.Transition.None;
            AddSound(outside, GolfSoundId.UiBack);

            RectTransform sheet = AddPlate(body, "FurSheet", Bottom, new Vector2(0f, (Height - Depth) * 0.5f), new Vector2(378f, Height + Depth), "SPR_Result_Band");
            sheet.GetComponent<Image>().raycastTarget = true;
            AddLine(UiSceneKit.CreateRect(sheet, "FurTitle", Top, new Vector2(-24f, -34f), new Vector2(250f, 32f)), GolfStrings.FurTitle, "어떤 고양이?", 22f);
            Button close = AddArtButton(sheet, "FurCloseButton", Vector2.one, new Vector2(-38f, -36f), "SPR_CloseButton", GolfSoundId.UiBack);
            string[] furs = HeroFurs.All;
            var choices = new Object[furs.Length];
            for (int i = 0; i < furs.Length; i++)
            {
                RectTransform slot = AddPlate(sheet, "Fur" + furs[i], Top, new Vector2((i - (furs.Length - 1) * 0.5f) * 114f, -124f), new Vector2(104f, 108f), "SPR_Book_Slot_Open");
                AddPicture(slot, "FurIcon", "SPR_FurIcon_" + furs[i], Middle, new Vector2(3f, 2f), IconGrow);
                choices[i] = AddChoice(slot, "SPR_Book_Slot_Open", "SPR_Book_Slot_Now", 4f);
            }

            var panel = window.gameObject.AddComponent<FurPanel>();
            SceneFields.Fill(panel, ("_window", window), ("_close", close), ("_outside", outside));
            SceneFields.FillArray(panel, "_furs", choices);
            window.gameObject.SetActive(false);
            return panel;
        }

        private static RectTransform AddRow(RectTransform page, string name, int index, string key, string preview, float labelWidth)
        {
            const float FirstRow = -80f;
            RectTransform row = UiSceneKit.CreateRect(page, name, Top, new Vector2(0f, FirstRow - index * RowHeight), new Vector2(RowWidth, RowHeight));
            RectTransform label = UiSceneKit.CreateRect(row, name + "Text", Left, new Vector2(8f + labelWidth * 0.5f, 0f), new Vector2(labelWidth, 32f));
            AddLine(label, key, preview, RowText).alignment = TextAlignmentOptions.CaplineLeft;
            return row;
        }

        private static ChoiceButton AddLanguage(RectTransform row, string name, float x, string code, string text)
        {
            RectTransform rect = AddPlate(row, name, Right, new Vector2(x, 0f), new Vector2(98f, 46f), "SPR_WideButton_Plain_Normal");
            TMP_Text label = Labels.AddNumber(UiSceneKit.CreateRect(rect, name + "Text", Middle, new Vector2(0f, 2f), new Vector2(88f, 28f)), code, 17f, Ink);
            label.text = text;
            Reach(rect.GetComponent<Image>(), RowHeight);
            return AddChoice(rect, "SPR_WideButton_Plain_Normal", "SPR_WideButton_Accent_Normal", 0f);
        }

        // 줄 전체를 누른다
        private static SettingSwitch AddSwitch(RectTransform page, string name, int index, string key, string preview)
        {
            RectTransform row = AddRow(page, name, index, key, preview, 246f);
            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button button = UiSceneKit.AddButton(touch);
            button.transition = Selectable.Transition.None;
            AddSound(button, GolfSoundId.UiTap);
            Image picture = AddPicture(UiSceneKit.CreateRect(row, name + "Picture", Right, new Vector2(-8f - SwitchWidth * 0.5f, 0f), new Vector2(SwitchWidth, SwitchHeight)), GolfArtBuilder.Ui("SPR_Toggle_On"));
            var setting = row.gameObject.AddComponent<SettingSwitch>();
            SceneFields.Fill(setting, ("_picture", picture), ("_on", GolfArtBuilder.Ui("SPR_Toggle_On")), ("_off", GolfArtBuilder.Ui("SPR_Toggle_Off")));
            return setting;
        }

        private static Slider AddSlider(RectTransform row, string name)
        {
            const float Width = 200f;
            const float KnobSize = 34f;
            const float TrackHeight = 48f / ArtScale;
            RectTransform rect = UiSceneKit.CreateRect(row, name, Right, new Vector2(-4f - Width * 0.5f, 0f), new Vector2(Width, RowHeight));
            Image touch = rect.gameObject.AddComponent<Image>();
            touch.color = Color.clear;

            RectTransform track = UiSceneKit.CreateRect(rect, "Track", Middle, Vector2.zero, new Vector2(Width - KnobSize * 0.5f, TrackHeight));
            Slice(track, "SPR_Slider_Track");
            RectTransform run = UiSceneKit.CreateRect(rect, "Run", Middle, Vector2.zero, new Vector2(Width - KnobSize, TrackHeight));
            RectTransform fill = UiSceneKit.CreateFill(run, "Fill");
            Slice(fill, "SPR_Slider_Fill");
            fill.sizeDelta = new Vector2(KnobSize * 0.5f, 0f);
            RectTransform knob = UiSceneKit.CreateRect(run, "Knob", Left, Vector2.zero, new Vector2(KnobSize, KnobSize - TrackHeight));
            knob.anchorMin = Vector2.zero;
            knob.anchorMax = new Vector2(0f, 1f);
            Image picture = AddPicture(knob, GolfArtBuilder.Ui("SPR_Slider_Knob"));

            var slider = rect.gameObject.AddComponent<Slider>();
            slider.targetGraphic = picture;
            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.minValue = 0f;
            slider.maxValue = VolumeSteps;
            slider.wholeNumbers = true;
            slider.value = VolumeSteps;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }
    }
}
