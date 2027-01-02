using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.UI.SceneBuilding;
using TMPro;

namespace CatGames.CatPool.Editor
{
    /// <summary>벽시계 화면을 짠다 (허브 §10.1): 위에 단추 셋, 창 앞에 건 숫자판, 그 밑에 고른 시각의 카드, 맨 밑에 단추. 가장 작은 화면 (320×568) 에 꼭 맞는 크기로 짜고 나머지는 FitBox 가 키운다.</summary>
    internal static class PoolClockBuilder
    {
        private const float Width = 320f;
        private const float Height = 560f;
        private const float DialY = 120f;
        private const float DialSize = 286f;
        private const float HourRadius = 121f;
        private const float HourSize = 44f;

        // 시각의 표시는 누르는 자리보다 작다: 나무 테에 닿지 않는다
        private const float MarkSize = 36f;
        private const float RowY = -230f;
        private const float RowHeight = 46f;
        private const float RowWidth = CardWidth;
        private const float CardY = -122f;
        private const float CardWidth = 312f;

        // 숫자판의 귀퉁이에 서는 단추. 바깥 변이 카드의 변에 맞고, 둥근 테에 닿지 않는 폭이다.
        private const float CornerWidth = 60f;
        private const float CornerX = 134f;
        private const float CornerY = 252f;
        private const int OnTheClock = 12;
        private const int MostSlots = 6;

        internal static ClockPanel Build(Transform parent, out Button back)
        {
            RectTransform root = UiSceneKit.CreateFill(parent, nameof(ClockPanel));
            RectTransform box = PoolUi.AddFitBox(root, "Box", new Vector2(Width, Height));
            var shapes = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes);
            var panel = root.gameObject.AddComponent<ClockPanel>();
            PoolUi.AddShop(box);
            Image sky = AddWindow(box);
            RectTransform dial = UiSceneKit.CreateRect(box, "Dial", PoolUi.Middle, new Vector2(0f, DialY), Vector2.one * DialSize);
            PoolUi.AddImage(dial, "Face", Vector2.zero, Vector2.one * DialSize, PoolArtBuilder.Ui("SPR_Clock_Dial"), Color.white);
            RectTransform hand = AddHand(dial, shapes);
            var hours = new Object[OnTheClock - 1];
            int count = 0;
            for (int hour = 1; hour <= OnTheClock; hour++)
            {
                Vector2 place = Quaternion.Euler(0f, 0f, -30f * hour) * Vector2.up * HourRadius;
                if (NightHours.IndexOf(hour) >= 0 || hour == ClockPanel.EndingHour) hours[count++] = AddHour(dial, hour, place, shapes);
                else AddNumber(dial, "Number" + hour, place, hour).alpha = 0.35f;
            }

            back = AddBack(box, shapes);
            Button shelf = PoolUi.AddButton(box, "ShelfButton", PoolUi.Middle, new Vector2(126f, CornerY), new Vector2(CornerWidth, 44f), GameText.ShelfTitle, "한 수", 18f);

            // 숫자판의 왼쪽 밑. 둘이서로 바꾸면 돌아갈 데를 적는다.
            Button duo = PoolUi.AddButton(box, "DuoButton", PoolUi.Middle, new Vector2(-126f, -12f), new Vector2(CornerWidth, 44f), GameText.DuoTitle, "둘이서", 18f);
            RectTransform soloRect = UiSceneKit.CreateFill(duo.transform, "SoloText");
            soloRect.offsetMin = Vector2.one * 9f;
            soloRect.offsetMax = Vector2.one * -9f;
            TMP_Text solo = PoolUi.Labels.AddLabel(soloRect, GameText.DuoSolo, "혼자서", 18f, PoolUi.LeastTextSize, PoolUi.Ink);
            solo.gameObject.SetActive(false);
            ClockCard card = AddCard(box, shapes);
            RectTransform actions = PoolUi.AddRow(box, "Actions", new Vector2(0f, RowY), new Vector2(RowWidth, RowHeight));
            Button play = PoolUi.AddButton(actions, "PlayButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.ClockPlay, "친다");
            PoolUi.Stress(play);
            Button resume = PoolUi.AddButton(actions, "ResumeButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.NightResume, "이어 하기");
            PoolUi.Stress(resume);
            Button skip = PoolUi.AddButton(actions, "SkipButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.NightSkip, "다음 시각으로", 20f);
            Button hard = PoolUi.AddButton(actions, "HardButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.ClockHard, "진심", 20f);
            ChoiceButton hardMark = AddCheck(hard, shapes);

            RectTransform fold = UiSceneKit.CreateRect(box, "Fold", PoolUi.Middle, Vector2.zero, new Vector2(Width, Height));
            PoolUi.AddPlate(fold, "FoldPlate", PoolUi.Middle, new Vector2(0f, CardY), new Vector2(CardWidth, 164f), out _);
            TMP_Text foldLine = PoolUi.AddLine(fold, "FoldLine", new Vector2(0f, CardY + 22f), new Vector2(280f, 34f), 22f);
            TMP_Text foldCost = PoolUi.AddLabel(fold, "FoldCost", new Vector2(0f, CardY - 22f), new Vector2(280f, 26f), GameText.FoldCost, "접으면 한 번 진 것으로 센다.", 17f);
            RectTransform answers = PoolUi.AddRow(fold, "FoldAnswers", new Vector2(0f, RowY), new Vector2(RowWidth, RowHeight));
            Button yes = PoolUi.AddButton(answers, "FoldYesButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.FoldYes, "접는다", 21f);
            Button no = PoolUi.AddButton(answers, "FoldNoButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.FoldNo, "그대로 둔다", 21f);

            // 벽 밑의 갈색 띠 (PoolUi.AddShop) 를 벗어난 마루 위다
            SaveNotice notice = AddNotice(box, new Vector2(0f, -270f), new Vector2(300f, 18f));
            SceneFields.Fill(
                panel,
                ("_nightAsset", PoolArtBuilder.Load<NightAsset>(PoolPaths.Night)),
                ("_hand", hand),
                ("_sky", sky),
                ("_art", PoolArtBuilder.Load<TableArtAsset>(PoolPaths.TableArt)),
                ("_notice", notice),
                ("_card", card),
                ("_actions", actions.gameObject),
                ("_play", play),
                ("_resume", resume),
                ("_skip", skip),
                ("_hard", hard),
                ("_hardMark", hardMark),
                ("_fold", fold.gameObject),
                ("_foldLine", foldLine),
                ("_foldCost", foldCost.gameObject),
                ("_foldYes", yes),
                ("_foldNo", no),
                ("_shelf", shelf),
                ("_duo", duo),
                ("_duoText", duo.transform.GetChild(0).gameObject),
                ("_soloText", solo.gameObject),
                ("_guard", PoolUi.AddGuard(root)));
            SceneFields.FillArray(panel, "_hours", hours);
            return panel;
        }

        internal static SaveNotice AddNotice(Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, nameof(SaveNotice), PoolUi.Middle, position, size);
            var notice = rect.gameObject.AddComponent<SaveNotice>();
            TMP_Text line = PoolUi.AddLine(UiSceneKit.CreateFill(rect, "NoticeLine"), 15f, PoolUi.Ink);
            line.gameObject.SetActive(false);
            SceneFields.Fill(notice, ("_line", line));
            return notice;
        }

        private static RectTransform AddHand(Transform dial, PoolShapesAsset shapes)
        {
            const float Length = 78f;
            const float Thick = 7f;
            RectTransform hand = UiSceneKit.CreateRect(dial, "Hand", PoolUi.Middle, Vector2.zero, new Vector2(Thick, Length));
            PoolUi.AddImage(hand, "HandBar", new Vector2(0f, Length * 0.5f), new Vector2(Thick, Length), shapes.Square, PoolUi.Ink);
            PoolUi.AddImage(hand, "HandTip", new Vector2(0f, Length), Vector2.one * 24f, shapes.PawPrint, PoolUi.Ink);
            PoolUi.AddImage(hand, "HandHub", Vector2.zero, Vector2.one * 16f, shapes.Disc, PoolUi.Ink);
            return hand;
        }

        private static ClockHour AddHour(Transform dial, int hour, Vector2 place, PoolShapesAsset shapes)
        {
            RectTransform rect = UiSceneKit.CreateRect(dial, "Hour" + hour, PoolUi.Middle, place, Vector2.one * HourSize);
            var touch = rect.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button button = UiSceneKit.AddButton(touch);
            Image plate = PoolUi.AddImage(rect, "Picked", Vector2.zero, Vector2.one * MarkSize, shapes.Disc, PoolPalette.Lamp);
            Image print = PoolUi.AddImage(rect, "Won", Vector2.zero, Vector2.one * MarkSize, shapes.PawPrint, Color.Lerp(PoolPalette.Of(MatchPlay.Me), Color.white, 0.25f));
            Image ring = PoolUi.AddImage(rect, "Skipped", Vector2.zero, Vector2.one * MarkSize, shapes.DashRing, PoolUi.Ink);
            Image star = PoolUi.AddImage(rect, "HardWon", new Vector2(15f, 15f), Vector2.one * 18f, shapes.Star, PoolUi.Ink);
            Image going = PoolUi.AddImage(rect, "Going", new Vector2(15f, -15f), Vector2.one * 20f, shapes.Disc, PoolUi.Ink);
            Image goingMark = PoolUi.AddImage(rect, "GoingMark", new Vector2(16f, -15f), Vector2.one * 11f, shapes.Chevron, PoolPalette.Chalk);
            TMP_Text number = AddNumber(rect, "Number", Vector2.zero, hour);
            var shown = rect.gameObject.AddComponent<ClockHour>();
            SceneFields.Fill(shown, ("_button", button), ("_plate", plate), ("_number", number), ("_print", print), ("_ring", ring), ("_star", star), ("_going", going), ("_goingMark", goingMark));
            var serialized = new SerializedObject(shown);
            SceneFields.Find(serialized, "_hour").intValue = hour;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return shown;
        }

        private static TMP_Text AddNumber(Transform parent, string name, Vector2 place, int hour)
        {
            TextMeshProUGUI number = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(parent, name, PoolUi.Middle, place, new Vector2(42f, 38f)), PoolStrings.EnglishCode, 25f, PoolUi.Ink);
            number.text = hour.ToString();
            return number;
        }

        // 숫자판의 뒤에 타이틀의 큰 창이 있다. 하늘은 고른 시각의 것이고, 긴 화면에서는 위로 더 보인다.
        private static Image AddWindow(Transform box)
        {
            const float Low = 52f;
            const float Tall = 330f;
            const float Wide = 312f;
            const float Rim = 10f;
            var middle = new Vector2(0f, Low + Tall * 0.5f);
            RectTransform window = UiSceneKit.CreateRect(box, "Window", PoolUi.Middle, middle, new Vector2(Wide - Rim * 2f, Tall - Rim * 2f));
            window.gameObject.AddComponent<RectMask2D>();
            float height = Tall - Rim * 2f;
            var art = PoolArtBuilder.Load<TableArtAsset>(PoolPaths.TableArt);
            Image sky = PoolUi.AddImage(window, "Sky", Vector2.zero, new Vector2(height * 2f, height), art.Sky(NightSky.Dusk), Color.white);
            foreach (int side in new[] { -1, 1 })
            {
                float half = (Wide - Rim * 2f) * 0.5f;
                Image sash = PoolUi.AddImage(window, "Sash" + side, new Vector2(side * half * 0.5f, 0f), new Vector2(half + 3f, height + 6f), PoolArtBuilder.Art("Title", "Title_Sash"), Color.white);
                sash.type = Image.Type.Sliced;
            }

            Image frame = PoolUi.AddImage(box, "WindowFrame", middle, new Vector2(Wide, Tall), PoolArtBuilder.Art("Title", "Title_Frame"), Color.white);
            frame.type = Image.Type.Sliced;
            PoolTitleBuilder.AddSill(box, new Vector2(0f, Low - 4f), Wide + 8f, art);
            return sky;
        }

        // 맨 윗줄의 왼쪽
        internal static Button AddBack(Transform box, PoolShapesAsset shapes, float y = CornerY)
        {
            const float Touch = 44f;
            PoolUi.AddPlate(box, "BackButton", PoolUi.Middle, new Vector2(-CornerX, y), Vector2.one * Touch, out Image plate);
            Image mark = PoolUi.AddImage(plate.transform, "BackMark", new Vector2(-1f, 0f), Vector2.one * 20f, shapes.Chevron, PoolUi.Ink);
            mark.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            return UiSceneKit.AddButton(plate);
        }

        // 켜면 다른 데서 고른 것과 같은 노랑과 발자국이다
        private static ChoiceButton AddCheck(Button button, PoolShapesAsset shapes)
        {
            const float Room = 34f;
            const float Side = 18f;
            var label = (RectTransform)button.transform.GetChild(0);
            label.offsetMin = new Vector2(Room, label.offsetMin.y);
            button.transition = Selectable.Transition.None;
            Image ring = PoolUi.AddImage(button.transform, "HardRing", Vector2.zero, Vector2.one * (Side + 8f), shapes.DashRing, PoolUi.Ink);
            Image paw = PoolUi.AddImage(button.transform, "HardMark", Vector2.zero, Vector2.one * Side, shapes.PawPrint, PoolUi.Ink);
            foreach (Image image in new[] { ring, paw })
            {
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                image.rectTransform.anchoredPosition = new Vector2(25f, 0f);
            }

            return PoolSettingsBuilder.AddChoice(button, paw);
        }

        private static ClockCard AddCard(Transform box, PoolShapesAsset shapes)
        {
            const float LegHeight = 40f;
            const float LegX = -58f;
            const float LineWidth = 268f;
            RectTransform rect = PoolUi.AddPlate(box, nameof(ClockCard), PoolUi.Middle, new Vector2(0f, CardY), new Vector2(CardWidth, 164f), out _);
            var card = rect.gameObject.AddComponent<ClockCard>();
            var looks = PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks);
            Image portrait = PoolUi.AddImage(rect, "Portrait", new Vector2(-112f, 36f), new Vector2(76f, 76f), null, Color.white);
            portrait.preserveAspect = true;

            // 둘이서: 두 편의 고양이가 그 자리에 나란히 선다
            const float PairSize = 52f;
            const float PairStep = 35f;
            var pair = new Object[PoolMatch.Sides];
            for (int side = 0; side < pair.Length; side++)
            {
                Image one = PoolUi.AddImage(rect, "Pair" + side, new Vector2(-113.5f + PairStep * (side - 0.5f), 32f), Vector2.one * PairSize, null, Color.white);
                one.preserveAspect = true;
                one.gameObject.SetActive(false);
                pair[side] = one;
            }

            TMP_Text name = PoolUi.AddLine(rect, "CatName", new Vector2(0f, 62f), new Vector2(140f, 28f), 22f);
            name.alignment = TextAlignmentOptions.CaplineLeft;
            TextMeshProUGUI clock = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(rect, "Clock", PoolUi.Middle, new Vector2(108f, 62f), new Vector2(72f, 28f)), PoolStrings.EnglishCode, 20f, PoolUi.Ink);
            clock.alignment = TextAlignmentOptions.CaplineRight;
            Image mine = AddLeg(rect, "MyLeg", new Vector2(LegX, 35f), LegHeight, looks.Mine(FurChoice.Cheese), MatchPlay.Me, shapes);
            Image theirs = AddLeg(rect, "TheirLeg", new Vector2(LegX, 13f), LegHeight, looks.Mine(FurChoice.Cheese), MatchPlay.Rival, shapes);
            TMP_Text reach = PoolUi.AddLine(rect, "ReachLine", new Vector2(89f, 24f), new Vector2(120f, 24f), 14f);
            TMP_Text line = PoolUi.AddLine(rect, "HabitLine", new Vector2(0f, -18f), new Vector2(LineWidth, 24f), 17f);
            TMP_Text closed = PoolUi.AddLine(rect, "ClosedLine", new Vector2(0f, -18f), new Vector2(LineWidth, 24f), 17f);
            closed.gameObject.SetActive(false);
            TMP_Text target = PoolUi.AddLabel(rect, "TargetLine", new Vector2(-68f, -56f), new Vector2(150f, 22f), GameText.ClockTarget, "먼저 채우면 이긴다.", 16f);
            target.alignment = TextAlignmentOptions.CaplineLeft;
            var slots = new Object[MostSlots];
            for (int i = 0; i < MostSlots; i++) slots[i] = PoolUi.AddImage(rect, "Slot" + i, new Vector2(24f + 22f * i, -56f), Vector2.one * 20f, shapes.MarkOf(MatchPlay.Me), PoolPalette.Of(MatchPlay.Me));
            SceneFields.Fill(
                card,
                ("_looks", looks),
                ("_tuning", PoolArtBuilder.Load<PoolTuningAsset>(PoolPaths.PoolTuning)),
                ("_portrait", portrait),
                ("_name", name),
                ("_clock", clock),
                ("_line", line),
                ("_closed", closed),
                ("_myLeg", mine),
                ("_theirLeg", theirs),
                ("_reach", reach));
            SceneFields.FillArray(card, "_slots", slots);
            SceneFields.FillArray(card, "_pair", pair);
            return card;
        }

        // 왼쪽 끝이 어깨라 길이만 달라진다. 앞에 편의 표시가 붙는다.
        private static Image AddLeg(Transform card, string name, Vector2 position, float height, CatLooksAsset.Look look, int side, PoolShapesAsset shapes)
        {
            Image leg = PoolUi.AddImage(card, name, position, new Vector2(80f, height), look.Leg, look.Tint);
            leg.rectTransform.pivot = new Vector2(0f, 0.5f);
            leg.type = Image.Type.Sliced;
            leg.pixelsPerUnitMultiplier = look.Leg.rect.height / look.Leg.pixelsPerUnit * 100f / height;
            PoolUi.AddImage(card, name + "Mark", position + Vector2.left * 8f, Vector2.one * 14f, shapes.MarkOf(side), PoolPalette.Of(side));
            return leg;
        }
    }
}
