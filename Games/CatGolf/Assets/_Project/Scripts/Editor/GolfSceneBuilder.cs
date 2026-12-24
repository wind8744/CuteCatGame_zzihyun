using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.UI;
using CatGames.CatGolf.View;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.UI.SceneBuilding;
using TMPro;
using static CatGames.CatGolf.Editor.GolfUiKit;
using Delegate = System.Delegate;

namespace CatGames.CatGolf.Editor
{
    /// <summary>Boot, Title, Game 씬을 다시 만든다. 씬에서 손으로 고친 것은 남지 않는다. 크기와 자리는 390 폭의 화면의 pt 다.</summary>
    internal static class GolfSceneBuilder
    {
        private const string CatMotionPath = "Packages/com.catgames.cats/Runtime/Animation/SO_CatMotion_Standard.asset";

        // 이야기는 창 위에, 창은 홀 위에 덮인다
        private const int BaseOrder = 0;
        private const int WindowOrder = 10;
        private const int StoryOrder = 20;

        // 위의 줄
        private const float TopLine = -24f;
        private const float NewsLine = -70f;
        private const float PlateHeight = 34f;
        private const float NumberSize = 21f;
        private const float NameSize = 18f;

        // 아래의 줄
        private const float BottomLine = 33f;

        // 방의 테는 단추에서 이만큼 떨어진다
        private const float RoomGap = 6f;
        private const float RoomTop = ButtonHeight * 0.5f - TopLine + RoomGap;
        private const float RoomBottom = BottomLine + ButtonHeight * 0.5f + RoomGap;

        // 타이틀의 방: 화면의 높이를 10 u 로 본다
        private const float TitleHeight = 10f;
        private const float PointsPerUnit = ReferenceHeight / TitleHeight;

        // 일시정지 판과 타이틀의 아랫줄은 짧고 넓은 옛 화면에서 엄지에 맞게 커진다 (RoomyArea). 든 것보다 높게 잡아 태블릿에서 끝없이 커지지 않는다.
        private const float ButtonsNeed = 700f;

        private const float RuleSize = 15f;
        private const float CaptionSize = 15f;
        private const float BandHeight = 112f;

        // 띠가 홈 표시줄 밑까지 이어지고, 튀어 올라도 아래가 비지 않는다
        private const float BandDepth = 80f;

        // 새 공과 부칙이 함께 왔을 때 둘째 줄이 서는 곳. 타이틀에서는 위의 여백이 큰 화면에서도 두 줄이 로고의 방울과 귀 위에 든다.
        private static Vector2 NewsStep => new Vector2(0f, -48f);
        private static Vector2 TitleNewsStep => new Vector2(0f, -36f);
        private static Vector2 CatPlace => new Vector2(-0.25f, -1.55f);
        private static Vector2 BallPlace => new Vector2(0.95f, -1.5f);
        internal static Color Background => new Color32(0x9C, 0xB6, 0xA0, 0xFF);

        public static void Build()
        {
            BuildBoot();
            BuildTitle();
            BuildGame();
        }

        private static void BuildBoot()
        {
            Scene scene = UiSceneKit.OpenEmptied(GolfPaths.BootScene, GolfPaths.TemplateScene, Background, out _);
            new GameObject(nameof(GameBootstrap)).AddComponent<GameBootstrap>();
            UiSceneKit.Save(scene);
        }

        private static void BuildTitle()
        {
            Scene scene = UiSceneKit.OpenEmptied(GolfPaths.TitleScene, GolfPaths.TemplateScene, Background, out Camera camera);
            TitleRoom room = AddTitleRoom(camera);
            UiSceneKit.CreateEventSystem(GolfPaths.UiActions);
            RectTransform canvas = CreateCanvas("UI_Title", BaseOrder);

            // 공과 고양이는 화면의 가운데에서 재므로 안전 영역에 맞추지 않는다
            RectTransform touches = UiSceneKit.CreateFill(canvas, "Touches");
            Button cat = AddTouch(touches, "CatButton", CatPlace, new Vector2(-24f, 72f), new Vector2(136f, 156f)).gameObject.AddComponent<Button>();
            cat.transition = Selectable.Transition.None;
            cat.navigation = new Navigation { mode = Navigation.Mode.None };
            AddSound(cat, GolfSoundId.UiTap);
            RectTransform startRect = AddTouch(touches, "StartButton", BallPlace, Vector2.zero, new Vector2(112f, 112f));
            var start = startRect.gameObject.AddComponent<BallTouch>();

            // 이름표를 눌러도 공을 누른 것이다 (누름이 부모로 올라간다)
            RectTransform plate = AddPlate(startRect, "StartPlate", Middle, new Vector2(-BallPlace.x * PointsPerUnit, -92f), new Vector2(236f, 50f));
            plate.GetComponent<Image>().raycastTarget = true;
            TMP_Text label = AddLine(UiSceneKit.CreateRect(plate, "Label", Middle, Vector2.zero, new Vector2(170f, 36f)), GameText.TitleStart, "시작", 25f);
            RectTransform badge = AddPicture(plate, "Badge", "SPR_Hud_HoleBadge", Left, new Vector2(4f, 0f));
            TMP_Text number = Labels.AddNumber(UiSceneKit.CreateRect(badge, "Number", Middle, Vector2.zero, Vector2.one * 30f), GolfStrings.KoreanCode, 19f, Ink);

            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            AddLogo(UiSceneKit.CreateRect(content, "Logo", Middle, new Vector2(0f, 195f), new Vector2(340f, 222f)));
            RectTransform bottom = UiSceneKit.CreateFill(content, "Menu");
            RectTransform menu = AddRoom(bottom, ButtonsNeed);
            Button settings = AddCaptioned(menu, "SettingsButton", Bottom, new Vector2(-118f, 62f), "SPR_SettingsButton", GolfStrings.TitleSettings, "설정");
            Button book = AddCaptioned(menu, "BookButton", Bottom, new Vector2(0f, 62f), "SPR_BookButton", GolfStrings.TitleBook, "규칙서");
            RectTransform mark = AddPicture(book.transform, "BookNew", "SPR_New_Mark", Vector2.one, new Vector2(-3f, -3f));
            Button daily = AddCaptioned(menu, "DailyButton", Bottom, new Vector2(118f, 62f), "SPR_DailyButton", GolfStrings.TitleDaily, "오늘의 홀");
            RectTransform dailyMark = AddPicture(daily.transform, "DailyNew", "SPR_New_Mark", Vector2.one, new Vector2(-3f, -3f));
            SceneFields.FillArray(menu.gameObject.AddComponent<HandMirror>(), "_targets", settings.transform, daily.transform);

            // 아래쪽은 홀의 이름표와 단추의 자리다. 로고 위에 뜬다.
            NewsTag news = AddNews(content, Top, new Vector2(0f, -18f), TitleNewsStep, 34f);
            SaveNotice notice = AddSaveNotice(content);
            UiSceneKit.FitSafeArea(canvas, content);

            RectTransform windows = CreateCanvas("UI_Windows", WindowOrder);
            RulebookPanel bookPanel = BookBuilder.Add(windows, out RectTransform bookArea);
            SettingsPanel settingsPanel = WindowBuilder.AddSettings(windows, out RectTransform settingsArea);
            DailyPanel dailyPanel = WindowBuilder.AddDaily(windows, out RectTransform dailyArea);
            FurPanel furPanel = WindowBuilder.AddFurs(windows, out RectTransform furArea);
            UiSceneKit.FitSafeArea(windows, bookArea, settingsArea, dailyArea, furArea);

            var title = new GameObject(nameof(TitleScreen)).AddComponent<TitleScreen>();
            SceneFields.Fill(
                title,
                ("_room", room),
                ("_start", start),
                ("_cat", cat),
                ("_sounds", Sounds()),
                ("_label", EventOf(label)),
                ("_badge", badge.gameObject),
                ("_number", number),
                ("_settings", settings),
                ("_book", book),
                ("_bookMark", mark.gameObject),
                ("_daily", daily),
                ("_dailyMark", dailyMark.gameObject),
                ("_news", news),
                ("_notice", notice),
                ("_settingsPanel", settingsPanel),
                ("_bookPanel", bookPanel),
                ("_dailyPanel", dailyPanel),
                ("_furPanel", furPanel));
            SceneFields.FillArray(title, "_underWindows", menu.gameObject.AddComponent<CanvasGroup>(), plate.gameObject.AddComponent<CanvasGroup>(), notice.GetComponent<CanvasGroup>());
            UiSceneKit.Save(scene);
        }

        // 로고 위의 빈 자리. 아래쪽은 홀의 이름표를 덮는다. 누름을 받지 않는다.
        private static SaveNotice AddSaveNotice(RectTransform content)
        {
            RectTransform plate = AddPlate(content, "SaveNotice", Top, new Vector2(0f, -30f), new Vector2(330f, 50f));
            var group = plate.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            TMP_Text line = AddText(UiSceneKit.CreateRect(plate, "SaveLine", Middle, Vector2.zero, new Vector2(304f, 42f)), GameText.SaveFailed, "저장하지 못했다. 기기에 자리가 모자란 듯하니 조금 비워 보자.", 16f, TextAlignmentOptions.Center);
            line.gameObject.AddComponent<EvenLines>();
            var notice = plate.gameObject.AddComponent<SaveNotice>();
            SceneFields.Fill(notice, ("_line", EventOf(line)));
            plate.gameObject.SetActive(false);
            return notice;
        }

        // 거실의 무늬 위에 고양이와 공. 카메라는 화면의 높이를 10 u 로 본다.
        private static TitleRoom AddTitleRoom(Camera camera)
        {
            const float RoomSize = 48f;
            const float CatScale = 1.15f;
            camera.orthographicSize = TitleHeight * 0.5f;
            var art = GolfArtBuilder.Load<PlayArtAsset>(GolfPaths.PlayArt);
            var room = new GameObject("Room").AddComponent<TitleRoom>();
            Transform root = room.transform;
            SpriteRenderer backdrop = AddSprite(root, "Backdrop", GolfArtBuilder.Load<GimmickArtAsset>(GolfPaths.GimmickArt).GetBackdrop(HoleNumbers.First), Vector2.zero, ViewOrder.Backdrop);
            backdrop.drawMode = SpriteDrawMode.Tiled;
            backdrop.size = Vector2.one * RoomSize;
            AddSprite(root, "Mat", art.TeeMat, BallPlace, ViewOrder.Mat);
            AddSprite(root, "CatShadow", art.CatShadow, CatPlace, ViewOrder.CatShadow).transform.localScale = Vector3.one * CatScale;
            SpriteRenderer shadow = AddSprite(root, "BallShadow", art.BallShadow, BallPlace, ViewOrder.BallShadow);
            SpriteRenderer ball = AddSprite(root, "Ball", art.GetBallRoll(BallKind.Bell, 0), BallPlace, ViewOrder.Ball);
            CatAnimator hero = AddHero(root);
            hero.transform.localPosition = CatPlace;
            hero.transform.localScale = Vector3.one * CatScale;
            SceneFields.Fill(room, ("_camera", camera), ("_art", art), ("_hero", hero), ("_ball", ball), ("_ballShadow", shadow.transform), ("_sounds", Sounds()));
            return room;
        }

        // 방의 한 점을 따라가는 보이지 않는 자리
        private static RectTransform AddTouch(RectTransform parent, string name, Vector2 place, Vector2 offset, Vector2 size)
        {
            var anchor = new Vector2(0.5f, 0.5f + place.y / TitleHeight);
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, new Vector2(place.x * PointsPerUnit, 0f) + offset, size);
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            return rect;
        }

        // 아래에 작은 글이 붙은 그림 단추
        private static Button AddCaptioned(Transform parent, string name, Vector2 anchor, Vector2 position, string art, string key, string preview)
        {
            const float Grow = 1.15f;
            Button button = AddArtButton(parent, name, anchor, position, art, GolfSoundId.UiTap, Grow);
            RectTransform plate = AddPlate(button.transform, "CaptionPlate", Bottom, new Vector2(0f, -15f), new Vector2(104f, 25f));
            AddLine(UiSceneKit.CreateRect(plate, "Caption", Middle, Vector2.zero, new Vector2(92f, 21f)), key, preview, CaptionSize, 9f);
            return button;
        }

        private static void AddLogo(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            var localized = rect.gameObject.AddComponent<LocalizeSpriteEvent>();
            localized.AssetReference.SetReference(GameText.AssetTableName, GameText.LogoKey);
            var setSprite = (UnityAction<Sprite>)Delegate.CreateDelegate(typeof(UnityAction<Sprite>), image, "set_sprite");
            UnityEventTools.AddPersistentListener(localized.OnUpdateAsset, setSprite);
        }

        private static void BuildGame()
        {
            Scene scene = UiSceneKit.OpenEmptied(GolfPaths.GameScene, GolfPaths.TemplateScene, Background, out Camera camera);
            if (!camera.TryGetComponent(out HoleFraming framing)) framing = camera.gameObject.AddComponent<HoleFraming>();
            UiSceneKit.CreateEventSystem(GolfPaths.UiActions);

            RectTransform canvas = CreateCanvas("UI_Hole", BaseOrder);
            RectTransform padRect = UiSceneKit.CreateFill(canvas, "AimPad");
            padRect.gameObject.AddComponent<Image>().color = Color.clear;
            var pad = padRect.gameObject.AddComponent<AimPad>();
            HoleHud hud = AddHud(canvas, out Button[] thumbs);
            HoleCard card = AddCard(canvas, out RectTransform cardArea);
            ResultBand result = AddResult(canvas, out RectTransform resultArea);
            PausePanel pause = AddPause(canvas, out RectTransform pauseArea);
            RectTransform room = UiSceneKit.CreateFill(canvas, "Room");
            room.offsetMin = new Vector2(0f, RoomBottom);
            room.offsetMax = new Vector2(0f, -RoomTop);
            SceneFields.Fill(framing, ("_room", room));
            UiSceneKit.FitSafeArea(canvas, cardArea, (RectTransform)hud.transform, resultArea, pauseArea, room);

            RectTransform windows = CreateCanvas("UI_Windows", WindowOrder);
            RulebookPanel book = BookBuilder.Add(windows, out RectTransform bookArea);
            SettingsPanel settings = WindowBuilder.AddSettings(windows, out RectTransform settingsArea);
            UiSceneKit.FitSafeArea(windows, bookArea, settingsArea);
            RectTransform stories = CreateCanvas("UI_Story", StoryOrder);
            StoryScreen story = StoryBuilder.AddStory(stories, out RectTransform storyArea);
            EndingScreen ending = StoryBuilder.AddEnding(stories, out RectTransform endingArea);
            UiSceneKit.FitSafeArea(stories, storyArea, endingArea);

            // 씬을 연 뒤에 불러온다: 열면 앞서 불러온 참조가 무효가 된다
            var feel = GolfArtBuilder.Load<FeelSettingsAsset>(GolfPaths.FeelSettings);
            var runner = new GameObject(nameof(HoleRunner)).AddComponent<HoleRunner>();
            SceneFields.Fill(runner, ("_tuning", GolfArtBuilder.Load<ShotTuningAsset>(GolfPaths.ShotTuning)), ("_feel", feel), ("_pad", pad));
            SceneFields.Fill(runner.gameObject.AddComponent<HoleHaptics>(), ("_runner", runner));

            // 엄지가 쉬는 구석의 단추 위에서 당기기 시작해도 당김이다
            foreach (Button thumb in thumbs) SceneFields.Fill(thumb.gameObject.AddComponent<PullThrough>(), ("_runner", runner), ("_pad", pad), ("_feel", feel));
            var sound = new GameObject(nameof(HoleAudio)).AddComponent<HoleAudio>();
            SceneFields.Fill(sound, ("_runner", runner), ("_set", Sounds()));

            var view = new GameObject(nameof(HoleView)).AddComponent<HoleView>();
            SceneFields.Fill(sound, ("_view", view));
            CatAnimator hero = AddHero(view.transform);
            CatAnimator mochi = AddResident(GolfArtBuilder.Mochi, view.transform);
            CatAnimator nabi = AddResident(GolfArtBuilder.Nabi, view.transform);
            CatAnimator kkami = AddResident(GolfArtBuilder.Kkami, view.transform);
            SceneFields.Fill(
                view,
                ("_runner", runner),
                ("_pad", pad),
                ("_framing", framing),
                ("_feel", feel),
                ("_art", GolfArtBuilder.Load<PlayArtAsset>(GolfPaths.PlayArt)),
                ("_gimmickArt", GolfArtBuilder.Load<GimmickArtAsset>(GolfPaths.GimmickArt)),
                ("_hero", hero),
                ("_mochi", mochi),
                ("_nabi", nabi),
                ("_kkami", kkami),
                ("_nabiActions", GolfArtBuilder.Load<CatActionSet>(CatPoseSetBuilder.ResidentActionSetPath(GolfArtBuilder.Nabi))),
                ("_kkamiActions", GolfArtBuilder.Load<CatActionSet>(CatPoseSetBuilder.ResidentActionSetPath(GolfArtBuilder.Kkami))));

            var game = new GameObject(nameof(GameScreen)).AddComponent<GameScreen>();
            SceneFields.Fill(
                game,
                ("_runner", runner),
                ("_view", view),
                ("_audio", sound),
                ("_hud", hud),
                ("_card", card),
                ("_result", result),
                ("_pause", pause),
                ("_daily", GolfArtBuilder.Load<DailySetAsset>(GolfPaths.DailySet)),
                ("_story", story),
                ("_ending", ending),
                ("_book", book),
                ("_settingsPanel", settings));
            UiSceneKit.Save(scene);
        }

        // 이름, 타수, 파, 일시정지. 넓은 화면에서도 가운데에 모여 있다.
        private static HoleHud AddHud(RectTransform canvas, out Button[] thumbs)
        {
            RectTransform root = UiSceneKit.CreateFill(canvas, "Hud");
            RectTransform namePlate = AddPlate(root, "NamePlate", Top, new Vector2(-94f, TopLine), new Vector2(150f, PlateHeight));
            TMP_Text name = Labels.AddLabel(
                UiSceneKit.CreateRect(namePlate, "HoleName", Middle, new Vector2(9f, 0f), new Vector2(116f, 30f)),
                GameText.HoleName(HoleNumbers.First), "첫 톡", NameSize, LeastTextSize, Ink);
            RectTransform badge = AddPicture(root, "HoleBadge", "SPR_Hud_HoleBadge", Top, new Vector2(-163f, TopLine));
            TMP_Text hole = Labels.AddNumber(UiSceneKit.CreateRect(badge, "HoleNumber", Middle, Vector2.zero, Vector2.one * 30f), GolfStrings.KoreanCode, 19f, Ink);

            RectTransform strokePlate = AddPlate(root, "StrokePlate", Top, new Vector2(25f, TopLine), new Vector2(72f, PlateHeight));
            AddPicture(strokePlate, "Icon", "SPR_Hud_Strokes", Middle, new Vector2(-12f, 0f));
            TMP_Text strokes = Labels.AddNumber(
                UiSceneKit.CreateRect(strokePlate, "Strokes", Middle, new Vector2(20f, 0f), new Vector2(28f, 30f)), GolfStrings.KoreanCode, NumberSize, Ink);
            RectTransform parPlate = AddPlate(root, "ParPlate", Top, new Vector2(99f, TopLine), new Vector2(64f, PlateHeight));
            AddPicture(parPlate, "Icon", "SPR_Hud_Par", Middle, new Vector2(-12f, 1f));
            TMP_Text par = Labels.AddNumber(
                UiSceneKit.CreateRect(parPlate, "Par", Middle, new Vector2(15f, 0f), new Vector2(26f, 30f)), GolfStrings.KoreanCode, NumberSize, Ink);

            Button pause = AddArtButton(root, "PauseButton", Vector2.one, new Vector2(-34f, TopLine), "SPR_PauseButton");
            Reach(pause.GetComponent<Image>(), LeastTouch, LeastTouch * 0.5f + TopLine);
            Button restart = AddArtButton(root, "RestartButton", new Vector2(1f, 0f), new Vector2(-44f, BottomLine), "SPR_RestartButton", GolfSoundId.UiTap);
            Button later = AddWideButton(root, "LaterButton", Vector2.zero, new Vector2(90f, BottomLine), new Vector2(152f, 52f), false, GolfStrings.HudLater, "이 홀은 나중에", GolfSoundId.UiTap, 17f);
            later.gameObject.SetActive(false);
            thumbs = new[] { restart, later };
            RectTransform suspended = UiSceneKit.CreateRect(root, "Suspended", Middle, Vector2.zero, new Vector2(ButtonWidth, ButtonHeight) * 1.6f);
            AddPicture(suspended, GolfArtBuilder.Ui("SPR_PauseButton_Normal"));
            suspended.gameObject.SetActive(false);

            var hud = root.gameObject.AddComponent<HoleHud>();
            SceneFields.Fill(
                hud,
                ("_hole", hole),
                ("_strokes", strokes),
                ("_par", par),
                ("_name", name.GetComponent<LocalizeStringEvent>()),
                ("_pause", pause),
                ("_restart", restart),
                ("_later", later),
                ("_suspended", suspended.gameObject));
            return hud;
        }

        // 이름표 줄을 잠깐 덮는다: 그 밑에 두면 큰 홀의 위쪽을 가린다. 일시정지 단추 앞에서 끝난다.
        private static HoleCard AddCard(RectTransform canvas, out RectTransform area)
        {
            area = UiSceneKit.CreateFill(canvas, "CardArea");
            RectTransform plate = AddPlate(area, "HoleCard", Top, new Vector2(-27f, TopLine), new Vector2(320f, 44f));
            var card = plate.gameObject.AddComponent<HoleCard>();
            var group = plate.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            SceneFields.Fill(card, ("_rule", AddRule(plate, new Vector2(-17f, 0f), new Vector2(268f, 38f))), ("_trick", AddPaw(plate, "CardTrick", new Vector2(138f, 0f), 36f)));
            return card;
        }

        private static ResultBand AddResult(RectTransform canvas, out RectTransform area)
        {
            const float StampSize = 44f;
            area = UiSceneKit.CreateFill(canvas, "ResultArea");
            RectTransform band = UiSceneKit.CreateRect(area, "ResultBand", Bottom, Vector2.zero, new Vector2(ReferenceWidth, BandHeight));
            band.pivot = Bottom;
            RectTransform plate = AddPlate(band, "Plate", Middle, new Vector2(0f, -BandDepth * 0.5f), new Vector2(ReferenceWidth - 6f, BandHeight + BandDepth), "SPR_Result_Band");
            plate.SetAsFirstSibling();
            // 새 소식은 이름표 줄 밑이다: 띠 위에 두면 컵 곁의 고양이를 덮는다
            NewsTag news = AddNews(area, Top, new Vector2(0f, NewsLine), NewsStep, 44f);
            RectTransform ribbon = UiSceneKit.CreateRect(band, "Ribbon", Left, new Vector2(108f, 27f), new Vector2(188f, 52f));
            Slice(ribbon, "SPR_Result_Ribbon", 1.3f);
            TMP_Text score = AddLine(UiSceneKit.CreateRect(ribbon, "Score", Middle, new Vector2(0f, 3f), new Vector2(140f, 34f)), GameText.Score(ScoreName.Par), "파", 26f, 13f);

            RectTransform row = UiSceneKit.CreateRect(band, "StampRow", Left, new Vector2(108f, -25f), new Vector2(170f, StampSize));
            var stamps = new Object[]
            {
                AddStamp(row, "StampIn", new Vector2(-54f, 0f), StampSize, "SPR_Stamp_Cup"),
                AddStamp(row, "StampPar", Vector2.zero, StampSize, "SPR_Stamp_Flag"),
                AddPaw(row, "StampBest", new Vector2(54f, 0f), StampSize),
            };
            RectTransform handle = AddPicture(row, "StampHandle", "SPR_Stamp_Handle", Middle, Vector2.zero);
            handle.pivot = Bottom;
            handle.gameObject.SetActive(false);

            RectTransform dailyRow = UiSceneKit.CreateRect(band, "DailyRow", Left, new Vector2(108f, -25f), new Vector2(180f, StampSize));
            StampSlot dailyPaw = AddStamp(dailyRow, "DailyPaw", new Vector2(-64f, 0f), StampSize, "SPR_Stamp_Paw");
            AddLine(UiSceneKit.CreateRect(dailyRow, "DailyLine", Middle, new Vector2(24f, 0f), new Vector2(124f, 30f)), GameText.Extra(RuleExtra.FirstDaily), "내일도 한다.", 19f);
            dailyRow.gameObject.SetActive(false);

            Button restart = AddArtButton(band, "ResultRestartButton", Right, new Vector2(-122f, 4f), "SPR_RestartButton", GolfSoundId.UiTap);
            Button next = AddArtButton(band, "NextButton", Right, new Vector2(-50f, 4f), "SPR_NextButton", GolfSoundId.UiTap, 1.2f);

            var result = area.gameObject.AddComponent<ResultBand>();
            SceneFields.Fill(
                result,
                ("_plate", band),
                ("_score", EventOf(score)),
                ("_ribbon", ribbon),
                ("_stampRow", row),
                ("_handle", handle),
                ("_dailyRow", dailyRow),
                ("_dailyPaw", dailyPaw),
                ("_newsTag", news),
                ("_restart", restart),
                ("_next", next),
                ("_sounds", Sounds()));
            SceneFields.FillArray(result, "_stamps", stamps);
            return result;
        }

        private static PausePanel AddPause(RectTransform canvas, out RectTransform area)
        {
            RectTransform panel = UiSceneKit.CreateFill(canvas, "PausePanel");

            // 어두운 바탕이 뒤의 판을 막는다: 멈춘 동안에는 겨눌 수 없다
            panel.gameObject.AddComponent<Image>().color = Dim;
            area = UiSceneKit.CreateFill(panel, "Area");
            RectTransform room = AddRoom(UiSceneKit.CreateFill(area, "Body"), ButtonsNeed);
            RectTransform card = AddPlate(room, "Card", Middle, new Vector2(0f, 180f), new Vector2(330f, 96f));
            LocalizeStringEvent name = AddName(card, 28f);
            LocalizeStringEvent rule = AddRule(card, new Vector2(0f, -14f), new Vector2(302f, 48f));
            var size = new Vector2(236f, 62f);
            Button resume = AddWideButton(room, "ResumeButton", Middle, new Vector2(0f, 84f), size, true, GolfStrings.PauseResume, "계속", GolfSoundId.UiBack, 25f);
            Button restart = AddWideButton(room, "PauseRestartButton", Middle, new Vector2(0f, 14f), size, false, GolfStrings.PauseRestart, "다시", GolfSoundId.UiTap);
            Button book = AddCaptioned(room, "PauseBookButton", Middle, new Vector2(-110f, -70f), "SPR_BookButton", GolfStrings.TitleBook, "규칙서");
            Button settings = AddCaptioned(room, "PauseSettingsButton", Middle, new Vector2(0f, -70f), "SPR_SettingsButton", GolfStrings.TitleSettings, "설정");
            Button title = AddCaptioned(room, "TitleButton", Middle, new Vector2(110f, -70f), "SPR_HomeButton", GolfStrings.PauseTitle, "타이틀로");

            RectTransform tools = UiSceneKit.CreateRect(room, "Tools", Middle, new Vector2(0f, -178f), new Vector2(240f, 60f));
            Button previous = AddArtButton(tools, "PreviousButton", Middle, new Vector2(-76f, 0f), "SPR_NextButton", GolfSoundId.UiTap);
            previous.transform.localScale = new Vector3(-1f, 1f, 1f);
            Button slow = AddArtButton(tools, "SlowButton", Middle, Vector2.zero, "SPR_PauseButton", GolfSoundId.UiTap);
            Button next = AddArtButton(tools, "SkipButton", Middle, new Vector2(76f, 0f), "SPR_NextButton", GolfSoundId.UiTap);

            var pause = new GameObject(nameof(PausePanel)).AddComponent<PausePanel>();
            SceneFields.Fill(
                pause,
                ("_panel", panel.gameObject),
                ("_name", name),
                ("_rule", rule),
                ("_resume", resume),
                ("_restart", restart),
                ("_book", book),
                ("_settings", settings),
                ("_title", title),
                ("_tools", tools.gameObject),
                ("_previous", previous),
                ("_next", next),
                ("_slow", slow),
                ("_slowGroup", slow.gameObject.AddComponent<CanvasGroup>()));
            return pause;
        }

        private static LocalizeStringEvent AddName(RectTransform plate, float y)
        {
            RectTransform rect = UiSceneKit.CreateRect(plate, "Name", Middle, new Vector2(0f, y), new Vector2(300f, 26f));
            return Labels.AddLabel(rect, GameText.HoleName(HoleNumbers.First), "첫 톡", NameSize, LeastTextSize, Ink).GetComponent<LocalizeStringEvent>();
        }

        private static LocalizeStringEvent AddRule(RectTransform plate, Vector2 place, Vector2 size)
        {
            RectTransform rect = UiSceneKit.CreateRect(plate, "Rule", Middle, place, size);
            TMP_Text rule = Labels.AddLabel(rect, GameText.Rule(HoleNumbers.First), "공은 톡 친다.", RuleSize, LeastTextSize, Ink);
            rule.textWrappingMode = TextWrappingModes.Normal;
            rule.alignment = TextAlignmentOptions.Center;
            rect.gameObject.AddComponent<EvenLines>();
            return rule.GetComponent<LocalizeStringEvent>();
        }

        // 표준 상태의 움직임은 자식 그림에 걸린다. 자리와 기울임은 부모에 준다.
        private static CatAnimator AddCat(string name, CatPoseSet poses, int order)
        {
            var root = new GameObject(name);
            SpriteRenderer body = AddSprite(root.transform, "Body", poses.GetSprite(CatPose.Stand), Vector2.zero, order);
            var animator = root.AddComponent<CatAnimator>();
            SceneFields.Fill(animator, ("_renderer", body), ("_poses", poses), ("_motion", GolfArtBuilder.Load<CatMotion>(CatMotionPath)));
            return animator;
        }

        // 주인공은 고른 털로 깨어난다. 씬은 어느 털도 가리키지 않아 쓰는 아틀라스 하나만 메모리에 오른다.
        private static CatAnimator AddHero(Transform parent)
        {
            var root = new GameObject("Hero");
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            SpriteRenderer body = AddSprite(root.transform, "Body", null, Vector2.zero, ViewOrder.Cat);
            var animator = root.AddComponent<CatAnimator>();
            SceneFields.Fill(animator, ("_renderer", body), ("_motion", GolfArtBuilder.Load<CatMotion>(CatMotionPath)));
            return animator;
        }

        // 홀에 사는 고양이의 본. 꺼 두고 뷰가 홀마다 베껴 쓴다.
        private static CatAnimator AddResident(string name, Transform parent)
        {
            CatAnimator cat = AddCat(name, GolfArtBuilder.Load<CatPoseSet>(CatPoseSetBuilder.ResidentPoseSetPath(name)), ViewOrder.OtherCat);
            cat.transform.SetParent(parent, false);
            cat.gameObject.SetActive(false);
            return cat;
        }

        private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Vector2 position, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localPosition = position;
            renderer.sharedMaterial = GolfArtBuilder.Load<Material>(GolfPaths.UnlitMaterial);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
