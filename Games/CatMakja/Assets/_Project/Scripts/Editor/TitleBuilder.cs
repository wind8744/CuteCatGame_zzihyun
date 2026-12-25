using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using CatGames.Cats.Editor;
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// Title 씬을 만든다: 메뉴(`UI_Title`), 털 고르기(`UI_Fur`), 대진표 둘(`UI_Bracket`, `UI_League`), 설정(`UI_Settings`), 엔딩과 크레딧(CutBuilder),
    /// 엔딩 뒤의 화면들(DailyPageBuilder, FreePageBuilder, StickerPageBuilder). 골목의 바탕은 메뉴의 캔버스에 있어 다른 화면의 뒤에도 보인다. 한 번에 하나만 켜는 것은 TitleScreen 이다.
    /// </summary>
    internal static class TitleBuilder
    {
        internal const string CanvasName = "UI_Title";
        internal const string FurCanvasName = "UI_Fur";
        internal const string BracketCanvasName = "UI_Bracket";
        internal const string LeagueCanvasName = "UI_League";

        private const string KoreanLogoSprite = "SPR_Logo_Ko";
        private const string EnglishLogoSprite = "SPR_Logo_En";
        private const string BackdropName = "Backdrop";
        private const string TrophyPrefix = "Trophy_";
        private const int PageOrder = 5;
        private const float KoreanLogoWidth = 900f;
        private const float EnglishLogoWidth = 1000f;
        private const float HorizonY = 0.49f;
        private const float WallHeight = 220f;
        private const float WallOverhang = 40f;
        private const float PropDrop = 26f;
        private const float CrownTilt = 8f;
        private const float AsideX = 225f;

        // 엔딩 뒤의 작은 단추 두 줄
        private const float RowY = 240f;
        private const float LastRowY = 81f;
        private const float MapPickerY = 81f;
        private const float StartY = 420f;
        private const float BracketBackY = -662f;

        // 카드 밖 장식 (CardBuilder.Topper): 깃발 줄, 고추 화분, 참새
        private const float BannerScale = 0.66f;
        private const float BannerLift = 44f;
        private const float PepperScale = 1.25f;
        private const float PepperX = 350f;
        private const float SitDrop = -6f;
        private const float FootGap = -26f;
        private const float FootX = 250f;
        private const float PawScale = 0.7f;

        // 매운맛 리그의 판마다 담 밑에 놓이는 소품 (그림 묶음, 이름, 가로 자리, 배율). 판의 차례와 같다.
        private static readonly (string Group, string Sprite, float X, float Scale)[] Trophies =
        {
            ("Alley", "SPR_AlleyBoxPile_2", 0.635f, 0.72f),
            ("Rooftop", "SPR_Rooftop_PepperPot", 0.2f, 1.15f),
            ("Market", "SPR_Market_FishBox", 0.775f, 0.95f),
            ("Living", "SPR_Living_YarnBasket", 0.325f, 1f),
        };

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Vector2 NameAnchor = new Vector2(0.5f, 0.735f);
        private static readonly Vector2 CatsAnchor = new Vector2(0.5f, 0.42f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        // 시험용 전환 단추: 시작 단추의 왼쪽 위, 고양이들의 발밑 땅. 화면의 위쪽은 로고가 다 쓰고 (한국어 로고의 위아래에 단추 하나의 높이가 남지 않는다)
        // 담의 높이에는 모찌의 얼굴이 있다. 가장 낮은 화면 (16:9) 에서 모찌의 발과 시작 단추 사이에 꼭 이 단추의 높이가 남는다.
        private const float WhiffGap = 24f;
        private static readonly Vector2 WhiffSize = new Vector2(320f, CardBuilder.MinTouch);
        private static readonly Vector2 WhiffPlace = new Vector2(-360f, StartY + (StartHeight + CardBuilder.MinTouch) * 0.5f + WhiffGap);

        // 큰 단추의 줄 (S6c). 방 서비스가 있으면 시작과 "친구와 온라인" 이 나란히 선다: 온라인은 큰 모드라 구석이 아니라 엄지가 닿는 줄에 둔다.
        // 줄을 하나 더 쌓을 높이는 없다 (4:3 과 16:9 화면에서 고양이들의 발이 시작 단추에 닿아 있다). 방 서비스가 없으면 시작이 혼자 가운데에 선다 (TitleMenu).
        private const float StartHeight = 200f;
        private const float SoloStartWidth = 640f;
        private const float PairStartWidth = 550f;
        private const float PairStartX = -225f;
        private const float OnlineWidth = 430f;
        private const float OnlineX = 285f;
        private const float OnlineFont = 52f;
        private const float OnlineFaceSize = 96f;
        private const float OnlineFaceX = 56f;
        private const float OnlineFaceY = 38f;
        private static readonly Vector2 OnlineLabelMin = new Vector2(30f, 22f);
        private static readonly Vector2 OnlineLabelMax = new Vector2(-30f, 90f);

        public static void Build()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.TitleScene, UiPalette.Cream, out _);
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, 0, true);
            Object[] trophies = BuildBackdrop(canvas);
            var screen = new SerializedObject(canvas.gameObject.AddComponent<TitleScreen>());
            SceneKit.SetObject(screen, "_pacer", canvas.gameObject.AddComponent<RestPacer>());
            BuildMenu(canvas, screen, trophies);
            SceneKit.SetObject(screen, "_fur", BuildFur());
            SceneKit.SetObject(screen, "_bracket", BuildBracket(BracketCanvasName, MakjaPaths.Cup, MakjaStrings.CupTitle, MakjaStrings.CupChampion, MakjaStrings.LeagueTitle, false));
            SceneKit.SetObject(screen, "_leaguePage", BuildBracket(LeagueCanvasName, MakjaPaths.League, MakjaStrings.LeagueTitle, MakjaStrings.LeagueCrowned, MakjaStrings.CupShort, true));
            SceneKit.SetObject(screen, "_daily", DailyPageBuilder.Build(PageOrder));
            SceneKit.SetObject(screen, "_free", FreePageBuilder.Build(PageOrder));
            SceneKit.SetObject(screen, "_stickers", StickerPageBuilder.Build(PageOrder));
            SceneKit.SetObject(screen, "_online", OnlinePageBuilder.Build(PageOrder));
            SceneKit.SetObject(screen, "_room", RoomPageBuilder.Build(PageOrder));
            SceneKit.SetObject(screen, "_opening", StickerPageBuilder.BuildOpening(PageOrder));
            SceneKit.SetObject(screen, "_settings", SettingsBuilder.Build(true));
            SceneKit.SetObject(screen, "_ending", CutBuilder.BuildEnding());
            SceneKit.SetObject(screen, "_credits", CutBuilder.BuildCredits());
            SceneKit.SetObject(screen, "_cup", MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.Cup));
            SceneKit.SetObject(screen, "_league", MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.League));
            SceneKit.SetObject(screen, "_matches", MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu));
            SceneKit.SetObject(screen, "_practice", MakjaDataBuilder.LoadRequired<PracticeAsset>(MakjaPaths.Practice));
            SceneKit.SetObject(screen, "_audio", MakjaDataBuilder.LoadRequired<AudioSetAsset>(MakjaPaths.AudioSet));
            SceneKit.Find(screen, "_koreanLocaleCode").stringValue = MakjaStrings.KoreanCode;
            screen.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.CreateEventSystem();
            SceneKit.Save(scene);
        }

        private static void BuildMenu(RectTransform canvas, SerializedObject screen, Object[] trophies)
        {
            RectTransform menu = SceneKit.CreateRect(canvas, "Menu", Vector2.zero, Vector2.zero, Vector2.zero);
            menu.anchorMax = Vector2.one;

            Image koreanLogo = AddLogo(menu, "Logo_Ko", KoreanLogoSprite, KoreanLogoWidth);
            Image englishLogo = AddLogo(menu, "Logo_En", EnglishLogoSprite, EnglishLogoWidth);

            RectTransform cats = SceneKit.CreateRect(menu, "Cats", CatsAnchor, Vector2.zero, Vector2.zero);

            // 막는 둘의 사이로 깃발을 든 주인공이 나서고 짝꿍이 곁에 선다
            TitleCat(cats, BalanceReport.Mochi, -335f, 110f, 400f, 0.2f);
            TitleCat(cats, BalanceReport.Nabi, 335f, 110f, 380f, 0.55f);
            TitleCat(cats, BalanceReport.Kkami, 175f, 5f, 330f, 0.8f);
            Image hero = TitleCat(cats, BalanceReport.Hero, -95f, 0f, 440f, 0f);
            AddHeroFace(hero, CatPose.Stand);
            AddFlag(hero, new Vector2(200f, 248f));
            Image crown = AddCrown(hero);

            Button start = SceneKit.CreateButton(
                menu, "StartButton", MakjaStrings.TitleStart, CardBuilder.Primary, SoundId.UiStart, Bottom, new Vector2(0f, StartY), new Vector2(SoloStartWidth, StartHeight), 96f, UiPalette.Ink);
            GameObject continueLabel = SceneKit.CopyLabel(start, "ContinueLabel", MakjaStrings.TitleContinue, 96f);
            var small = new Vector2(430f, CardBuilder.MinTouch);
            Button settings = SceneKit.CreateButton(
                menu, "SettingsButton", MakjaStrings.SettingsTitle, CardBuilder.Secondary, SoundId.UiTap, Bottom, new Vector2(0f, RowY), small, CardBuilder.BodyFont, UiPalette.Ink);
            Button daily = SceneKit.CreateButton(
                menu, "DailyButton", MakjaStrings.DailyTitle, CardBuilder.Secondary, SoundId.UiTap, Bottom, new Vector2(-AsideX, RowY), small, CardBuilder.BodyFont, UiPalette.Ink);
            Button free = SceneKit.CreateButton(
                menu, "FreeButton", MakjaStrings.FreeTitle, CardBuilder.Secondary, SoundId.UiTap, Bottom, new Vector2(AsideX, RowY), small, CardBuilder.BodyFont, UiPalette.Ink);
            Button stickers = SceneKit.CreateButton(
                menu, "StickersButton", MakjaStrings.StickersTitle, CardBuilder.Secondary, SoundId.UiTap, Bottom, new Vector2(-AsideX, LastRowY), small, CardBuilder.BodyFont, UiPalette.Ink);
            Image today = SceneKit.CreateImage(daily.transform, "TodayStamp", "SPR_Stamp_Won", Middle, new Vector2(176f, 44f), new Vector2(92f, 92f));
            Button maps = SceneKit.CreateButton(
                menu, "MapPickerButton", MakjaStrings.TitleMaps, CardBuilder.Secondary, SoundId.UiTap, Bottom, new Vector2(0f, MapPickerY), new Vector2(380f, CardBuilder.MinTouch), CardBuilder.SmallFont, UiPalette.SoftInk);

            // 헛친 뒤의 굳음을 견주는 시험용 전환. 로고도 고양이의 얼굴도 메뉴의 단추들도 가리지 않게 시작 단추의 왼쪽 위에 작게 둔다.
            Button whiff = SceneKit.CreateButton(
                menu, "WhiffButton", MakjaStrings.TitleWhiffLong, CardBuilder.Secondary, SoundId.UiTap, Bottom, WhiffPlace, WhiffSize, CardBuilder.SmallFont, UiPalette.SoftInk);
            GameObject whiffShort = SceneKit.CopyLabel(whiff, "ShortLabel", MakjaStrings.TitleWhiffShort, CardBuilder.SmallFont);

            // 친구와 온라인의 문. 방 서비스가 있을 때만 보인다 (TitleMenu): 시작 단추의 곁에 같은 높이로 선다. 두 고양이가 마주 보고 글은 그 밑에 온다.
            Button online = SceneKit.CreateButton(
                menu, "OnlineButton", MakjaStrings.TitleOnline, CardBuilder.Secondary, SoundId.UiTap, Bottom, new Vector2(OnlineX, StartY), new Vector2(OnlineWidth, StartHeight), OnlineFont,
                UiPalette.Ink);
            var onlineLabel = (RectTransform)online.transform.Find("Label");
            onlineLabel.anchorMax = new Vector2(1f, 0f);
            onlineLabel.offsetMin = OnlineLabelMin;
            onlineLabel.offsetMax = OnlineLabelMax;
            Image me = CardBuilder.Portrait(online.transform, BalanceReport.Hero, CatPose.Stand, new Vector2(-OnlineFaceX, OnlineFaceY), OnlineFaceSize, 0.1f);
            AddHeroFace(me, CatPose.Stand);
            Image friend = CardBuilder.Portrait(online.transform, BalanceReport.Nabi, CatPose.Stand, new Vector2(OnlineFaceX, OnlineFaceY), OnlineFaceSize, 0.6f);
            friend.raycastTarget = false;
            me.raycastTarget = false;

            // 저장을 읽을 때 생긴 일 (SaveLoadProblem 의 번호 − 1)
            Image notice = HudBuilder.Strip(menu, "SaveNotice", HudBuilder.Top, new Vector2(0f, -70f), new Vector2(1020f, 84f));
            string[] keys = { MakjaStrings.SaveUsedBackup, MakjaStrings.SaveDamaged, MakjaStrings.SaveNewer };
            Object[] lines = System.Array.ConvertAll(
                keys, key => (Object)NoticeLine(notice, key));

            GameObject saveFailed = NoticeLine(notice, MakjaStrings.SaveFailed);
            GameObject mapMissing = NoticeLine(notice, MakjaStrings.MapMissing);

            KeyMenu keyMenu = SceneKit.AddKeyMenu(menu, start, null, start, online, daily, free, stickers, settings, maps);
            SceneKit.Fit(canvas, koreanLogo, englishLogo, cats, start, daily, free, stickers, settings, maps, whiff, online, notice);
            var component = menu.gameObject.AddComponent<TitleMenu>();
            var buttons = new SerializedObject(component);
            SceneKit.SetObject(buttons, "_fitter", canvas.GetComponent<SafeAreaFitter>());
            SceneKit.SetObject(buttons, "_keys", keyMenu);
            SceneKit.SetObject(buttons, "_league", MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.League));
            SceneKit.SetObject(buttons, "_startButton", start);
            SceneKit.SetObject(buttons, "_settingsButton", settings);
            SceneKit.SetObject(buttons, "_stickersButton", stickers);
            SceneKit.SetObject(buttons, "_dailyButton", daily);
            SceneKit.SetObject(buttons, "_freeButton", free);
            SceneKit.SetObject(buttons, "_mapPickerButton", maps);
            SceneKit.SetObject(buttons, "_whiffButton", whiff);
            SceneKit.SetObject(buttons, "_onlineButton", online);
            SceneKit.SetObject(buttons, "_whiffLongLabel", whiff.transform.Find("Label").gameObject);
            SceneKit.SetObject(buttons, "_whiffShortLabel", whiffShort);
            SceneKit.SetObject(buttons, "_startLabel", start.transform.Find("Label").gameObject);
            SceneKit.SetObject(buttons, "_continueLabel", continueLabel);
            SceneKit.SetObject(buttons, "_todayStamp", today.gameObject);
            SceneKit.SetObject(buttons, "_crown", crown.gameObject);
            SceneKit.SetObjects(buttons, "_trophies", trophies);
            SceneKit.Find(buttons, "_asideX").floatValue = AsideX;
            SceneKit.Find(buttons, "_upperY").floatValue = RowY;
            SceneKit.Find(buttons, "_lowerY").floatValue = LastRowY;
            SceneKit.Find(buttons, "_soloStartWidth").floatValue = SoloStartWidth;
            SceneKit.Find(buttons, "_pairStartWidth").floatValue = PairStartWidth;
            SceneKit.Find(buttons, "_pairStartX").floatValue = PairStartX;
            buttons.ApplyModifiedPropertiesWithoutUndo();

            // 무엇을 보일지 정해진 뒤에 TitleScreen 이 켠다
            menu.gameObject.SetActive(false);

            SceneKit.SetObject(screen, "_menu", component);
            SceneKit.SetObject(screen, "_koreanLogo", koreanLogo.gameObject);
            SceneKit.SetObject(screen, "_englishLogo", englishLogo.gameObject);
            SceneKit.SetObject(screen, "_notice", notice.gameObject);
            SceneKit.SetObjects(screen, "_noticeLines", lines);
            SceneKit.SetObject(screen, "_saveFailedLine", saveFailed);
            SceneKit.SetObject(screen, "_mapMissingLine", mapMissing);
        }

        private static Image AddLogo(Transform menu, string name, string spriteName, float width)
        {
            Sprite sprite = MakjaViewBuilder.LoadSprite("Logo", spriteName);
            Image logo = SceneKit.CreateImage(menu, name, sprite, NameAnchor, Vector2.zero, new Vector2(width, width * sprite.rect.height / sprite.rect.width));
            logo.gameObject.AddComponent<PopIn>();
            return logo;
        }

        private static GameObject NoticeLine(Image notice, string key)
        {
            return CardBuilder.Label(notice.transform, key, key, Vector2.zero, new Vector2(960f, 60f), 40f, Color.white).gameObject;
        }

        private static FurPage BuildFur()
        {
            RectTransform canvas = SceneKit.CreateCanvas(FurCanvasName, PageOrder, true);
            Image card = CardBuilder.Card(canvas, Vector2.zero, new Vector2(1000f, 1080f));
            Transform root = card.transform;
            CardBuilder.Label(root, "Title", MakjaStrings.FurTitle, new Vector2(0f, 420f), new Vector2(860f, 120f), CardBuilder.TitleFont * 0.85f, UiPalette.Ink);

            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            var buttons = new Button[furs.Count];
            var plates = new Object[furs.Count];
            for (int i = 0; i < furs.Count; i++)
            {
                string id = furs.GetId(i);
                Image plate = SceneKit.CreateImage(
                    root, "Fur_" + id, CardBuilder.InnerPanel, Middle, new Vector2((i - (furs.Count - 1) * 0.5f) * 308f, 80f), new Vector2(284f, 450f));
                buttons[i] = SceneKit.AddPlainButton(plate, SoundId.UiTap);
                plates[i] = plate;
                Image cat = CardBuilder.Portrait(plate.transform, BalanceReport.Hero, CatPose.Stand, new Vector2(0f, 42f), 350f, i * 0.3f);
                cat.sprite = furs.GetLook(id).Poses.GetSprite(CatPose.Stand);
                CardBuilder.Label(plate.transform, "Name", MakjaStrings.FurPrefix + id, new Vector2(0f, -166f), new Vector2(272f, 70f), 48f, UiPalette.Ink, 38f);
            }

            CardBuilder.Label(root, "Note", MakjaStrings.FurNote, new Vector2(0f, -212f), new Vector2(860f, 64f), CardBuilder.SmallFont, UiPalette.SoftInk);
            Button confirm = SceneKit.CreateButton(
                root, "ConfirmButton", MakjaStrings.FurPick, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, -370f), new Vector2(640f, 176f), CardBuilder.ButtonFont, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<FurPage>();
            var page = new SerializedObject(component);
            SceneKit.SetObject(page, "_furs", furs);
            SceneKit.SetObjects(page, "_buttons", buttons);
            SceneKit.SetObjects(page, "_plates", plates);
            SceneKit.SetObject(page, "_confirmButton", confirm);
            SceneKit.SetObject(page, "_voice", MakjaDataBuilder.LoadRequired<CatVoice>(CatVoiceBuilder.VoicePath(BalanceReport.Hero)));
            SceneKit.Find(page, "_pickedColor").colorValue = UiPalette.Gold;
            page.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(canvas, confirm, null, buttons[0], buttons[1], buttons[2], confirm);

            // 털을 고르는 자리의 장난감: 카드 위에 털실 바구니와 장난감 쥐
            RectTransform topper = CardBuilder.Topper(canvas, card, 150f);
            CardBuilder.Decor(topper, "Living", "SPR_Living_YarnBasket", -300f, SitDrop, 1.4f);
            CardBuilder.Decor(topper, "Living", "SPR_Living_ToyMouse", 290f, SitDrop, 1.3f);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        // 골목대장배와 매운맛 리그의 표. 줄의 넷째 칸은 대회면 얻을 소품이고, 리그면 비우고 맵 대신 변형 규칙을 적는다.
        private static BracketPage BuildBracket(string canvasName, string cupPath, string titleKey, string championKey, string otherKey, bool isSpicy)
        {
            RectTransform canvas = SceneKit.CreateCanvas(canvasName, PageOrder, true);
            Image card = CardBuilder.Card(canvas, Vector2.zero, new Vector2(1000f, 1700f));
            Transform root = card.transform;

            // 매운맛의 표는 붉은 기운으로 대회의 표와 갈린다: 제목의 판과 이야기 상자, 카드 위의 고추 화분
            Color32 tone = isSpicy ? UiPalette.EnemyFill : UiPalette.Charging;
            if (isSpicy) SceneKit.CreateImage(root, "TitlePlate", CardBuilder.InnerPanel, Middle, new Vector2(0f, 742f), new Vector2(600f, 104f)).color = tone;
            CardBuilder.Label(root, "Title", titleKey, new Vector2(0f, 745f), new Vector2(isSpicy ? 540f : 820f, isSpicy ? 96f : 120f), CardBuilder.TitleFont * 0.9f, UiPalette.Ink);

            var cup = MakjaDataBuilder.LoadRequired<CupAsset>(cupPath);
            var rows = new BracketRow[cup.RoundCount];
            var stories = new Object[cup.RoundCount];

            // 이야기는 밝은 말풍선에 진한 글자로 (탁한 띠에 흰 글자는 이 카드에서 혼자 죽은 색이었다)
            Image storyPlate = SceneKit.CreateImage(root, "Story", CardBuilder.InnerPanel, Middle, new Vector2(0f, -262f), new Vector2(900f, 190f));
            storyPlate.color = tone;
            for (int i = 0; i < rows.Length; i++)
            {
                CupRoundAsset round = cup.GetRound(i);
                rows[i] = Row(root, round, 570f - i * 206f);
                RectTransform story = SceneKit.CreateRect(storyPlate.transform, "Story_" + round.RoundName, Middle, Vector2.zero, Vector2.zero);
                string key = MakjaStrings.StoryPrefix + round.RoundName;
                CardBuilder.Label(story, "Line1", key + ".1", new Vector2(0f, 36f), new Vector2(840f, 62f), 46f, UiPalette.Ink);
                CardBuilder.Label(story, "Line2", key + ".2", new Vector2(0f, -34f), new Vector2(840f, 62f), 46f, UiPalette.Ink);
                stories[i] = story.gameObject;
            }

            var big = new Vector2(430f, 176f);
            Button gentle = SceneKit.CreateButton(
                root, "GentleButton", MakjaStrings.CupGentle, CardBuilder.Secondary, SoundId.UiStart, Middle, new Vector2(-AsideX, -470f), big, 60f, UiPalette.Ink);
            Button start = SceneKit.CreateButton(
                root, "StartButton", MakjaStrings.CupStart, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, -470f), big, 76f, UiPalette.Ink);
            Button back = SceneKit.CreateButton(
                root, "BackButton", MakjaStrings.CupBack, CardBuilder.Secondary, SoundId.UiBack, Middle, new Vector2(0f, BracketBackY), new Vector2(360f, CardBuilder.MinTouch), CardBuilder.BodyFont, UiPalette.Ink);
            Button other = SceneKit.CreateButton(
                root, "OtherButton", otherKey, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(AsideX, BracketBackY), new Vector2(430f, CardBuilder.MinTouch), CardBuilder.BodyFont, UiPalette.Ink);

            // 우승한 뒤: 카드의 위 가장자리에 걸린 딱지
            Image champion = SceneKit.CreateImage(root, "Champion", CardBuilder.InnerPanel, Middle, new Vector2(0f, 846f), new Vector2(330f, 96f));
            champion.color = UiPalette.Gold;
            CardBuilder.Label(champion.transform, "Label", championKey, Vector2.zero, new Vector2(290f, 76f), 58f, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<BracketPage>();
            var page = new SerializedObject(component);
            SceneKit.SetObject(page, "_cup", cup);
            SceneKit.SetObjects(page, "_rows", rows);
            SceneKit.SetObjects(page, "_stories", stories);
            SceneKit.SetObject(page, "_startButton", start);
            SceneKit.SetObject(page, "_gentleButton", gentle);
            SceneKit.SetObject(page, "_backButton", back);
            SceneKit.SetObject(page, "_otherButton", other);
            SceneKit.SetObject(page, "_champion", champion.gameObject);
            SceneKit.Find(page, "_asideX").floatValue = AsideX;
            page.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(canvas, start, back, rows[0].Button, rows[1].Button, rows[2].Button, rows[3].Button, gentle, start, back, other);

            // 키가 큰 화면의 빈 위아래: 대회는 결승선의 깃발 줄, 리그는 고추 화분, 발치에는 참새와 발자국
            RectTransform topper = CardBuilder.Topper(canvas, card, 198f);
            if (isSpicy)
            {
                CardBuilder.Decor(topper, "Rooftop", "SPR_Rooftop_PepperPot", -PepperX, SitDrop, PepperScale);
                CardBuilder.Decor(topper, "Rooftop", "SPR_Rooftop_PepperPot", PepperX, SitDrop, PepperScale);
            }
            else
            {
                CardBuilder.Decor(topper, "Common", "SPR_FinishArch_Banner", 0f, BannerLift, BannerScale);
            }

            RectTransform footer = CardBuilder.Footer(canvas, card, 170f);
            CardBuilder.Sparrows(footer, -FootX - 100f, FootGap);
            CardBuilder.Decor(footer, "Alley", "SPR_AlleyDecal_PawPrints", FootX, FootGap, PawScale);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        // 판 하나: 이름과 맵, 상대의 얼굴 둘(왼쪽이 달리는 쪽), 이기면 얻는 소품, 이긴 도장
        private static BracketRow Row(Transform root, CupRoundAsset round, float y)
        {
            Image plate = SceneKit.CreateImage(root, "Round_" + round.RoundName, CardBuilder.InnerPanel, Middle, new Vector2(0f, y), new Vector2(900f, 190f));
            Button button = SceneKit.AddPlainButton(plate, SoundId.UiTap);
            RectTransform body = SceneKit.CreateRect(plate.transform, "Body", Middle, Vector2.zero, Vector2.zero);
            // 규칙의 이름은 맵보다 길다. 소품이 없는 리그의 줄은 얼굴을 오른쪽으로 보내고 그 자리를 글자에 준다.
            bool hasMutator = round.Mutator != null;
            float nameX = hasMutator ? -240f : -284f;
            CardBuilder.Label(body, "Name", MakjaStrings.RoundPrefix + round.RoundName, new Vector2(nameX, 32f), new Vector2(280f, 80f), 60f, UiPalette.Ink);
            string mapKey = hasMutator ? MakjaStrings.MutatorPrefix + round.Mutator.MutatorName : MakjaStrings.MapPrefix + round.Course.Map;
            float facesX = hasMutator ? 100f : 0f;
            CardBuilder.Label(body, "Map", mapKey, new Vector2(nameX, -42f), new Vector2(hasMutator ? 380f : 310f, 56f), 42f, UiPalette.SoftInk, 34f);
            CardBuilder.Portrait(body, round.EnemyRunner.PersonaName, CatPose.Stand, new Vector2(facesX - 55f, 2f), 168f, 0f);
            CardBuilder.Portrait(body, round.EnemyMate.PersonaName, CatPose.Stand, new Vector2(facesX + 85f, -4f), 150f, 0.4f);
            if (round.Reward != ItemKind.None) SceneKit.CreateImage(body, "Reward", HudBuilder.ItemIconName(round.Reward), Middle, new Vector2(224f, 0f), new Vector2(104f, 104f));

            Image won = SceneKit.CreateImage(plate.transform, "Won", "SPR_Stamp_Won", Middle, new Vector2(360f, 0f), new Vector2(136f, 136f));
            Image gentle = SceneKit.CreateImage(plate.transform, "Gentle", "SPR_Icon_Gentle", Middle, new Vector2(410f, -48f), new Vector2(60f, 80f));
            Image padlock = SceneKit.CreateImage(plate.transform, "Lock", "SPR_Icon_Lock", Middle, new Vector2(360f, 0f), new Vector2(96f, 96f));

            var component = plate.gameObject.AddComponent<BracketRow>();
            var row = new SerializedObject(component);
            SceneKit.SetObject(row, "_button", button);
            SceneKit.SetObject(row, "_plate", plate);
            SceneKit.SetObject(row, "_body", HudBuilder.Group(body));
            SceneKit.SetObject(row, "_won", won.gameObject);
            SceneKit.SetObject(row, "_gentle", gentle.gameObject);
            SceneKit.SetObject(row, "_lock", padlock.gameObject);
            SceneKit.Find(row, "_pickedColor").colorValue = UiPalette.Gold;
            row.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        internal static void AddHeroFace(Image portrait, CatPose pose)
        {
            var face = new SerializedObject(portrait.gameObject.AddComponent<HeroFace>());
            SceneKit.SetObject(face, "_furs", MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs));
            SceneKit.Find(face, "_pose").intValue = (int)pose;
            face.ApplyModifiedPropertiesWithoutUndo();
        }

        // 머리 위의 왕관. 얼굴의 자리는 cats 패키지의 자세 모음이 안다.
        private static Image AddCrown(Image hero)
        {
            Rect face = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(BalanceReport.Hero)).Look.Poses.Face;
            float size = hero.rectTransform.sizeDelta.x;
            Image crown = SceneKit.CreateImage(
                hero.transform, "Crown", "SPR_Icon_Crown", new Vector2(face.center.x, face.yMax), new Vector2(0f, -size * 0.02f), new Vector2(150f, 110f));
            crown.transform.localRotation = Quaternion.Euler(0f, 0f, CrownTilt);
            return crown;
        }

        /// <summary>주인공의 어깨 뒤에 생선 깃발을 세운다.</summary>
        internal static void AddFlag(Image hero, Vector2 size)
        {
            Image flag = SceneKit.CreateImage(hero.transform, "Flag", MakjaViewBuilder.LoadSprite("Props", "SPR_FishFlag_A"), new Vector2(0.47f, 0.57f), Vector2.zero, size);
            flag.rectTransform.pivot = new Vector2(0.12f, 0f);
            flag.rectTransform.anchoredPosition = Vector2.zero;
            flag.transform.SetAsFirstSibling();
        }

        // 골목의 담과 바닥. 세이프에어리어와 상관없이 화면 끝까지 깐다.
        private static Object[] BuildBackdrop(Transform canvas)
        {
            RectTransform backdrop = SceneKit.CreateRect(canvas, BackdropName, Vector2.zero, Vector2.zero, Vector2.zero);
            backdrop.anchorMax = Vector2.one;
            Image ground = SceneKit.CreateImage(backdrop, BackdropName, MakjaViewBuilder.LoadSprite("Alley", "SPR_AlleyGround_A"), Vector2.zero, Vector2.zero, Vector2.zero);
            ground.rectTransform.anchorMax = new Vector2(1f, HorizonY);
            ground.type = Image.Type.Tiled;
            Image wall = SceneKit.CreateImage(
                backdrop, BackdropName, MakjaViewBuilder.LoadSprite("Alley", "SPR_AlleyChoke_Wall"), new Vector2(0f, HorizonY), Vector2.zero, new Vector2(WallOverhang, WallHeight));
            wall.rectTransform.anchorMax = new Vector2(1f, HorizonY);
            wall.rectTransform.pivot = new Vector2(0.5f, 0.1f);
            wall.rectTransform.anchoredPosition = Vector2.zero;
            wall.type = Image.Type.Tiled;

            // 담의 높이에 그림의 높이를 맞춰 벽돌이 세로로 되풀이되지 않게 한다
            wall.pixelsPerUnitMultiplier = wall.sprite.rect.height / WallHeight;
            Prop(backdrop, BackdropName, "Alley", "SPR_Alley_FlowerPot_B", 0.075f, 1.5f);
            Prop(backdrop, BackdropName, "Alley", "SPR_Alley_TrashCan", 0.92f, 1.5f);

            // 매운맛 리그에서 이긴 판의 소품. TitleMenu 가 이긴 기록을 보고 켠다. 켜질 때 통 튀어 새로 놓인 것이 눈에 든다.
            var league = MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.League);
            if (league.RoundCount != Trophies.Length) throw new System.InvalidOperationException("리그의 판과 담 밑의 소품의 수가 다르다");
            var trophies = new Object[Trophies.Length];
            for (int i = 0; i < trophies.Length; i++)
            {
                Image trophy = Prop(backdrop, TrophyPrefix + league.GetRound(i).RoundName, Trophies[i].Group, Trophies[i].Sprite, Trophies[i].X, Trophies[i].Scale);
                trophy.gameObject.AddComponent<PopIn>();
                trophy.gameObject.SetActive(false);
                trophies[i] = trophy.gameObject;
            }

            return trophies;
        }

        private static Image Prop(Transform backdrop, string name, string group, string sprite, float x, float scale)
        {
            Sprite picture = MakjaViewBuilder.LoadSprite(group, sprite);
            Image prop = SceneKit.CreateImage(backdrop, name, picture, new Vector2(x, HorizonY), Vector2.zero, picture.rect.size * scale);
            prop.rectTransform.pivot = new Vector2(0.5f, 0.1f);
            prop.rectTransform.anchoredPosition = new Vector2(0f, -PropDrop);
            return prop;
        }

        /// <summary>그림자가 깔린 고양이 하나.</summary>
        internal static Image TitleCat(Transform parent, string cat, float x, float y, float size, float phase, CatPose pose = CatPose.Stand)
        {
            Image shadow = SceneKit.CreateImage(
                parent, "Shadow_" + cat, MakjaViewBuilder.LoadSprite("Fx", "SPR_Shadow_Cat"), Middle, new Vector2(x, y - size * 0.42f), new Vector2(size * 0.62f, size * 0.2f));
            shadow.transform.SetAsFirstSibling();
            return CardBuilder.Portrait(parent, cat, pose, new Vector2(x, y), size, phase);
        }
    }
}
