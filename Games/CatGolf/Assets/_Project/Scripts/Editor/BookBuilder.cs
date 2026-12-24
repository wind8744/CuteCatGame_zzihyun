using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.UI;
using CatGames.UI.SceneBuilding;
using TMPro;
using static CatGames.CatGolf.Editor.GolfUiKit;

namespace CatGames.CatGolf.Editor
{
    /// <summary>규칙서의 창을 만든다. 타이틀과 홀의 씬에 같은 것이 하나씩 있다. 누를 것은 모두 아래의 갈피와 줄에 모은다.</summary>
    internal static class BookBuilder
    {
        private const float PageWidth = 372f;
        private const float PageBottom = 112f;
        private const float PageTop = 6f;
        private const float BarHeight = 66f;
        private const int Columns = 3;

        private static Color Cover => new Color32(0x3A, 0x7A, 0x68, 0xFF);
        private static Color Shadow => new Color32(0x4A, 0x44, 0x4C, 0xFF);

        public static RulebookPanel Add(RectTransform canvas, out RectTransform area)
        {
            WindowMotion window = AddWindow(canvas, "RulebookPanel", Cover, out area, out RectTransform body);
            RectTransform page = UiSceneKit.CreateRect(body, "BookPage", Bottom, Vector2.zero, Vector2.zero);
            page.anchorMax = Top;
            page.offsetMin = new Vector2(-PageWidth * 0.5f, PageBottom);
            page.offsetMax = new Vector2(PageWidth * 0.5f, -PageTop);
            Slice(page, "SPR_Book_Page").raycastTarget = true;
            var swipe = page.gameObject.AddComponent<PageSwipe>();
            RectTransform sheet = UiSceneKit.CreateFill(page, "BookSheet");
            var turn = sheet.gameObject.AddComponent<BookPageTurn>();

            BookCoursePage course = AddCoursePage(sheet);
            BookRulesPage rules = AddRulesPage(sheet);
            BookBallsPage balls = AddBallsPage(sheet);
            CreditsSheet credits = AddCredits(sheet, 78f);
            Button replay = AddWideButton(credits.transform, "ReplayButton", Bottom, new Vector2(0f, 50f), new Vector2(270f, 60f), true, GolfStrings.EndingAgain, "마지막 장면 다시 보기", GolfSoundId.UiTap, 20f);
            ChoiceButton[] tabs = AddTabs(body, out GameObject newMark, out GameObject newBallMark);

            RectTransform bar = AddPlate(body, "BookBar", Bottom, new Vector2(0f, BarHeight * 0.5f + 2f), new Vector2(380f, BarHeight));
            Button close = AddArtButton(bar, "BookCloseButton", Middle, new Vector2(-154f, 0f), "SPR_CloseButton", GolfSoundId.UiBack);
            RectTransform titleRect = UiSceneKit.CreateRect(bar, "BookTitle", Middle, new Vector2(-28f, 0f), new Vector2(180f, 34f));
            TMP_Text title = AddLine(titleRect, GameText.BookRules, "조문", 21f);
            RectTransform turning = UiSceneKit.CreateRect(bar, "Turning", Middle, new Vector2(122f, 0f), new Vector2(120f, BarHeight));
            Button previous = AddArtButton(turning, "BookPreviousButton", Middle, new Vector2(-32f, 0f), "SPR_BackButton", GolfSoundId.UiTap);
            Button next = AddArtButton(turning, "BookNextButton", Middle, new Vector2(32f, 0f), "SPR_BackButton", GolfSoundId.UiTap);
            next.transform.localScale = new Vector3(-1f, 1f, 1f);
            foreach (Button button in new[] { previous, next }) FadeWhenOff(button);
            SceneFields.FillArray(bar.gameObject.AddComponent<HandMirror>(), "_targets", close.transform, titleRect, turning);

            var panel = window.gameObject.AddComponent<RulebookPanel>();
            SceneFields.Fill(
                panel,
                ("_window", window),
                ("_sounds", Sounds()),
                ("_close", close),
                ("_previous", previous),
                ("_next", next),
                ("_turn", turn),
                ("_swipe", swipe),
                ("_title", EventOf(title)),
                ("_newMark", newMark),
                ("_newBallMark", newBallMark),
                ("_course", course),
                ("_rules", rules),
                ("_balls", balls),
                ("_credits", credits),
                ("_replay", replay));
            SceneFields.FillArray(panel, "_tabs", tabs);
            window.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>크레딧의 한 장. 엔딩도 같은 것을 쓴다.</summary>
        /// <param name="bottom">글이 끝나는 자리 (장의 아래에서).</param>
        public static CreditsSheet AddCredits(RectTransform parent, float bottom)
        {
            RectTransform root = UiSceneKit.CreateFill(parent, "CreditsSheet");
            TMP_Text title = AddLine(UiSceneKit.CreateRect(root, "CreditsTitle", Top, new Vector2(0f, -44f), new Vector2(320f, 36f)), GameText.Credit(0, true), "고양이 골프 규칙서", 26f);
            Image picture = AddEmptyPicture(UiSceneKit.CreateRect(root, "CreditsPicture", Top, new Vector2(0f, -190f), new Vector2(220f, 220f)));
            RectTransform bodyRect = UiSceneKit.CreateFill(root, "CreditsBody");
            bodyRect.offsetMin = new Vector2(26f, bottom);
            bodyRect.offsetMax = new Vector2(-26f, -320f);
            TMP_Text body = AddText(bodyRect, GameText.Credit(0, false), "Cat Games", 18f, TextAlignmentOptions.Top);
            var sheet = root.gameObject.AddComponent<CreditsSheet>();
            SceneFields.Fill(sheet, ("_title", EventOf(title)), ("_body", EventOf(body)), ("_bodyRect", bodyRect), ("_picture", picture));
            SetNumber(sheet, "_pictureBottom", 322f);
            SetNumber(sheet, "_titleBottom", 86f);
            return sheet;
        }

        private static BookCoursePage AddCoursePage(RectTransform sheet)
        {
            const float CardHeight = 96f;
            const float SlotWidth = 112f;
            const float SlotHeight = 160f;
            const float FirstRow = -200f;
            RectTransform root = UiSceneKit.CreateFill(sheet, "CoursePage");
            RectTransform window = UiSceneKit.CreateRect(root, "Card", Top, new Vector2(0f, -14f - CardHeight * 0.5f), new Vector2(PageWidth - 26f, CardHeight));
            window.gameObject.AddComponent<RectMask2D>();
            Image card = AddEmptyPicture(UiSceneKit.CreateRect(window, "CardPicture", Middle, Vector2.zero, new Vector2(PageWidth - 26f, (PageWidth - 26f) * 420f / 900f)));
            RectTransform namePlate = AddPlate(window, "CourseNamePlate", Vector2.zero, new Vector2(95f, 22f), new Vector2(178f, 34f));
            TMP_Text name = AddLine(UiSceneKit.CreateRect(namePlate, "CourseName", Middle, Vector2.zero, new Vector2(160f, 28f)), GameText.Course(0), "거실", 19f);
            RectTransform stampPlate = AddPlate(window, "CourseStampPlate", new Vector2(1f, 0f), new Vector2(-72f, 22f), new Vector2(132f, 34f));
            TMP_Text stamps = AddLine(UiSceneKit.CreateRect(stampPlate, "CourseStamps", Middle, Vector2.zero, new Vector2(118f, 28f)), GameText.BookStamps, "도장 0/27", 16f);

            var slots = new Object[HoleNumbers.CourseLength];
            for (int i = 0; i < slots.Length; i++)
            {
                var place = new Vector2((i % Columns - 1) * (SlotWidth + 4f), FirstRow - i / Columns * (SlotHeight + 5f));
                slots[i] = AddHoleSlot(root, "HoleSlot" + (i + 1), place, new Vector2(SlotWidth, SlotHeight));
            }

            var page = root.gameObject.AddComponent<BookCoursePage>();
            SceneFields.Fill(page, ("_card", card), ("_name", EventOf(name)), ("_stamps", EventOf(stamps)));
            SceneFields.FillArray(page, "_slots", slots);
            SceneFields.FillArray(page, "_maps", Maps());
            return page;
        }

        private static HoleSlot AddHoleSlot(RectTransform page, string name, Vector2 place, Vector2 size)
        {
            RectTransform root = UiSceneKit.CreateRect(page, name, Top, place, size);
            RectTransform body = UiSceneKit.CreateFill(root, "SlotBody");
            Image plate = Slice(body, "SPR_Book_Slot_Open");
            Button button = root.gameObject.AddComponent<Button>();
            plate.raycastTarget = true;
            button.targetGraphic = plate;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Image map = AddPicture(UiSceneKit.CreateRect(body, "SlotMap", Middle, new Vector2(0f, 7f), new Vector2(52f, 88.7f)), GolfArtBuilder.Ui("SPR_Mini_01"));
            RectTransform padlock = AddPicture(body, "SlotLock", "SPR_Book_Lock", Middle, new Vector2(0f, 7f), 1.2f);
            TMP_Text number = Labels.AddNumber(UiSceneKit.CreateRect(body, "SlotNumber", Middle, new Vector2(-39f, 60f), new Vector2(26f, 22f)), GolfStrings.KoreanCode, 18f, Ink);
            TMP_Text best = Labels.AddNumber(UiSceneKit.CreateRect(body, "SlotBest", Middle, new Vector2(40f, 60f), new Vector2(26f, 22f)), GolfStrings.KoreanCode, 18f, Ink);
            AddPicture(best.rectTransform, "SlotStrokes", "SPR_Hud_Strokes", Middle, new Vector2(-21f, 0f), 0.62f);
            var stamps = new Object[]
            {
                AddStamp(body, "SlotIn", new Vector2(-30f, -57f), 27f, "SPR_Stamp_Cup"),
                AddStamp(body, "SlotPar", new Vector2(0f, -57f), 27f, "SPR_Stamp_Flag"),
                AddStamp(body, "SlotTrick", new Vector2(30f, -57f), 27f, "SPR_Stamp_Paw"),
            };
            var slot = root.gameObject.AddComponent<HoleSlot>();
            SceneFields.Fill(
                slot,
                ("_plate", plate),
                ("_open", GolfArtBuilder.Ui("SPR_Book_Slot_Open")),
                ("_now", GolfArtBuilder.Ui("SPR_Book_Slot_Now")),
                ("_locked", GolfArtBuilder.Ui("SPR_Book_Slot_Locked")),
                ("_body", body),
                ("_map", map),
                ("_lock", padlock.gameObject),
                ("_number", number),
                ("_best", best));
            SceneFields.FillArray(slot, "_stamps", stamps);
            return slot;
        }

        private static BookRulesPage AddRulesPage(RectTransform sheet)
        {
            const float LineHeight = 67f;
            RectTransform root = UiSceneKit.CreateFill(sheet, "RulesPage");
            var lines = new Object[HoleNumbers.CourseLength];
            for (int i = 0; i < lines.Length; i++)
            {
                RectTransform row = UiSceneKit.CreateRect(root, "RuleLine" + (i + 1), Top, new Vector2(0f, -18f - LineHeight * (i + 0.5f)), new Vector2(PageWidth - 28f, LineHeight));
                TMP_Text number = AddLine(UiSceneKit.CreateRect(row, "RuleNumber", Left, new Vector2(40f, 0f), new Vector2(58f, 26f)), GameText.BookArticle, "제1조", 16f);
                TMP_Text text = AddText(UiSceneKit.CreateRect(row, "RuleText", Left, new Vector2(204f, 0f), new Vector2(262f, 60f)), GameText.Rule(HoleNumbers.First), "공은 톡 친다.", 16f, TextAlignmentOptions.Left);
                RectTransform mark = AddPicture(row, "RuleNew", "SPR_New_Mark", Left, new Vector2(12f, 14f), 0.7f);
                var line = row.gameObject.AddComponent<RuleLine>();
                SceneFields.Fill(line, ("_number", EventOf(number)), ("_text", EventOf(text)), ("_new", mark.gameObject));
                lines[i] = line;
            }

            var page = root.gameObject.AddComponent<BookRulesPage>();
            SceneFields.FillArray(page, "_lines", lines);
            root.gameObject.SetActive(false);
            return page;
        }

        private static BookBallsPage AddBallsPage(RectTransform sheet)
        {
            const float SlotWidth = 110f;
            const float SlotHeight = 114f;
            RectTransform root = UiSceneKit.CreateFill(sheet, "BallsPage");
            Object[] icons = BallIcons();
            var slots = new Object[icons.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var place = new Vector2((i % Columns - 1) * (SlotWidth + 5f), -18f - SlotHeight * 0.5f - i / Columns * (SlotHeight + 5f));
                RectTransform rect = AddPlate(root, "BallSlot" + (BallKind)i, Top, place, new Vector2(SlotWidth, SlotHeight), "SPR_Book_Slot_Open");
                AddSound(UiSceneKit.AddButton(rect.GetComponent<Image>()), GolfSoundId.UiTap);
                Image icon = AddPicture(UiSceneKit.CreateRect(rect, "BallIcon", Middle, new Vector2(0f, 12f), Vector2.one * 62f), (Sprite)icons[i]);
                TMP_Text name = AddLine(UiSceneKit.CreateRect(rect, "BallName", Bottom, new Vector2(0f, 21f), new Vector2(SlotWidth - 14f, 24f)), GameText.Ball((BallKind)i), "방울공", 15f, 9f);
                RectTransform mark = AddPicture(rect, "BallNew", "SPR_New_Mark", Vector2.up, new Vector2(16f, -16f), 0.7f);
                var slot = rect.gameObject.AddComponent<BallSlot>();
                SceneFields.Fill(
                    slot,
                    ("_plate", rect.GetComponent<Image>()),
                    ("_plain", GolfArtBuilder.Ui("SPR_Book_Slot_Open")),
                    ("_chosen", GolfArtBuilder.Ui("SPR_Book_Slot_Now")),
                    ("_missing", GolfArtBuilder.Ui("SPR_Book_Slot_Locked")),
                    ("_icon", icon),
                    ("_name", EventOf(name)),
                    ("_new", mark.gameObject));
                var serialized = new UnityEditor.SerializedObject(slot);
                SceneFields.Find(serialized, "_shadow").colorValue = Shadow;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                slots[i] = slot;
            }

            TMP_Text hint = AddText(UiSceneKit.CreateRect(root, "BallHint", Top, new Vector2(0f, -546f), new Vector2(PageWidth - 50f, 84f)), GameText.BallOwned, "누르면 이 공으로 친다.", 18f, TextAlignmentOptions.Center);
            hint.gameObject.AddComponent<EvenLines>();
            var page = root.gameObject.AddComponent<BookBallsPage>();
            SceneFields.Fill(page, ("_hint", EventOf(hint)));
            SceneFields.FillArray(page, "_slots", slots);
            root.gameObject.SetActive(false);
            return page;
        }

        // 갈피의 평평한 아래는 줄의 바탕 뒤로 들어간다. 그래서 줄보다 먼저 만든다.
        private static ChoiceButton[] AddTabs(RectTransform body, out GameObject newMark, out GameObject newBallMark)
        {
            const float Line = 86f;
            string[] arts = { "Living", "Backyard", "Alley", "Lawn", "Rules", "Balls", "Credits" };
            var tabs = new ChoiceButton[arts.Length];
            newMark = null;
            newBallMark = null;
            for (int i = 0; i < arts.Length; i++)
            {
                string art = "SPR_Book_Tab_" + arts[i];
                RectTransform tab = AddPicture(body, "Tab" + arts[i], art, Bottom, new Vector2((i - (arts.Length - 1) * 0.5f) * 52f, Line));
                tabs[i] = AddChoice(tab, art, art, 5f);
                if (i == ProgressRules.CourseCount) newMark = AddTabMark(tab, "TabNew");
                if (i == ProgressRules.CourseCount + 1) newBallMark = AddTabMark(tab, "TabBallsNew");
            }

            return tabs;
        }

        private static GameObject AddTabMark(RectTransform tab, string name)
        {
            return AddPicture(tab, name, "SPR_New_Mark", Vector2.one, new Vector2(-7f, -5f), 0.8f).gameObject;
        }

        // 첫 장과 마지막 장에서 갈 곳이 없는 단추는 옅어진다
        private static void FadeWhenOff(Button button)
        {
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.78f, 0.7f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.3f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
        }
    }
}
