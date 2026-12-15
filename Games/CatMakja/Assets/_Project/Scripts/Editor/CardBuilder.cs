using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 판을 덮는 창들을 만든다: 대진과 공수 교대 카드(`UI_Cards`), 결과 카드(`UI_Result`), 일시정지 창(`UI_Pause`).
    /// 어두운 바탕(Dim)만 화면 전체를 덮고, 카드는 세이프에어리어의 가운데에 선다. 길이는 기준 1080×1920 의 단위다.
    /// </summary>
    internal static class CardBuilder
    {
        internal const string CardsCanvasName = "UI_Cards";
        internal const string ResultCanvasName = "UI_Result";
        internal const string PauseCanvasName = "UI_Pause";
        internal const string ContentName = "Content";
        internal const string DimName = "Dim";

        private const int CardsOrder = 10;
        private const int ResultOrder = 15;
        private const int PauseOrder = 20;
        private const float DimAlpha = 0.72f;
        private const float BadgeTilt = 8f;
        private const float TitleFont = 104f;
        private const float BodyFont = 54f;
        private const float SmallFont = 44f;
        private const float ButtonFont = 66f;
        private const string Panel = "SPR_Panel_Main";
        private const string InnerPanel = "SPR_Panel_Inner";
        private const string Primary = "SPR_WideButton_Primary";
        private const string Secondary = "SPR_WideButton_Secondary";
        private const string FxGroup = "Fx";

        // 결과 카드는 가운데보다 조금 위다: 아래 단추가 밀치던 엄지의 자리와 겹치지 않는다 (LayoutTests)
        private static readonly Vector2 ResultOffset = new Vector2(0f, 110f);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        public static void BuildCards(Button skipArea)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CardsCanvasName, CardsOrder, true);
            RectTransform lineup = Screen(canvas, "Lineup");
            Image lineupCard = BuildLineup(lineup);
            RectTransform swap = Screen(canvas, "Swap");
            Image swapCard = BuildSwap(swap, out GameObject run, out GameObject block, out ScoreLabel record);

            RectTransform hint = SceneKit.CreateRect(canvas, "SkipHint", Middle, new Vector2(0f, -760f), new Vector2(800f, 70f));
            SceneKit.AddLabel(hint, MakjaStrings.CardSkip, SmallFont, SmallFont * 0.9f, Color.white);
            CanvasGroup hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hintGroup.blocksRaycasts = false;

            var cards = new SerializedObject(canvas.gameObject.AddComponent<MatchCards>());
            SceneKit.SetObject(cards, "_lineup", lineup.gameObject);
            SceneKit.SetObject(cards, "_swap", swap.gameObject);
            SceneKit.SetObject(cards, "_swapRun", run);
            SceneKit.SetObject(cards, "_swapBlock", block);
            SceneKit.SetObject(cards, "_record", record);
            SceneKit.SetObject(cards, "_skipArea", skipArea);
            SceneKit.SetObject(cards, "_skipHint", hintGroup);
            cards.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.Fit(canvas, lineupCard, lineupCard.transform.Find("NextCourse"), swapCard, hint);
            lineup.gameObject.SetActive(false);
            swap.gameObject.SetActive(false);
            skipArea.gameObject.SetActive(false);
        }

        public static void BuildResult()
        {
            RectTransform canvas = SceneKit.CreateCanvas(ResultCanvasName, ResultOrder, true);
            RectTransform content = Screen(canvas, ContentName);
            content.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(content, ResultOffset, new Vector2(920f, 1230f));
            GameObject win = Outcome(card.transform, "Win", MakjaStrings.ResultWin, MakjaStrings.ResultWinNote, CatPose.Happy);
            GameObject loseClose = Outcome(card.transform, "LoseClose", MakjaStrings.ResultLose, MakjaStrings.ResultLoseNote, CatPose.Sad);
            GameObject lose = Outcome(card.transform, "Lose", MakjaStrings.ResultLoseMid, MakjaStrings.ResultLoseMidNote, CatPose.Sad);
            GameObject loseFar = Outcome(card.transform, "LoseFar", MakjaStrings.ResultLoseFar, MakjaStrings.ResultLoseFarNote, CatPose.Stand);
            ScoreLabel ours = ScoreRow(card.transform, "Ours", MakjaStrings.HudUs, 92f, UiPalette.AllyFill);
            ScoreLabel theirs = ScoreRow(card.transform, "Theirs", MakjaStrings.HudThem, -42f, UiPalette.EnemyFill);
            TextMeshProUGUI difference = Label(card.transform, "Difference", MakjaStrings.ResultClose, new Vector2(0f, -146f), new Vector2(820f, 76f), BodyFont, UiPalette.Ink);

            RectTransform buttons = SceneKit.CreateRect(card.transform, "Buttons", Middle, Vector2.zero, Vector2.zero);
            Button rematch = SceneKit.CreateButton(
                buttons, "RematchButton", MakjaStrings.ResultRematch, Primary, SoundId.UiStart, Middle, new Vector2(0f, -340f), new Vector2(700f, 170f), ButtonFont, UiPalette.Ink);
            Button title = SceneKit.CreateButton(
                buttons, "TitleButton", MakjaStrings.ResultToTitle, Secondary, SoundId.UiBack, Middle, new Vector2(0f, -506f), new Vector2(560f, 140f), BodyFont, UiPalette.Ink);

            var panel = new SerializedObject(canvas.gameObject.AddComponent<ResultPanel>());
            SceneKit.SetObject(panel, "_content", content.gameObject);
            SceneKit.SetObject(panel, "_win", win);
            SceneKit.SetObject(panel, "_loseClose", loseClose);
            SceneKit.SetObject(panel, "_lose", lose);
            SceneKit.SetObject(panel, "_loseFar", loseFar);
            SceneKit.SetObject(panel, "_ours", ours);
            SceneKit.SetObject(panel, "_theirs", theirs);
            SceneKit.SetObject(panel, "_difference", difference.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(panel, "_buttons", buttons.gameObject.AddComponent<CanvasGroup>());
            SceneKit.SetObject(panel, "_rematchButton", rematch);
            SceneKit.SetObject(panel, "_titleButton", title);
            SceneKit.Find(panel, "_secondsKey").stringValue = MakjaStrings.ResultSeconds;
            SceneKit.Find(panel, "_percentKey").stringValue = MakjaStrings.ResultPercent;
            SceneKit.Find(panel, "_closeKey").stringValue = MakjaStrings.ResultClose;
            SceneKit.Find(panel, "_onlyOneKey").stringValue = MakjaStrings.ResultOnlyOne;
            SceneKit.Find(panel, "_tieKey").stringValue = MakjaStrings.ResultTie;
            panel.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.Fit(canvas, card);
            content.gameObject.SetActive(false);
        }

        public static void BuildPause()
        {
            RectTransform canvas = SceneKit.CreateCanvas(PauseCanvasName, PauseOrder, true);
            RectTransform content = Screen(canvas, ContentName);
            content.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(content, Vector2.zero, new Vector2(820f, 900f));
            Label(card.transform, "Title", MakjaStrings.PauseTitle, new Vector2(0f, 310f), new Vector2(680f, 130f), TitleFont, UiPalette.Ink);
            Button resume = PauseButton(card.transform, "ResumeButton", MakjaStrings.PauseResume, Primary, SoundId.UiTap, 125f);
            Button restart = PauseButton(card.transform, "RestartButton", MakjaStrings.ResultRematch, Secondary, SoundId.UiStart, -65f);
            Button title = PauseButton(card.transform, "TitleButton", MakjaStrings.ResultToTitle, Secondary, SoundId.UiBack, -255f);

            var panel = new SerializedObject(canvas.gameObject.AddComponent<PausePanel>());
            SceneKit.SetObject(panel, "_content", content.gameObject);
            SceneKit.SetObject(panel, "_resumeButton", resume);
            SceneKit.SetObject(panel, "_restartButton", restart);
            SceneKit.SetObject(panel, "_titleButton", title);
            panel.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.Fit(canvas, card);
            content.gameObject.SetActive(false);
        }

        private static Button PauseButton(Transform parent, string name, string key, string sprite, SoundId sound, float y)
        {
            return SceneKit.CreateButton(parent, name, key, sprite, sound, Middle, new Vector2(0f, y), new Vector2(640f, 164f), ButtonFont, UiPalette.Ink);
        }

        // 고르는 단추는 두 엄지의 구역보다 위에 있다: 카드부터 스틱을 쥐고 있어도 소품을 건드리지 않는다 (HeldFromCardTests)
        private static Image BuildLineup(RectTransform screen)
        {
            Image card = Card(screen, new Vector2(0f, 170f), new Vector2(980f, 1130f));
            Transform root = card.transform;
            Label(root, "Title", MakjaStrings.CardLineup, new Vector2(0f, 472f), new Vector2(800f, 110f), TitleFont * 0.8f, UiPalette.Ink);

            // 고를 수 있는 상대마다 두 팀을 미리 차려 두고 MatchPicker 가 하나만 켠다
            var teams = new Object[ProtoSceneBuilder.Rivals.Length];
            var mine = new Object[teams.Length];
            for (int i = 0; i < teams.Length; i++)
            {
                (string partner, string enemyRunner, string enemyMate) = ProtoSceneBuilder.Rivals[i];
                RectTransform group = SceneKit.CreateRect(root, "Teams" + i, Middle, Vector2.zero, Vector2.zero);
                mine[i] = Team(group, "Us", MakjaStrings.HudUs, -229f, UiPalette.AllyFill, BalanceReport.Hero, partner);
                Team(group, "Them", MakjaStrings.HudThem, 229f, UiPalette.EnemyFill, enemyRunner, enemyMate);
                group.gameObject.SetActive(i == 0);
                teams[i] = group.gameObject;
            }

            Image versus = SceneKit.CreateImage(
                root, "Versus", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_WordSticker_Burst"), Middle, new Vector2(0f, 330f), new Vector2(190f, 130f));
            Label(versus.transform, "Label", MakjaStrings.CardVersus, Vector2.zero, new Vector2(110f, 66f), 58f, UiPalette.Ink);

            Label(root, "Pick", MakjaStrings.CardPickItem, new Vector2(0f, 0f), new Vector2(860f, 64f), BodyFont * 0.9f, UiPalette.SoftInk);
            BuildPicker(screen, root, mine);
            BuildMatchPicker(screen, root, teams);
            Label(root, "First", MakjaStrings.CardWeFirst, new Vector2(0f, -426f), new Vector2(800f, 60f), BodyFont * 0.85f, UiPalette.Ink);
            return card;
        }

        // 카드의 위 가장자리에 걸린 딱지 둘: 맵과 상대를 다음 것으로 바꾼다 (대회가 들어오면 없앤다)
        private static void BuildMatchPicker(RectTransform screen, Transform card, Object[] teams)
        {
            Button course = Chip(card, "NextCourse", -229f);
            string[] maps = System.Enum.GetNames(typeof(MapKind));
            var names = new Object[maps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                TextMeshProUGUI name = Label(
                    course.transform, "Map_" + maps[i], MakjaStrings.MapPrefix + maps[i], new Vector2(-56f, 0f), new Vector2(270f, 64f), SmallFont, UiPalette.Ink);
                name.alignment = TextAlignmentOptions.MidlineRight;
                CanvasGroup group = name.gameObject.AddComponent<CanvasGroup>();
                group.alpha = i == 0 ? 1f : 0f;
                names[i] = group;
            }

            RectTransform number = SceneKit.CreateRect(course.transform, "Number", Middle, new Vector2(108f, 0f), new Vector2(44f, 64f));
            TextMeshProUGUI courseNumber = SceneKit.AddNumber(number, SmallFont, UiPalette.Ink);
            Button rivals = Chip(card, "NextRivals", 229f);
            Label(rivals.transform, "Label", MakjaStrings.CardNextRivals, new Vector2(-30f, 0f), new Vector2(320f, 64f), SmallFont, UiPalette.Ink);

            var picker = new SerializedObject(screen.gameObject.AddComponent<MatchPicker>());
            SceneKit.SetObject(picker, "_courseButton", course);
            SceneKit.SetObject(picker, "_rivalsButton", rivals);
            SceneKit.SetObjects(picker, "_mapNames", names);
            SceneKit.SetObject(picker, "_courseNumber", courseNumber);
            SceneKit.SetObjects(picker, "_teams", teams);
            picker.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button Chip(Transform card, string name, float x)
        {
            Image plate = SceneKit.CreateImage(card, name, InnerPanel, Middle, new Vector2(x, 630f), new Vector2(430f, 130f));
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            SceneKit.AddSound(button, SoundId.UiTap);
            Image arrow = SceneKit.CreateImage(
                plate.transform, "Arrow", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_PlayerArrow_Idle"), Middle, new Vector2(172f, 0f), new Vector2(50f, 43f));
            arrow.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return button;
        }

        private static void BuildPicker(RectTransform screen, Transform card, Object[] mine)
        {
            const float RowY = -155f;
            const float Gap = 176f;
            var size = new Vector2(160f, 168f);

            // 단추 사이를 잘못 눌러 카드가 넘어가지 않게 줄 전체가 손가락을 받는다
            Image tray = SceneKit.CreateImage(card, "ItemTray", InnerPanel, Middle, new Vector2(0f, RowY), new Vector2(Gap * 5f + 24f, 196f));
            tray.raycastTarget = true;
            tray.color = UiPalette.Tray;
            Object[] icons = HudBuilder.ItemIcons();
            var buttons = new Object[icons.Length];
            var plates = new Object[icons.Length];
            var notes = new Object[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                string kind = ((ItemKind)(i + 1)).ToString();
                Image plate = SceneKit.CreateImage(tray.transform, "Pick_" + kind, InnerPanel, Middle, new Vector2((i - 2) * Gap, 0f), size);
                plate.raycastTarget = true;
                var button = plate.gameObject.AddComponent<Button>();
                button.targetGraphic = plate;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                SceneKit.AddSound(button, SoundId.UiTap);
                SceneKit.CreateImage(plate.transform, "Icon", (Sprite)icons[i], Middle, Vector2.zero, new Vector2(128f, 128f));
                buttons[i] = button;
                plates[i] = plate;

                RectTransform note = SceneKit.CreateRect(card, "Note_" + kind, Middle, new Vector2(0f, -330f), Vector2.zero);
                Label(note, "Name", MakjaStrings.ItemPrefix + kind, new Vector2(0f, 40f), new Vector2(800f, 76f), BodyFont * 1.1f, UiPalette.Ink);
                Label(note, "Note", MakjaStrings.ItemNotePrefix + kind, new Vector2(0f, -32f), new Vector2(900f, 60f), SmallFont, UiPalette.SoftInk);
                CanvasGroup group = note.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                notes[i] = group;
            }

            Image pointer = SceneKit.CreateImage(
                tray.transform, "Pointer", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_PlayerArrow_Idle"), Middle, new Vector2(0f, 96f), new Vector2(62f, 53f));

            // 시작 안내와 저절로 시작하기까지 남은 시간
            RectTransform hint = SceneKit.CreateRect(card, "StartHint", Middle, new Vector2(0f, -494f), new Vector2(800f, 90f));
            Label(hint, "Label", MakjaStrings.CardStart, new Vector2(0f, 14f), new Vector2(780f, 52f), SmallFont, UiPalette.SoftInk);
            Image track = SceneKit.CreateImage(hint, "TimerTrack", "SPR_Caption_Strip", Middle, new Vector2(0f, -28f), new Vector2(420f, 22f));
            Image timer = SceneKit.CreateImage(track.transform, "Timer", "SPR_ProgressBar_Fill", Middle, Vector2.zero, new Vector2(408f, 12f));
            timer.type = Image.Type.Filled;
            timer.fillMethod = Image.FillMethod.Horizontal;
            CanvasGroup hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hintGroup.blocksRaycasts = false;

            var picker = new SerializedObject(screen.gameObject.AddComponent<ItemPicker>());
            SceneKit.SetObjects(picker, "_buttons", buttons);
            SceneKit.SetObjects(picker, "_plates", plates);
            SceneKit.SetObjects(picker, "_notes", notes);
            SceneKit.SetObjects(picker, "_icons", icons);
            SceneKit.SetObject(picker, "_pointer", pointer.rectTransform);
            SceneKit.SetObjects(picker, "_mine", mine);
            SceneKit.SetObject(picker, "_timer", timer);
            SceneKit.SetObject(picker, "_startHint", hintGroup);
            SceneKit.Find(picker, "_plainColor").colorValue = Color.white;
            SceneKit.Find(picker, "_pickedColor").colorValue = UiPalette.Gold;
            picker.ApplyModifiedPropertiesWithoutUndo();
        }

        // 돌려주는 것은 첫 고양이가 가져온 소품의 그림이다
        private static Image Team(Transform parent, string name, string teamKey, float x, Color fill, string first, string second)
        {
            Image box = SceneKit.CreateImage(parent, name, InnerPanel, Middle, new Vector2(x, 225f), new Vector2(446f, 366f));
            box.color = fill;
            Label(box.transform, "Team", teamKey, new Vector2(0f, 148f), new Vector2(300f, 52f), SmallFont, UiPalette.SoftInk);
            Image item = Member(box.transform, first, -106f);
            Member(box.transform, second, 106f);
            return item;
        }

        private static Image Member(Transform parent, string cat, float x)
        {
            Portrait(parent, cat, CatPose.Stand, new Vector2(x, 20f), 204f, x * 0.002f);
            Label(parent, "Name_" + cat, MakjaStrings.CatPrefix + cat, new Vector2(x, -146f), new Vector2(200f, 56f), SmallFont, UiPalette.Ink);

            // 가져온 소품이 발치에 놓인다
            ItemKind kind = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(cat)).ToSim().Item;
            string icon = HudBuilder.ItemIconName(kind == ItemKind.None ? ItemKind.Yarn : kind);
            return SceneKit.CreateImage(parent, "Item_" + cat, icon, Middle, new Vector2(x + 58f, -78f), new Vector2(84f, 84f));
        }

        private static Image BuildSwap(RectTransform screen, out GameObject run, out GameObject block, out ScoreLabel record)
        {
            Image card = Card(screen, new Vector2(0f, 60f), new Vector2(920f, 1160f));
            Label(card.transform, "Title", MakjaStrings.CardSwap, new Vector2(0f, 450f), new Vector2(780f, 140f), TitleFont * 1.15f, UiPalette.Ink);
            run = SwapSide(card.transform, "Run", "SPR_RoleBadge_Run", MakjaStrings.HudRun, MakjaStrings.CardNextRun, MakjaStrings.CardBeat, CatPose.Walk);
            block = SwapSide(card.transform, "Block", "SPR_RoleBadge_Block", MakjaStrings.HudBlock, MakjaStrings.CardNextBlock, MakjaStrings.CardDefend, CatPose.Stand);
            Image plate = SceneKit.CreateImage(card.transform, "Record", "SPR_Clock_Plate", Middle, new Vector2(0f, -425f), new Vector2(560f, 200f));
            RectTransform number = SceneKit.CreateRect(plate.transform, "Number", Middle, new Vector2(0f, 8f), new Vector2(480f, 160f));
            record = HudBuilder.AddScore(plate.rectTransform, SceneKit.AddNumber(number, 136f, UiPalette.Ink));
            return card;
        }

        private static GameObject SwapSide(Transform parent, string name, string badge, string badgeKey, string roleKey, string recordKey, CatPose pose)
        {
            RectTransform root = SceneKit.CreateRect(parent, name, Middle, Vector2.zero, Vector2.zero);
            Portrait(root, BalanceReport.Hero, pose, new Vector2(0f, 180f), 470f, 0f);
            Image icon = HudBuilder.CreateBadge(root, "Badge", badge, badgeKey, Middle, new Vector2(-250f, 310f));
            icon.transform.localRotation = Quaternion.Euler(0f, 0f, BadgeTilt);
            Label(root, "Role", roleKey, new Vector2(0f, -105f), new Vector2(800f, 100f), 72f, UiPalette.Ink);
            Label(root, "Caption", recordKey, new Vector2(0f, -275f), new Vector2(800f, 80f), BodyFont, UiPalette.SoftInk);
            return root.gameObject;
        }

        private static GameObject Outcome(Transform parent, string name, string titleKey, string noteKey, CatPose pose)
        {
            RectTransform root = SceneKit.CreateRect(parent, name, Middle, Vector2.zero, Vector2.zero);
            Portrait(root, BalanceReport.Kkami, pose, new Vector2(190f, 300f), 320f, 0.35f);
            Portrait(root, BalanceReport.Hero, pose, new Vector2(-170f, 290f), 370f, 0f);
            Image plate = SceneKit.CreateImage(
                root, "Plate", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_WordSticker_Burst"), Middle, new Vector2(0f, 590f), new Vector2(640f, 340f));
            plate.gameObject.AddComponent<PopIn>();
            Label(plate.transform, "Title", titleKey, Vector2.zero, new Vector2(400f, 160f), 128f, UiPalette.Ink);
            Label(root, "Note", noteKey, new Vector2(0f, -212f), new Vector2(820f, 62f), SmallFont, UiPalette.SoftInk);
            return root.gameObject;
        }

        private static ScoreLabel ScoreRow(Transform parent, string name, string key, float y, Color fill)
        {
            Image row = SceneKit.CreateImage(parent, name, InnerPanel, Middle, new Vector2(0f, y), new Vector2(760f, 118f));
            row.color = fill;
            Label(row.transform, "Label", key, new Vector2(-230f, 0f), new Vector2(230f, 80f), BodyFont, UiPalette.SoftInk);
            RectTransform value = SceneKit.CreateRect(row.transform, "Value", Middle, new Vector2(140f, 0f), new Vector2(380f, 100f));
            return HudBuilder.AddScore(row.rectTransform, SceneKit.AddNumber(value, 92f, UiPalette.Ink));
        }

        // 어두운 바탕이 깔린 한 화면
        private static RectTransform Screen(Transform canvas, string name)
        {
            RectTransform screen = SceneKit.CreateRect(canvas, name, Vector2.zero, Vector2.zero, Vector2.zero);
            screen.anchorMax = Vector2.one;
            Image dim = SceneKit.CreateImage(screen, DimName, "SPR_Panel_Dim", Vector2.zero, Vector2.zero, Vector2.zero);
            dim.rectTransform.anchorMax = Vector2.one;
            dim.type = Image.Type.Simple;
            dim.color = new Color(1f, 1f, 1f, DimAlpha);
            return screen;
        }

        private static Image Card(Transform screen, Vector2 position, Vector2 size)
        {
            Image card = SceneKit.CreateImage(screen, "Card", Panel, Middle, position, size);
            card.gameObject.AddComponent<PopIn>();
            return card;
        }

        /// <summary>고양이 하나의 자세 그림. 발밑을 축으로 숨을 쉰다.</summary>
        internal static Image Portrait(Transform parent, string cat, CatPose pose, Vector2 position, float size, float breathPhase)
        {
            CatPoseSet poses = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(cat)).Look.Poses;
            Image image = SceneKit.CreateImage(parent, "Cat_" + cat, poses.GetSprite(pose), Middle, position, new Vector2(size, size));
            image.preserveAspect = true;
            image.rectTransform.pivot = new Vector2(0.5f, 0f);
            image.rectTransform.anchoredPosition = position - new Vector2(0f, size * 0.5f);
            var bob = new SerializedObject(image.gameObject.AddComponent<IdleBob>());
            SceneKit.Find(bob, "_phase").floatValue = breathPhase;
            bob.ApplyModifiedPropertiesWithoutUndo();
            return image;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string key, Vector2 position, Vector2 size, float fontSize, Color color)
        {
            RectTransform rect = SceneKit.CreateRect(parent, name, Middle, position, size);
            return SceneKit.AddLabel(rect, key, fontSize, Mathf.Min(fontSize, 40f), color);
        }
    }
}
