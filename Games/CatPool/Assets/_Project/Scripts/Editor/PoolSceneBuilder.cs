using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.UI;
using CatGames.UI.SceneBuilding;
using TMPro;

namespace CatGames.CatPool.Editor
{
    /// <summary>Boot, Title, Game 씬을 다시 만든다. 씬에서 손으로 고친 것은 남지 않는다. 크기와 자리는 390 폭의 화면의 pt 다. 벽시계는 PoolClockBuilder 가 짠다.</summary>
    internal static class PoolSceneBuilder
    {
        private const float ReferenceWidth = 390f;
        private const float ReferenceHeight = 844f;
        private const float BoardTextSize = 17f;

        internal static Color Background => new Color32(0xF3, 0xEC, 0xDD, 0xFF);

        public static void Build()
        {
            StableScene.Rebuild(PoolPaths.BootScene, BuildBoot);
            StableScene.Rebuild(PoolPaths.TitleScene, BuildTitle);
            StableScene.Rebuild(PoolPaths.GameScene, BuildGame);
        }

        private static void BuildBoot()
        {
            Scene scene = UiSceneKit.OpenEmptied(PoolPaths.BootScene, PoolPaths.TemplateScene, Background, out _);
            new GameObject(nameof(GameBootstrap)).AddComponent<GameBootstrap>();
            UiSceneKit.Save(scene);
        }

        private static void BuildTitle()
        {
            Scene scene = UiSceneKit.OpenEmptied(PoolPaths.TitleScene, PoolPaths.TemplateScene, Background, out _);
            PoolTitleBuilder.Build();
            var sounds = new GameObject(nameof(TitleAudio)).AddComponent<TitleAudio>();
            SceneFields.Fill(sounds, ("_set", PoolArtBuilder.Load<SoundSetAsset>(PoolPaths.SoundSet)));
            sounds.gameObject.AddComponent<BackdropYield>();
            PoolAudioBuilder.AddButtonCues(scene);
            UiSceneKit.Save(scene);
        }

        private static void BuildGame()
        {
            Scene scene = UiSceneKit.OpenEmptied(PoolPaths.GameScene, PoolPaths.TemplateScene, Background, out Camera camera);
            UiSceneKit.CreateEventSystem(PoolPaths.UiActions);
            RectTransform canvas = UiSceneKit.CreateCanvas("UI_Game", 0, new Vector2(ReferenceWidth, ReferenceHeight));

            // 당구대와 띠의 크기가 pt 라서 이 화면만은 비율이 아니라 pt 로 맞춘다 (배율은 GameTable 이 준다)
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            RectTransform padRect = UiSceneKit.CreateFill(canvas, "TouchPad");
            padRect.gameObject.AddComponent<Image>().color = Color.clear;
            var pad = padRect.gameObject.AddComponent<TouchPad>();
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            UiSceneKit.FitSafeArea(canvas, content);
            BoardLines board = AddBoardLines(content);
            Button menu = AddMenuButton(content);
            Button skipLesson = AddLessonSkip(content);
            ResultBar result = AddResultBar(content);
            SolvedBar solved = AddSolvedBar(content);
            EndingPanel ending = AddEnding(content);
            ClockPanel clock = PoolClockBuilder.Build(content, out Button back);
            ShelfPanel shelf = PoolShelfBuilder.Build(content);
            SceneFields.Fill(new GameObject(nameof(GameScreen)).AddComponent<GameScreen>(), ("_back", back));

            var table = new GameObject(nameof(GameTable)).AddComponent<GameTable>();
            SceneFields.Fill(
                table,
                ("_camera", camera),
                ("_scaler", scaler),
                ("_fitter", canvas.GetComponent<SafeAreaFitter>()),
                ("_pad", pad),
                ("_night", PoolArtBuilder.Load<NightAsset>(PoolPaths.Night)),
                ("_shelf", PoolArtBuilder.Load<OneShotShelfAsset>(PoolPaths.OneShotShelf)),
                ("_tuning", PoolArtBuilder.Load<PoolTuningAsset>(PoolPaths.PoolTuning)),
                ("_normalHand", PoolArtBuilder.Load<HandAsset>(PoolPaths.HandAsset(PoolData.NormalHand))),
                ("_feel", PoolArtBuilder.Load<PoolFeelAsset>(PoolPaths.PoolFeel)),
                ("_shapes", PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes)),
                ("_art", PoolArtBuilder.Load<TableArtAsset>(PoolPaths.TableArt)),
                ("_looks", PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks)));
            var sounds = PoolArtBuilder.Load<SoundSetAsset>(PoolPaths.SoundSet);
            SceneFields.Fill(table.gameObject.AddComponent<TableAudio>(), ("_table", table), ("_set", sounds));
            SceneFields.Fill(table.gameObject.AddComponent<TableMusic>(), ("_table", table), ("_set", sounds));
            SceneFields.Fill(table.gameObject.AddComponent<TableHaptics>(), ("_table", table));
            table.gameObject.AddComponent<BackdropYield>();
            SceneFields.Fill(clock, ("_sounds", sounds));

            SceneFields.Fill(board, ("_table", table));
            SceneFields.Fill(ending, ("_table", table));
            SceneFields.Fill(new GameObject(nameof(NightScreen)).AddComponent<NightScreen>(), ("_table", table), ("_board", board), ("_clock", clock), ("_shelf", shelf), ("_result", result), ("_solved", solved), ("_ending", ending), ("_menu", menu), ("_skipLesson", skipLesson));
            PoolAudioBuilder.AddButtonCues(scene);
            UiSceneKit.Save(scene);
        }

        private static BoardLines AddBoardLines(Transform content)
        {
            var board = new GameObject(nameof(BoardLines)).AddComponent<BoardLines>();
            SceneFields.Fill(
                board,
                ("_line", PoolUi.AddLine(AddBoardRow(content, "BoardLine"), BoardTextSize, PoolPalette.Chalk)),
                ("_again", AddBoardNews(content, "BoardAgain", GameText.BoardAgain, "바로 넣었다! 한 번만 더 친다.")),
                ("_rivalAgain", AddBoardNews(content, "BoardRivalAgain", GameText.BoardRivalAgain, "저쪽이 바로 넣어 한 번 더 얻었다.")),
                ("_rivalAgainLost", AddBoardNews(content, "BoardRivalAgainLost", GameText.BoardRivalAgainLost, "저쪽 흰 공도 빠졌다. 이제 내 차례다.")),
                ("_rivalTurnSpent", AddBoardNews(content, "BoardRivalTurnSpent", GameText.BoardRivalTurnSpent, "저쪽이 두 번 다 넣었다. 이제 내 차례다.")),
                ("_againLost", AddBoardNews(content, "BoardAgainLost", GameText.BoardAgainLost, "흰 공도 빠져서 한 번 더는 없다.")),
                ("_turnSpent", AddBoardNews(content, "BoardTurnSpent", GameText.BoardTurnSpent, "또 넣었다! 한 차례는 두 샷까지다.")),
                ("_cueSpared", AddBoardNews(content, "BoardCueSpared", GameText.BoardCueSpared, "흰 공은 점수가 아니다. 제자리로 돌아온다.")),
                ("_fillSlots", AddBoardNews(content, "TipFillSlots", GameText.TipFillSlots, "칸을 먼저 다 채우면 이긴다.")),
                ("_whySit", AddBoardNews(content, "TipWhySit", GameText.TipWhySit, "파란 점선은 저쪽의 다음 샷이다. 막아 보자.")),
                ("_holdToSee", AddBoardNews(content, "TipHoldToSee", GameText.TipHoldToSee, "꾹 눌러 보자. 저쪽이 어디로 칠지 보인다.")),
                ("_sitRule", AddBoardNews(content, "TipSitRule", GameText.TipSitRule, "고양이는 막고, 선 안에 멎은 공을 먹는다.")),
                ("_shootAgain", AddBoardNews(content, "TipShootAgain", GameText.TipShootAgain, "바로 넣으면 한 번 더 친다. 저쪽도 그렇다.")),
                ("_hardBall", AddBoardNews(content, "TipHardBall", GameText.TipHardBall, "센 공은 내 고양이도 튕긴다. 살살 보내자.")),
                ("_saveFailed", AddBoardNews(content, "BoardSaveFailed", GameText.SaveFailed, "저장하지 못했다.")),
                ("_missedCue", AddBoardNews(content, "MissedCue", GameText.MissCue, "흰 공도 빠졌다. 흰 공은 남겨야 한다.")),
                ("_missedRival", AddBoardNews(content, "MissedRival", GameText.MissRival, "저쪽이 먹었다. 다 내 것이어야 한다.")),
                ("_missedOne", AddBoardNews(content, "MissedOne", GameText.MissOne, "하나가 남았다. 둘 다 내 것이어야 한다.")),
                ("_seatStays", AddBoardNews(content, "SeatStays", GameText.LessonSeatStays, "자리는 그대로다. 빈 구멍을 누르면 옮긴다.")),
                ("_hintSeat", AddBoardNews(content, "HintSeatLine", GameText.HintSeat, "힌트: 고리가 있는 구멍에 앉아 보자.")),
                ("_hintMore", AddBoardNews(content, "HintMoreLine", GameText.HintMore, "힌트: 고리에 앉으면 칠 방향도 보인다.")),
                ("_hintAim", AddBoardNews(content, "HintAimLine", GameText.HintAim, "힌트: 점을 따라 겨눠 보자.")),
                ("_seatPrompt", AddBandPrompt(content, "SeatPrompt", GameText.SeatPrompt)));
            SceneFields.FillArray(board, "_duoSeats", AddBandPrompt(content, "DuoSeat0", GameText.DuoSeatOf(0)), AddBandPrompt(content, "DuoSeat1", GameText.DuoSeatOf(1)));
            SceneFields.FillArray(board, "_passes", AddPassBar(content, 0), AddPassBar(content, 1));
            return board;
        }

        // 버릇의 줄과 같은 자리에 잠깐 비치는 줄
        internal static TMP_Text AddBoardNews(Transform parent, string name, string key, string preview)
        {
            return PoolUi.Labels.AddLabel(AddBoardRow(parent, name), key, preview, BoardTextSize, PoolUi.LeastTextSize, PoolPalette.Chalk);
        }

        internal static RectTransform AddBoardRow(Transform parent, string name)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, new Vector2(0.5f, 1f), new Vector2(0f, -65f), new Vector2(ReferenceWidth, 24f));
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = new Vector2(-56f, 24f);
            return rect;
        }

        // 자리를 고르는 동안 쉬는 세기 띠의 자리에 선다. 누르는 것은 그 밑의 당구대가 받는다.
        internal static TMP_Text AddBandPrompt(Transform parent, string name, string key)
        {
            const float Size = 19f;
            const float Side = 20f;
            RectTransform rect = UiSceneKit.CreateRect(parent, name, new Vector2(0.5f, 0f), new Vector2(0f, TableLayout.BandHeight * 0.5f), new Vector2(ReferenceWidth, TableLayout.BandHeight - 16f));
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(-2f * Side, TableLayout.BandHeight - 16f);
            return PoolUi.Labels.AddLabel(rect, key, "앉을 구멍을 누른다.", Size, PoolUi.LeastTextSize, PoolUi.Ink);
        }

        // 둘이서: 폰을 받을 편의 표시와 말. 화면의 어디를 눌러도 되므로 누름은 밑의 당구대로 보낸다.
        internal static PassBar AddPassBar(Transform parent, int side)
        {
            var shapes = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes);
            RectTransform rect = PoolUi.AddPlate(parent, "PassBar" + side, new Vector2(0.5f, 0f), new Vector2(0f, TableLayout.BandHeight * 0.5f), new Vector2(304f, TableLayout.BandHeight - 12f), out Image plate);
            plate.raycastTarget = false;
            Image mark = PoolUi.AddImage(rect, "PassMark" + side, new Vector2(-118f, 0f), Vector2.one * 40f, shapes.MarkOf(side), PoolPalette.Of(side));
            TMP_Text line = PoolUi.AddLabel(rect, "PassLine" + side, new Vector2(24f, 0f), new Vector2(224f, 54f), GameText.DuoPassOf(side), "차례다.", 20f);
            line.alignment = TextAlignmentOptions.Center;
            var bar = rect.gameObject.AddComponent<PassBar>();
            SceneFields.FillArray(bar, "_parts", plate, mark, line);
            return bar;
        }

        // 칠판 한가운데의 세 줄. 판을 그만두고 판 고르기로 간다.
        internal static Button AddMenuButton(Transform parent)
        {
            const float Touch = 44f;
            RectTransform rect = UiSceneKit.CreateRect(parent, "MenuButton", new Vector2(0.5f, 1f), new Vector2(0f, -27f), new Vector2(Touch, Touch));
            var plate = rect.gameObject.AddComponent<Image>();
            plate.color = Color.clear;
            for (int i = -1; i <= 1; i++)
            {
                RectTransform bar = UiSceneKit.CreateRect(rect, "Bar" + (i + 1), PoolUi.Middle, new Vector2(0f, i * 6f), new Vector2(18f, 2.5f));
                var image = bar.gameObject.AddComponent<Image>();
                image.color = PoolPalette.Chalk;
                image.raycastTarget = false;
            }

            return UiSceneKit.AddButton(plate);
        }

        // 한 수의 상대는 점수 칸이 없어 칠판의 오른쪽이 빈다
        internal static Button AddLessonSkip(Transform parent)
        {
            // 누르는 자리는 44 pt 그대로고, 보이는 판은 칠판의 테 안에 든다
            const float PlateHeight = 31f;
            const float CornerScale = 4.6f;
            Button button = PoolUi.AddButton(parent, "LessonSkipButton", new Vector2(0.5f, 1f), new Vector2(64f, -27f), new Vector2(76f, 44f), GameText.LessonSkip, "넘기기", 17f);
            button.image.color = Color.clear;
            PoolUi.AddPlate(button.transform, "LessonSkipPlate", PoolUi.Middle, new Vector2(0f, -1f), new Vector2(76f, PlateHeight), out Image plate);
            plate.pixelsPerUnitMultiplier = CornerScale;
            plate.raycastTarget = false;
            plate.transform.SetAsFirstSibling();
            button.targetGraphic = plate;
            return button;
        }

        // 쉬는 세기 띠의 자리에 선다. 위에 누가 이겼는지, 밑에 다음에 할 일.
        internal static ResultBar AddResultBar(Transform parent)
        {
            const float Width = 304f;
            RectTransform rect = PoolUi.AddPlate(parent, nameof(ResultBar), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(316f, 88f), out Image plate);
            plate.raycastTarget = true;
            TMP_Text verdict = PoolUi.AddLine(rect, "Verdict", new Vector2(-24f, 26f), new Vector2(210f, 26f), 21f);
            TextMeshProUGUI score = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(rect, "Score", PoolUi.Middle, new Vector2(112f, 26f), new Vector2(72f, 26f)), PoolStrings.EnglishCode, 21f, PoolUi.Ink);
            RectTransform row = PoolUi.AddRow(rect, "ResultActions", new Vector2(0f, -14f), new Vector2(Width - 8f, 44f));
            Button next = PoolUi.AddButton(row, "NextButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.ResultNext, "다음 시각", 21f);
            Button again = PoolUi.AddButton(row, "AgainButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.ResultAgain, "다시", 21f);
            Button clock = PoolUi.AddButton(row, "ClockButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.ResultClock, "시계", 21f);
            Button skip = PoolUi.AddButton(row, "ResultSkipButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.NightSkip, "다음 시각으로", 17f);
            var bar = rect.gameObject.AddComponent<ResultBar>();
            SceneFields.Fill(bar, ("_verdict", verdict), ("_score", score), ("_next", next), ("_again", again), ("_skip", skip), ("_clock", clock));
            return bar;
        }

        private static SolvedBar AddSolvedBar(Transform parent)
        {
            RectTransform rect = PoolUi.AddPlate(parent, nameof(SolvedBar), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(316f, 72f), out Image plate);
            plate.raycastTarget = true;
            RectTransform row = PoolUi.AddRow(rect, "SolvedActions", Vector2.zero, new Vector2(296f, 52f));
            Button next = PoolUi.AddButton(row, "NextProblemButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.ShelfNext, "다음", 21f);
            Button list = PoolUi.AddButton(row, "ListButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.ShelfList, "목록", 21f);
            var bar = rect.gameObject.AddComponent<SolvedBar>();
            SceneFields.Fill(bar, ("_next", next), ("_list", list));
            return bar;
        }

        // 사장님의 글씨는 기울고 노랗다. 다른 글은 모두 고양이가 본 것이라 반듯하다.
        private static EndingPanel AddEnding(Transform parent)
        {
            RectTransform root = UiSceneKit.CreateFill(parent, nameof(EndingPanel));
            TMP_Text first = AddOwnerLine(root, "OwnerFirst", GameText.EndingFirst, "밤새 누가 쳤을까.", -27f);
            TMP_Text second = AddOwnerLine(root, "OwnerSecond", GameText.EndingSecond, "창문은 조금 열어 둔다.", -58f);
            var art = PoolArtBuilder.Load<TableArtAsset>(PoolPaths.TableArt);
            OwnerHand hand = AddOwnerHand(root, art);

            RectTransform credits = UiSceneKit.CreateFill(root, "Credits");
            RectTransform box = PoolUi.AddFitBox(credits, "CreditsBox", new Vector2(320f, 560f));
            PoolUi.AddPlate(box, "CreditsPlate", PoolUi.Middle, new Vector2(0f, -10f), new Vector2(308f, 400f), out Image plate);
            plate.raycastTarget = true;
            AddCredits(box);
            Button done = PoolUi.AddButton(box, "CreditsDoneButton", PoolUi.Middle, new Vector2(0f, -166f), new Vector2(200f, 56f), GameText.CreditsDone, "시계로", 22f);
            var ending = root.gameObject.AddComponent<EndingPanel>();
            SceneFields.Fill(ending, ("_first", first), ("_second", second), ("_hand", hand), ("_art", art), ("_credits", credits.gameObject), ("_done", done));
            return ending;
        }

        // 초크는 손가락 밑에 있고, 소매는 손목에서 화면 밖까지 간다
        private static OwnerHand AddOwnerHand(RectTransform root, TableArtAsset art)
        {
            const float SleeveLength = 900f;
            const float CordLength = 900f;
            const float Overlap = 6f;
            Image cord = PoolUi.AddImage(root, "LampCord", Vector2.zero, new Vector2(12f, CordLength), PoolArtBuilder.Art("Title", "Title_Cord"), Color.white);
            cord.type = Image.Type.Sliced;
            RectTransform line = cord.rectTransform;
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 1f);
            line.pivot = new Vector2(0.5f, 0f);
            Image chalk = PoolUi.AddImage(root, "Chalk", Vector2.zero, Vector2.one * 18f, art.Chalk(ChalkChoice.Blue), Color.white);
            chalk.rectTransform.pivot = new Vector2(0.3f, 0.2f);
            Sprite pull = PoolArtBuilder.Art("Hand", "Hand_Pull");
            Image hand = PoolUi.AddImage(root, "OwnerHand", Vector2.zero, pull.rect.size / 3f, pull, Color.white);
            Image sleeve = PoolUi.AddImage(hand.transform, "Sleeve", Vector2.zero, new Vector2(48f, SleeveLength), PoolArtBuilder.Art("Hand", "Hand_Sleeve"), Color.white);
            sleeve.type = Image.Type.Sliced;
            RectTransform arm = sleeve.rectTransform;
            arm.anchorMin = arm.anchorMax = new Vector2(0.5f, 0f);
            arm.pivot = new Vector2(0.5f, 1f);
            arm.anchoredPosition = Vector2.up * Overlap;
            var owner = root.gameObject.AddComponent<OwnerHand>();
            SceneFields.Fill(
                owner,
                ("_hand", hand),
                ("_chalk", chalk),
                ("_cord", line),
                ("_pull", pull),
                ("_rest", PoolArtBuilder.Art("Hand", "Hand_Rest")),
                ("_write", PoolArtBuilder.Art("Hand", "Hand_Write")));
            foreach (Image one in new[] { cord, chalk, hand }) one.gameObject.SetActive(false);
            return owner;
        }

        internal static void AddCredits(Transform parent)
        {
            PoolUi.AddLabel(parent, "CreditsTagline", new Vector2(0f, 156f), new Vector2(284f, 30f), GameText.CreditsTagline, "당구장 고양이 삼 년이면 공을 친다.", 19f);
            TMP_Text body = PoolUi.AddLabel(parent, "CreditsBody", new Vector2(0f, 14f), new Vector2(284f, 236f), GameText.CreditsBody, "만든 곳", 15f);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.alignment = TextAlignmentOptions.Center;
        }

        private static TMP_Text AddOwnerLine(Transform parent, string name, string key, string preview, float y)
        {
            const float Tilt = 1.2f;
            RectTransform rect = UiSceneKit.CreateRect(parent, name, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(262f, 28f));
            rect.localRotation = Quaternion.Euler(0f, 0f, Tilt);
            TMP_Text text = PoolUi.Labels.AddLabel(rect, key, preview, 21f, PoolUi.LeastTextSize, PoolPalette.Lamp);
            text.fontStyle = FontStyles.Italic;
            return text;
        }
    }
}
