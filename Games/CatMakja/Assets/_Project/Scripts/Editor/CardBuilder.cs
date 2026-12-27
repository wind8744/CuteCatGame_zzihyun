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
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 판을 덮는 창들을 만든다: 대진과 공수 교대 카드(`UI_Cards`), 결과 카드(`UI_Result`), 소품을 얻는 카드(`UI_Reward`), 일시정지 창(`UI_Pause`).
    /// 어두운 바탕(Dim)만 화면 전체를 덮고, 카드는 세이프에어리어의 가운데에 선다. 길이는 기준 1080×1920 의 단위다.
    /// </summary>
    internal static class CardBuilder
    {
        internal const string CardsCanvasName = "UI_Cards";
        internal const string ResultCanvasName = "UI_Result";
        internal const string PauseCanvasName = "UI_Pause";
        internal const string RewardCanvasName = "UI_Reward";
        internal const string ContentName = "Content";
        internal const string DimName = "Dim";

        private const int CardsOrder = 10;
        private const int ResultOrder = 15;
        private const int RewardOrder = 17;
        private const int PauseOrder = 20;
        private const float DimAlpha = 0.72f;
        private const float BadgeTilt = 8f;

        // 스티커의 작은 그림: 큰 그림의 크기에 견준 자리와 크기
        private const float StickerBadgeAside = 0.42f;
        private const float StickerBadgeDrop = 0.26f;
        private const float StickerBadgeSize = 0.46f;
        internal const float TitleFont = 104f;
        internal const float BodyFont = 54f;
        internal const float SmallFont = 44f;
        internal const float ButtonFont = 66f;
        internal const string Panel = "SPR_Panel_Main";
        internal const string InnerPanel = "SPR_Panel_Inner";
        internal const string Primary = "SPR_WideButton_Primary";
        internal const string Secondary = "SPR_WideButton_Secondary";
        private const float MinFont = 40f;
        private const string TrayName = "ItemTray";

        /// <summary>누르는 것의 가장 작은 변: 가장 좁은 기기(640×1136, 캔버스 1 단위 = 0.296 pt)에서 44 pt 다.</summary>
        internal const float MinTouch = 150f;

        // 카드 밖 장식의 참새: 그림(64)의 배율과 둘 사이
        private const float SparrowScale = 1.5f;
        private const float SparrowGap = 112f;
        private const string FxGroup = "Fx";
        private const float ResultHeight = 1230f;
        private const float NewsAsideX = 235f;

        // 카드의 아래에 매달리는 결과의 한마디 (온라인): 카드의 아랫변에서 내려온 만큼과 크기
        private const float HungNoteDrop = 70f;
        private static readonly Vector2 HungNoteSize = new Vector2(860f, 92f);

        // 카드가 뜬 뒤 차례로 들어오는 것들 (초). 도장은 크게 왔다가 쿵 내려앉는다.
        private const float SlideFrom = 620f;
        private const float SlideDelay = 0.1f;
        private const float VersusDelay = 0.34f;
        private const float BadgeDelay = 0.2f;
        private const float RecordDelay = 0.34f;
        private const float StampFrom = 2.4f;

        // 결과 카드의 작은 단추 둘이 나란히 설 때의 자리
        private const float AsideX = 215f;

        // 결과 카드는 가운데보다 조금 위다: 아래 단추가 밀치던 엄지의 자리와 겹치지 않는다 (LayoutTests)
        private static readonly Vector2 ResultOffset = new Vector2(0f, 130f);

        // 결과 카드의 아래쪽: 차이, 중계 한 줄(두 줄까지), 큰 단추와 소품 칩, 작은 단추 둘
        private const float ResultLineY = -236f;
        private const float ResultRematchY = -372f;
        private const float ResultSmallY = -533f;
        private static readonly Vector2 ResultRematchSize = new Vector2(700f, 156f);
        private static readonly Vector2 ResultChipSize = new Vector2(162f, 156f);
        private static readonly Vector2 ResultQuoteSize = new Vector2(860f, 104f);

        // 접힌 경기의 창: 단추가 하나일 때의 키와, "다시 하기" 가 그 위에 설 때 더 크는 만큼 (단추의 키 164 와 틈 36)
        private const float FoldHeight = 700f;
        private const float FoldRetryRise = 200f;
        private const float FoldLeaveY = -196f;

        // 대진 카드에서 이 판에 달리는 사람의 얼굴 옆에 서는 깃발. 팀의 이름 ("우리", "상대") 의 글자 아래에 선다:
        // 안쪽 사람의 깃발은 팀의 이름 바로 밑에 온다 (S7c 의 배치 단언이 지킨다).
        private const float RunMarkX = 64f;
        private const float RunMarkY = 82f;
        private static readonly Vector2 RunMarkSize = new Vector2(64f, 78f);
        private const float ResultQuoteFont = 42f;
        internal static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        public static void BuildCards(Button skipArea)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CardsCanvasName, CardsOrder, true);
            RectTransform lineup = Screen(canvas, "Lineup");
            Image lineupCard = BuildLineup(canvas, lineup);
            RectTransform swap = Screen(canvas, "Swap");
            Image swapCard = BuildSwap(swap, out GameObject run, out GameObject block, out GameObject rest, out ScoreLabel record, out LocalizeStringEvent deadline);

            RectTransform hint = SceneKit.CreateRect(canvas, "SkipHint", Middle, new Vector2(0f, -526f), new Vector2(780f, 56f));
            SceneKit.AddLabel(hint, MakjaStrings.CardSkip, SmallFont, SmallFont * 0.9f, UiPalette.SoftInk);
            CanvasGroup hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hintGroup.blocksRaycasts = false;

            var cards = new SerializedObject(canvas.gameObject.AddComponent<MatchCards>());
            SceneKit.SetObject(cards, "_lineup", lineup.gameObject);
            SceneKit.SetObject(cards, "_swap", swap.gameObject);
            SceneKit.SetObject(cards, "_swapRun", run);
            SceneKit.SetObject(cards, "_swapBlock", block);
            SceneKit.SetObject(cards, "_swapRest", rest);
            SceneKit.SetObject(cards, "_record", record);
            SceneKit.SetObjects(cards, "_faces", Faces(swap));
            SceneKit.SetObject(cards, "_runRole", run.transform.Find("Role").gameObject);
            SceneKit.SetObject(cards, "_deadline", deadline);
            SceneKit.SetObject(cards, "_skipArea", skipArea);
            SceneKit.SetObject(cards, "_skipHint", hintGroup);
            cards.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.Fit(canvas, lineupCard, swapCard, hint);
            lineup.gameObject.SetActive(false);
            swap.gameObject.SetActive(false);
            skipArea.gameObject.SetActive(false);
        }

        public static void BuildResult()
        {
            RectTransform canvas = SceneKit.CreateCanvas(ResultCanvasName, ResultOrder, true);
            RectTransform content = Screen(canvas, ContentName);
            content.GetComponentInChildren<Image>().raycastTarget = true;

            // 판은 따로 깐다: 단추가 한 줄뿐이면 아래를 접는다 (ResultPanel)
            RectTransform card = SceneKit.CreateRect(content, "Card", Middle, ResultOffset, new Vector2(920f, ResultHeight));
            card.gameObject.AddComponent<PopIn>();
            Image skin = SceneKit.CreateImage(card, "Skin", Panel, Vector2.zero, Vector2.zero, Vector2.zero);
            skin.rectTransform.anchorMax = Vector2.one;
            GameObject win = Outcome(card.transform, "Win", MakjaStrings.ResultWin, MakjaStrings.ResultWinNote, CatPose.Happy);
            GameObject loseClose = Outcome(card.transform, "LoseClose", MakjaStrings.ResultLose, MakjaStrings.ResultLoseNote, CatPose.Sad);
            GameObject lose = Outcome(card.transform, "Lose", MakjaStrings.ResultLoseMid, MakjaStrings.ResultLoseMidNote, CatPose.Sad);
            GameObject loseFar = Outcome(card.transform, "LoseFar", MakjaStrings.ResultLoseFar, MakjaStrings.ResultLoseFarNote, CatPose.Stand);
            RecordLane ours = BuildLane(card.transform, "Ours", MakjaStrings.HudUs, 92f, UiPalette.AllyFill, BalanceReport.Hero, LineupRole.Hero);
            RecordLane theirs = BuildLane(card.transform, "Theirs", MakjaStrings.HudThem, -46f, UiPalette.EnemyFill, BalanceReport.Nabi, LineupRole.EnemyRunner);
            TextMeshProUGUI difference = Label(card.transform, "Difference", MakjaStrings.ResultClose, new Vector2(0f, -146f), new Vector2(820f, 76f), BodyFont, UiPalette.Ink);

            RectTransform buttons = SceneKit.CreateRect(card.transform, "Buttons", Middle, Vector2.zero, Vector2.zero);
            Button rematch = SceneKit.CreateButton(
                buttons, "RematchButton", MakjaStrings.ResultRematch, Primary, SoundId.UiStart, Middle, new Vector2(0f, ResultRematchY), ResultRematchSize, ButtonFont, UiPalette.Ink);
            Button swap = BuildItemChip(buttons, (RectTransform)rematch.transform);

            // 순한 맛과 나가기는 나란히 설 수 있는 크기다 (비켜서는 것은 ResultPanel)
            var small = new Vector2(400f, MinTouch);
            Button gentle = SceneKit.CreateButton(
                buttons, "GentleButton", MakjaStrings.ResultGentle, Secondary, SoundId.UiStart, Middle, new Vector2(-AsideX, ResultSmallY), small, BodyFont, UiPalette.Ink);
            Button title = SceneKit.CreateButton(
                buttons, "TitleButton", MakjaStrings.ResultToTitle, Secondary, SoundId.UiBack, Middle, new Vector2(0f, ResultSmallY), small, BodyFont, UiPalette.Ink);

            // 방의 시리즈가 끝난 결과 (M2 S7b) 에는 승수가 금빛 판 위에 선다: 한 판이 끝난 것과 한눈에 갈린다
            Image seriesOver = SceneKit.CreateImage(card.transform, "SeriesOver", InnerPanel, Middle, new Vector2(0f, ResultLineY), new Vector2(860f, 88f));
            seriesOver.color = UiPalette.Gold;
            seriesOver.gameObject.SetActive(false);
            TextMeshProUGUI series = Label(
                card.transform, "Series", MakjaStrings.CardSeries, new Vector2(0f, ResultLineY), new Vector2(820f, 66f), BodyFont * 0.9f, UiPalette.Ink);

            // 이 경기의 큰 장면을 말한 중계 한 줄. 글은 MatchCommentary 가 써서 글꼴만 언어를 따른다. 줄은 그쪽에서 이미 나눠 온다.
            RectTransform quoteRect = SceneKit.CreateRect(card.transform, "Quote", Middle, new Vector2(0f, ResultLineY), ResultQuoteSize);
            TextMeshProUGUI quote = SceneKit.AddWrittenText(quoteRect, ResultQuoteFont, MinFont, UiPalette.SoftInk);
            quote.textWrappingMode = TextWrappingModes.Normal;

            var panel = new SerializedObject(canvas.gameObject.AddComponent<ResultPanel>());
            SceneKit.SetObject(panel, "_content", content.gameObject);
            SceneKit.SetObject(panel, "_win", win);
            SceneKit.SetObject(panel, "_loseClose", loseClose);
            SceneKit.SetObject(panel, "_lose", lose);
            SceneKit.SetObject(panel, "_loseFar", loseFar);
            SceneKit.SetObject(panel, "_race", BuildRace(canvas, content, ours, theirs));
            SceneKit.SetObject(panel, "_difference", difference.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(panel, "_buttons", buttons.gameObject.AddComponent<CanvasGroup>());
            SceneKit.SetObject(panel, "_rematchButton", rematch);
            SceneKit.SetObject(panel, "_titleButton", title);
            SceneKit.SetObject(panel, "_gentleButton", gentle);
            SceneKit.SetObjects(panel, "_faces", Faces(content));
            SceneKit.SetObjects(panel, "_notes", System.Array.ConvertAll(new[] { win, loseClose, lose, loseFar }, side => (Object)side.transform.Find("Note").gameObject));
            SceneKit.SetObject(panel, "_quote", quote);
            SceneKit.SetObject(panel, "_series", series.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(panel, "_seriesOverPlate", seriesOver.gameObject);
            SceneKit.SetKeys(
                panel, ("_seriesKey", MakjaStrings.CardSeries), ("_roomSeriesKey", MakjaStrings.OnlineSeriesAfter), ("_seriesWonKey", MakjaStrings.OnlineSeriesWon),
                ("_seriesLostKey", MakjaStrings.OnlineSeriesLost), ("_friendNextKey", MakjaStrings.ResultNextFriend),
                ("_friendRetryKey", MakjaStrings.ResultRetryFriend));
            SceneKit.SetObject(panel, "_rematchLabel", rematch.GetComponentInChildren<LocalizeStringEvent>());

            // ResultNext 의 순서. 온라인 경기의 큰 단추는 하는 일 그대로다: 나가기, 방으로, 한 판 더, 시리즈의 다음 판, 세지 않은 판을 다시.
            SceneKit.SetStrings(panel, "_nextKeys", new[]
            {
                MakjaStrings.ResultRematch, MakjaStrings.ResultNextGame, MakjaStrings.ResultNext, MakjaStrings.ResultEnding, MakjaStrings.PauseLeave,
                MakjaStrings.ResultToRoom, MakjaStrings.ResultAgainOnline, MakjaStrings.ResultNextOnline, MakjaStrings.ResultRematch,
            });

            // 방에서 한 경기 (M2 S6b): 작은 단추 둘이 방으로 (나가기 단추가 글을 바꾼다) 와 나가기다. 순한 맛의 자리에 선다 (둘이 함께 뜨지 않는다).
            Button quit = SceneKit.CreateButton(
                buttons, "QuitButton", MakjaStrings.PauseLeave, Secondary, SoundId.UiBack, Middle, new Vector2(-AsideX, ResultSmallY), small, BodyFont, UiPalette.Ink);
            quit.gameObject.SetActive(false);
            SceneKit.SetObject(panel, "_quitButton", quit);
            SceneKit.SetKeys(
                panel, ("_toRoomKey", MakjaStrings.ResultToRoom), ("_waitingKey", MakjaStrings.ResultAgainWaiting), ("_friendWaitingKey", MakjaStrings.ResultAgainFriend));

            // 온라인 경기의 결과에 붙는 한마디. 그때는 작은 단추가 없어 그 자리에 선다.
            string[] noteKeys = MakjaStrings.ResultNoteKeys();
            TextMeshProUGUI note = Label(
                buttons, "OnlineNote", noteKeys[noteKeys.Length - 1], new Vector2(0f, ResultSmallY), new Vector2(820f, 76f), BodyFont * 0.9f, UiPalette.SoftInk);
            note.gameObject.SetActive(false);
            SceneKit.SetObject(panel, "_onlineNote", note.GetComponent<LocalizeStringEvent>());
            SceneKit.SetStrings(panel, "_onlineNoteKeys", noteKeys);
            SceneKit.SetObject(panel, "_leaveLabel", title.GetComponentInChildren<LocalizeStringEvent>());

            // MatchMode 의 순서: 자유 대전, 대회, 연습(결과 카드가 없다), 리그, 오늘의 골목
            SceneKit.SetStrings(panel, "_leaveKeys", new[]
            {
                MakjaStrings.ResultToSetup, MakjaStrings.ResultToBracket, MakjaStrings.ResultToTitle, MakjaStrings.ResultToBracket, MakjaStrings.ResultToCalendar,
            });
            RectTransform place = SceneKit.CreateRect(card, "NewsPlace", Middle, Vector2.zero, Vector2.zero);
            SceneKit.SetObject(panel, "_skin", skin.rectTransform);
            SceneKit.SetObject(panel, "_newsPlace", place);
            SceneKit.SetObject(panel, "_news", BuildNews(place));

            // 작은 단추 둘이 한마디의 자리에 서는 결과에서는 한마디가 카드의 아래 가장자리에 매달린다 (S7c). 소식의 첫 줄의 자리다: 온라인에는 소식이 없다.
            Image hung = SceneKit.CreateImage(place, "HungNote", InnerPanel, Middle, new Vector2(0f, -ResultHeight * 0.5f - HungNoteDrop), HungNoteSize);
            TextMeshProUGUI hungLabel = Label(
                hung.transform, "Label", noteKeys[noteKeys.Length - 1], Vector2.zero, HungNoteSize - new Vector2(60f, 16f), BodyFont * 0.9f, UiPalette.SoftInk);
            hung.gameObject.SetActive(false);
            SceneKit.SetObject(panel, "_hungNote", hung.gameObject);
            SceneKit.SetObject(panel, "_hungNoteLabel", hungLabel.GetComponent<LocalizeStringEvent>());
            SceneKit.Find(panel, "_asideX").floatValue = AsideX;
            SceneKit.AddKeyMenu(content, rematch, title, rematch, swap, gentle, quit, title);
            SceneKit.Find(panel, "_secondsKey").stringValue = MakjaStrings.ResultSeconds;
            SceneKit.Find(panel, "_percentKey").stringValue = MakjaStrings.ResultPercent;
            SceneKit.Find(panel, "_closeKey").stringValue = MakjaStrings.ResultClose;
            SceneKit.Find(panel, "_shortKey").stringValue = MakjaStrings.ResultShort;
            SceneKit.Find(panel, "_passedKey").stringValue = MakjaStrings.ResultPassed;
            SceneKit.Find(panel, "_passedUsKey").stringValue = MakjaStrings.ResultPassedUs;
            SceneKit.Find(panel, "_tieKey").stringValue = MakjaStrings.ResultTie;
            SceneKit.Find(panel, "_onlineTieKey").stringValue = MakjaStrings.ResultTieOnline;
            panel.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.Fit(canvas, card);
            content.gameObject.SetActive(false);
        }

        // 카드의 아래 가장자리에 매달린 칩 넷. 두 줄 두 칸이다.
        private static NewsBoard BuildNews(Transform place)
        {
            const int ChipCount = 4;
            const float RowGap = 138f;
            var size = new Vector2(456f, 128f);
            RectTransform root = SceneKit.CreateRect(place, "News", Middle, new Vector2(0f, -ResultHeight * 0.5f - 84f), Vector2.zero);
            var chips = new Object[ChipCount];
            for (int i = 0; i < ChipCount; i++)
            {
                Image plate = SceneKit.CreateImage(root, "Chip" + i, InnerPanel, Middle, new Vector2((i % 2 - 0.5f) * 2f * NewsAsideX, -(i / 2) * RowGap), size);
                plate.gameObject.AddComponent<PopIn>();
                StickerPicture picture = AddPicture(plate.transform, "Picture", new Vector2(-174f, 0f), 88f);
                TextMeshProUGUI kind = Label(plate.transform, "Kind", MakjaStrings.NewsSticker, new Vector2(50f, 30f), new Vector2(312f, 48f), MinFont, UiPalette.SoftInk, 34f);
                TextMeshProUGUI name = Label(plate.transform, "Name", MakjaStrings.NewsCrown, new Vector2(50f, -20f), new Vector2(312f, 60f), BodyFont * 0.9f, UiPalette.Ink, 34f);
                var chip = new SerializedObject(plate.gameObject.AddComponent<NewsChip>());
                SceneKit.SetObject(chip, "_plate", plate);
                SceneKit.SetObject(chip, "_picture", picture);
                SceneKit.SetObject(chip, "_kind", kind.GetComponent<LocalizeStringEvent>());
                SceneKit.SetObject(chip, "_name", name.GetComponent<LocalizeStringEvent>());
                chip.ApplyModifiedPropertiesWithoutUndo();
                chips[i] = plate.GetComponent<NewsChip>();
            }

            var component = root.gameObject.AddComponent<NewsBoard>();
            var news = new SerializedObject(component);
            SceneKit.SetObject(news, "_album", MakjaDataBuilder.LoadRequired<StickerAlbumAsset>(MakjaPaths.StickerAlbum));
            SceneKit.SetObjects(news, "_chips", chips);
            SceneKit.SetObject(news, "_crown", MakjaViewBuilder.LoadSprite("UI", "SPR_Icon_Crown"));
            SceneKit.SetObject(news, "_stamp", MakjaViewBuilder.LoadSprite("UI", "SPR_Stamp_Won"));
            SceneKit.SetObject(news, "_clock", MakjaViewBuilder.LoadSprite("UI", "SPR_Icon_Clock"));
            SceneKit.Find(news, "_crownColor").colorValue = UiPalette.Gold;
            SceneKit.Find(news, "_stickerColor").colorValue = Color.white;
            SceneKit.Find(news, "_recordColor").colorValue = UiPalette.Mint;
            SceneKit.Find(news, "_asideX").floatValue = NewsAsideX;
            SceneKit.SetKeys(
                news, ("_crownKind", MakjaStrings.LeagueTitle), ("_crownName", MakjaStrings.NewsCrown), ("_stickerKind", MakjaStrings.NewsSticker),
                ("_stickerNamePrefix", MakjaStrings.StickerPrefix), ("_stampKind", MakjaStrings.DailyTitle), ("_stampName", MakjaStrings.NewsStamp),
                ("_runKind", MakjaStrings.NewsRun), ("_runName", MakjaStrings.RecordSeconds), ("_holdKind", MakjaStrings.NewsHold), ("_holdName", MakjaStrings.RecordSeconds),
                ("_moreKind", MakjaStrings.NewsMore), ("_moreName", MakjaStrings.NewsMoreCount));
            news.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        /// <summary>스티커 한 장의 그림: 큰 그림과 오른쪽 아래의 작은 그림, 그 밑의 흰 종이 테두리. size 는 큰 그림의 보이는 곳이 차는 크기다.</summary>
        internal static StickerPicture AddPicture(Transform parent, string name, Vector2 position, float size)
        {
            RectTransform root = SceneKit.CreateRect(parent, name, Middle, position, new Vector2(size, size));
            Sprite sample = MakjaViewBuilder.LoadSprite("UI", "SPR_Stamp_Won");
            Sprite sampleEdge = StickerPageBuilder.EdgeOf(sample);
            var badgeAt = new Vector2(size * StickerBadgeAside, -size * StickerBadgeDrop);
            float badgeSize = size * StickerBadgeSize;

            // 종이 두 장이 먼저, 그림 두 장이 그 위다: 작은 그림의 종이가 큰 그림을 덮지 않는다
            Image pictureEdge = SceneKit.CreateImage(root, "MainEdge", sampleEdge, Middle, Vector2.zero, new Vector2(size, size));
            Image badgeEdge = SceneKit.CreateImage(root, "BadgeEdge", sampleEdge, Middle, badgeAt, new Vector2(badgeSize, badgeSize));
            Image picture = SceneKit.CreateImage(root, "Main", sample, Middle, Vector2.zero, new Vector2(size, size));
            Image badge = SceneKit.CreateImage(root, "Badge", sample, Middle, badgeAt, new Vector2(badgeSize, badgeSize));
            var component = root.gameObject.AddComponent<StickerPicture>();
            var serialized = new SerializedObject(component);
            SceneKit.SetObject(serialized, "_picture", picture);
            SceneKit.SetObject(serialized, "_badge", badge);
            SceneKit.SetObject(serialized, "_pictureEdge", pictureEdge);
            SceneKit.SetObject(serialized, "_badgeEdge", badgeEdge);
            SceneKit.Find(serialized, "_size").floatValue = size;
            SceneKit.Find(serialized, "_badgeSize").floatValue = badgeSize;
            SceneKit.Find(serialized, "_badgeAt").vector2Value = badgeAt;
            SceneKit.Find(serialized, "_shadowColor").colorValue = UiPalette.StickerShadow;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        public static void BuildReward()
        {
            RectTransform canvas = SceneKit.CreateCanvas(RewardCanvasName, RewardOrder, true);
            RectTransform content = Screen(canvas, ContentName);
            content.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(content, new Vector2(0f, 60f), new Vector2(960f, 1120f));
            Label(card.transform, "Title", MakjaStrings.RewardTitle, new Vector2(0f, 440f), new Vector2(760f, 130f), TitleFont, UiPalette.Ink);
            Image burst = SceneKit.CreateImage(
                card.transform, "Burst", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_WordSticker_Burst"), Middle, new Vector2(0f, 140f), new Vector2(720f, 460f));
            burst.gameObject.AddComponent<PopIn>();
            Image picture = SceneKit.CreateImage(burst.transform, "Picture", HudBuilder.ItemIconName(ItemKind.Box), Middle, Vector2.zero, new Vector2(270f, 270f));
            TextMeshProUGUI name = Label(card.transform, "Name", MakjaStrings.ItemPrefix + nameof(ItemKind.Box), new Vector2(0f, -150f), new Vector2(800f, 100f), 78f, UiPalette.Ink);
            TextMeshProUGUI note = Label(card.transform, "Note", MakjaStrings.ItemNotePrefix + nameof(ItemKind.Box), new Vector2(0f, -236f), new Vector2(860f, 64f), SmallFont, UiPalette.SoftInk);
            Button take = SceneKit.CreateButton(
                card.transform, "TakeButton", MakjaStrings.RewardTake, Primary, SoundId.UiStart, Middle, new Vector2(0f, -400f), new Vector2(640f, 170f), ButtonFont, UiPalette.Ink);

            var reward = new SerializedObject(canvas.gameObject.AddComponent<RewardCard>());
            SceneKit.SetObject(reward, "_content", content.gameObject);
            SceneKit.SetObject(reward, "_picture", picture);
            SceneKit.SetObjects(reward, "_icons", HudBuilder.ItemIcons());
            SceneKit.SetObject(reward, "_name", name.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(reward, "_note", note.GetComponent<LocalizeStringEvent>());
            SceneKit.Find(reward, "_nameKeyPrefix").stringValue = MakjaStrings.ItemPrefix;
            SceneKit.Find(reward, "_noteKeyPrefix").stringValue = MakjaStrings.ItemNotePrefix;
            SceneKit.SetObject(reward, "_takeButton", take);
            reward.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(content, take, null, take);
            SceneKit.Fit(canvas, card);
            content.gameObject.SetActive(false);
        }

        public static void BuildPause(SettingsPanel settings)
        {
            RectTransform canvas = SceneKit.CreateCanvas(PauseCanvasName, PauseOrder, true);
            RectTransform content = Screen(canvas, ContentName);
            content.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(content, Vector2.zero, new Vector2(820f, 1090f));
            Label(card.transform, "Title", MakjaStrings.PauseTitle, new Vector2(0f, 405f), new Vector2(680f, 130f), TitleFont, UiPalette.Ink);
            Button resume = PauseButton(card.transform, "ResumeButton", MakjaStrings.PauseResume, Primary, SoundId.UiTap, 220f);
            Button restart = PauseButton(card.transform, "RestartButton", MakjaStrings.ResultRematch, Secondary, SoundId.UiStart, 30f);
            Button options = PauseButton(card.transform, "SettingsButton", MakjaStrings.SettingsTitle, Secondary, SoundId.UiTap, -160f);
            Button title = PauseButton(card.transform, "TitleButton", MakjaStrings.PauseLeave, Secondary, SoundId.UiBack, -350f);

            var panel = new SerializedObject(canvas.gameObject.AddComponent<PausePanel>());
            var pacer = canvas.gameObject.AddComponent<RestPacer>();
            pacer.enabled = false;
            SceneKit.SetObject(panel, "_pacer", pacer);
            SceneKit.SetObject(panel, "_content", content.gameObject);
            SceneKit.SetObject(panel, "_resumeButton", resume);
            SceneKit.SetObject(panel, "_restartButton", restart);
            SceneKit.SetObject(panel, "_titleButton", title);
            SceneKit.SetObject(panel, "_settingsButton", options);
            SceneKit.SetObject(panel, "_settings", settings);
            SceneKit.AddKeyMenu(content, resume, null, resume, restart, options, title);
            Image confirm = BuildConfirm(canvas, panel);
            Image online = BuildOnlineMenu(canvas, panel);
            panel.ApplyModifiedPropertiesWithoutUndo();
            Image fold = BuildFold(canvas);
            Image hold = BuildHold(canvas);
            SceneKit.Fit(canvas, card, confirm, online, fold, hold);
            content.gameObject.SetActive(false);
        }

        // 온라인 경기의 나가기 창 (M2 §3.8). 멈춤 창과 같은 바탕이지만 경기는 뒤에서 계속 돈다: 제목이 그것부터 알린다.
        // Enter 는 계속하기다: 두드리던 키가 경기를 버리지 않게. 상대의 이모트 끄기는 나가기와 떨어뜨려 둔다.
        private static Image BuildOnlineMenu(RectTransform canvas, SerializedObject panel)
        {
            RectTransform screen = Screen(canvas, "OnlineMenu");
            screen.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(screen, Vector2.zero, new Vector2(880f, 1000f));
            Label(card.transform, "Title", MakjaStrings.OnlineMenuTitle, new Vector2(0f, 372f), new Vector2(780f, 120f), 84f, UiPalette.Ink);
            var noteAt = new Vector2(0f, 268f);
            var noteSize = new Vector2(780f, 68f);
            TextMeshProUGUI note = Label(card.transform, "Note", MakjaStrings.OnlineMenuNote, noteAt, noteSize, SmallFont, UiPalette.SoftInk);

            // 같은 편에 사람이 있는 경기 (2:2, 협동) 에서는 남는 것이 상대만이 아니다 (S7c)
            TextMeshProUGUI teamNote = Label(card.transform, "TeamNote", MakjaStrings.OnlineMenuNoteTeam, noteAt, noteSize, SmallFont, UiPalette.SoftInk);
            teamNote.gameObject.SetActive(false);
            SceneKit.SetObject(panel, "_onlineNote", note.gameObject);
            SceneKit.SetObject(panel, "_onlineTeamNote", teamNote.gameObject);
            Button resume = PauseButton(card.transform, "ResumeButton", MakjaStrings.PauseResume, Primary, SoundId.UiTap, 112f);
            Button leave = PauseButton(card.transform, "LeaveButton", MakjaStrings.PauseLeave, Secondary, SoundId.UiBack, -78f);
            Button mute = PauseButton(card.transform, "MuteButton", MakjaStrings.OnlineMute, Secondary, SoundId.UiTap, -312f);
            GameObject unmute = SceneKit.CopyLabel(mute, "UnmuteLabel", MakjaStrings.OnlineUnmute, ButtonFont);
            SceneKit.SetObject(panel, "_online", screen.gameObject);
            SceneKit.SetObject(panel, "_onlineResumeButton", resume);
            SceneKit.SetObject(panel, "_onlineLeaveButton", leave);
            SceneKit.SetObject(panel, "_muteButton", mute);
            SceneKit.SetObject(panel, "_muteLabel", mute.GetComponentInChildren<TextMeshProUGUI>().gameObject);
            SceneKit.SetObject(panel, "_unmuteLabel", unmute);
            SceneKit.AddKeyMenu(screen, resume, null, resume, leave, mute);
            screen.gameObject.SetActive(false);
            return card;
        }

        // 온라인 경기가 접혔을 때의 창: 까닭 한 줄과 나가기. 긴 까닭은 두 줄까지 접힌다.
        private static Image BuildFold(RectTransform canvas)
        {
            RectTransform screen = Screen(canvas, "Fold");
            screen.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(screen, Vector2.zero, new Vector2(880f, FoldHeight));

            // 글은 카드의 위에, 단추는 아래에 매단다: "다시 하기" 가 설 때 카드가 키만 큰다 (FoldNotice)
            TextMeshProUGUI title = Label(card.transform, "Title", MakjaStrings.FoldTitle, new Vector2(0f, 212f), new Vector2(780f, 120f), 78f, UiPalette.Ink);
            string[] reasons = MakjaStrings.FoldKeys();
            TextMeshProUGUI reason = Label(card.transform, "Reason", reasons[0], new Vector2(0f, 48f), new Vector2(780f, 150f), BodyFont, UiPalette.SoftInk);
            reason.textWrappingMode = TextWrappingModes.Normal;
            Hang(title.rectTransform, 1f);
            Hang(reason.rectTransform, 1f);
            Button leave = PauseButton(card.transform, "LeaveButton", MakjaStrings.PauseLeave, Primary, SoundId.UiBack, FoldLeaveY);
            GameObject toRoom = SceneKit.CopyLabel(leave, "RoomLabel", MakjaStrings.ResultToRoom, ButtonFont);

            // 그 판이 방에서도 이긴 팀 없이 끝났으면 (방장 쪽이 접혔다) 같은 판을 다시 할 수 있다 (S7c). 고른 뒤에는 남들을 기다린다는 글이 선다.
            Button retry = PauseButton(card.transform, "RetryButton", MakjaStrings.ResultRematch, Primary, SoundId.UiStart, FoldLeaveY + FoldRetryRise);
            GameObject waiting = SceneKit.CopyLabel(retry, "WaitingLabel", MakjaStrings.ResultAgainWaiting, ButtonFont);
            Hang((RectTransform)leave.transform, 0f);
            Hang((RectTransform)retry.transform, 0f);
            waiting.SetActive(false);
            retry.gameObject.SetActive(false);
            var notice = new SerializedObject(canvas.gameObject.AddComponent<FoldNotice>());
            SceneKit.SetObject(notice, "_leaveLabel", leave.transform.Find("Label").gameObject);
            SceneKit.SetObject(notice, "_roomLabel", toRoom);
            SceneKit.SetObject(notice, "_content", screen.gameObject);
            SceneKit.SetObject(notice, "_reason", reason.GetComponent<LocalizeStringEvent>());
            SceneKit.SetStrings(notice, "_reasonKeys", reasons);
            SceneKit.SetObject(notice, "_leaveButton", leave);
            SceneKit.SetObject(notice, "_retryButton", retry);
            SceneKit.SetObject(notice, "_retryLabel", retry.transform.Find("Label").gameObject);
            SceneKit.SetObject(notice, "_waitingLabel", waiting);
            SceneKit.SetObject(notice, "_card", card.rectTransform);
            SceneKit.SetObject(notice, "_fitter", canvas.GetComponent<SafeAreaFitter>());

            // 단추가 둘이면 아래의 나가는 단추는 둘째 단추의 모습이다
            SceneKit.SetObject(notice, "_leaveSkin", leave.GetComponent<Image>());
            SceneKit.SetObjects(notice, "_onlySkins", new Object[] { ButtonSkin(Primary), ButtonSkin(Primary + SceneKit.PressedSuffix) });
            SceneKit.SetObjects(notice, "_secondSkins", new Object[] { ButtonSkin(Secondary), ButtonSkin(Secondary + SceneKit.PressedSuffix) });
            SceneKit.Find(notice, "_height").floatValue = FoldHeight;
            SceneKit.Find(notice, "_retryHeight").floatValue = FoldHeight + FoldRetryRise;
            notice.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(screen, leave, null, retry, leave);
            screen.gameObject.SetActive(false);
            return card;
        }

        // 방에서 온 경기가 다른 기기를 기다릴 때의 창 (M2 S6b): 무엇을 기다리는지와 나가기. 기다림이 길어질 때만 뜬다 (HoldNotice).
        private static Image BuildHold(RectTransform canvas)
        {
            RectTransform screen = Screen(canvas, "Hold");
            screen.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(screen, Vector2.zero, new Vector2(880f, 700f));
            TextMeshProUGUI title = Label(card.transform, "Title", MakjaStrings.HoldTitle, new Vector2(0f, 190f), new Vector2(780f, 160f), 70f, UiPalette.Ink);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.alignment = TextAlignmentOptions.Midline;
            Label(card.transform, "Note", MakjaStrings.HoldNote, new Vector2(0f, 40f), new Vector2(780f, 68f), SmallFont, UiPalette.SoftInk);
            Button leave = PauseButton(card.transform, "LeaveButton", MakjaStrings.PauseLeave, Secondary, SoundId.UiBack, -196f);
            var notice = new SerializedObject(canvas.gameObject.AddComponent<HoldNotice>());
            SceneKit.SetObject(notice, "_content", screen.gameObject);
            SceneKit.SetObject(notice, "_leaveButton", leave);
            notice.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(screen, null, leave, leave);
            screen.gameObject.SetActive(false);
            return card;
        }

        // 하던 경기를 버리기 전에 한 번 묻는 창. Enter 는 돌아가기다: 두드리던 키가 경기를 버리지 않게.
        private static Image BuildConfirm(RectTransform canvas, SerializedObject panel)
        {
            RectTransform screen = Screen(canvas, "Confirm");
            screen.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = Card(screen, Vector2.zero, new Vector2(880f, 800f));
            var titleAt = new Vector2(0f, 250f);
            var titleSize = new Vector2(780f, 120f);
            TextMeshProUGUI askRestart = Label(card.transform, "AskRestart", MakjaStrings.ConfirmRestart, titleAt, titleSize, 84f, UiPalette.Ink);
            TextMeshProUGUI askLeave = Label(card.transform, "AskLeave", MakjaStrings.ConfirmLeave, titleAt, titleSize, 84f, UiPalette.Ink);
            Label(card.transform, "Note", MakjaStrings.ConfirmNote, new Vector2(0f, 146f), new Vector2(780f, 68f), SmallFont, UiPalette.SoftInk);
            Button restart = PauseButton(card.transform, "RestartButton", MakjaStrings.ResultRematch, Primary, SoundId.UiStart, -10f);
            Button leave = PauseButton(card.transform, "LeaveButton", MakjaStrings.PauseLeave, Primary, SoundId.UiBack, -10f);
            Button back = PauseButton(card.transform, "BackButton", MakjaStrings.ConfirmBack, Secondary, SoundId.UiTap, -210f);
            SceneKit.SetObject(panel, "_confirm", screen.gameObject);
            SceneKit.SetObject(panel, "_askRestart", askRestart.gameObject);
            SceneKit.SetObject(panel, "_askLeave", askLeave.gameObject);
            SceneKit.SetObject(panel, "_confirmRestartButton", restart);
            SceneKit.SetObject(panel, "_confirmLeaveButton", leave);
            SceneKit.SetObject(panel, "_backButton", back);
            SceneKit.AddKeyMenu(screen, back, null, restart, leave, back);
            screen.gameObject.SetActive(false);
            return card;
        }

        private static Sprite ButtonSkin(string name)
        {
            return MakjaViewBuilder.LoadSprite("UI", name);
        }

        // 놓인 자리는 그대로 두고 부모의 위 (1) 나 아래 (0) 가장자리에 매단다: 부모의 키가 바뀌어도 그 가장자리를 따라간다
        private static void Hang(RectTransform rect, float edge)
        {
            float shift = (0.5f - edge) * ((RectTransform)rect.parent).sizeDelta.y;
            rect.anchorMin = new Vector2(0.5f, edge);
            rect.anchorMax = new Vector2(0.5f, edge);
            rect.anchoredPosition += new Vector2(0f, shift);
        }

        private static Button PauseButton(Transform parent, string name, string key, string sprite, SoundId sound, float y)
        {
            return SceneKit.CreateButton(parent, name, key, sprite, sound, Middle, new Vector2(0f, y), new Vector2(640f, 164f), ButtonFont, UiPalette.Ink);
        }

        // 고르는 단추는 두 엄지의 구역보다 위에 있다: 카드부터 스틱을 쥐고 있어도 소품을 건드리지 않는다 (HeldFromCardTests)
        private static Image BuildLineup(RectTransform canvas, RectTransform screen)
        {
            Image card = Card(screen, new Vector2(0f, 170f), new Vector2(980f, 1130f));
            Transform root = card.transform;
            var titleSize = new Vector2(800f, 110f);
            TextMeshProUGUI title = Label(root, "Title", MakjaStrings.CardLineup, new Vector2(0f, 472f), titleSize, TitleFont * 0.8f, UiPalette.Ink);
            TextMeshProUGUI round = Label(root, "Round", MakjaStrings.RoundPrefix + FirstRound(), new Vector2(0f, 472f), new Vector2(640f, 110f), TitleFont * 0.8f, UiPalette.Ink);
            Image gentle = SceneKit.CreateImage(root, "Gentle", "SPR_Icon_Gentle", Middle, new Vector2(392f, 472f), new Vector2(72f, 96f));

            // 얼굴과 이름과 소품은 경기가 차려질 때 LineupCard 가 채운다. 씬에 있는 것은 예선의 대진이다.
            Image mine = Team(
                root, "Us", MakjaStrings.HudUs, -229f, UiPalette.AllyFill, (BalanceReport.Hero, LineupRole.Hero), (BalanceReport.Kkami, LineupRole.Partner));
            Image them = Team(root, "Them", MakjaStrings.HudThem, 229f, UiPalette.EnemyFill, (BalanceReport.Nabi, LineupRole.EnemyRunner), (BalanceReport.Mochi, LineupRole.EnemyMate));

            // 두 편이 양옆에서 들어와 마주 서고, 그 사이에 "대" 가 찍힌다
            AddSlide(mine.transform.parent, -SlideFrom, SlideDelay);
            AddSlide(them.transform.parent, SlideFrom, SlideDelay);
            Image versus = SceneKit.CreateImage(
                root, "Versus", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_WordSticker_Burst"), Middle, new Vector2(0f, 330f), new Vector2(190f, 130f));
            AddPop(versus, VersusDelay, StampFrom);
            Label(versus.transform, "Label", MakjaStrings.CardVersus, Vector2.zero, HudBuilder.BurstText(versus, 66f), 58f, UiPalette.Ink);

            Label(root, "Pick", MakjaStrings.CardPickItem, new Vector2(0f, 0f), new Vector2(860f, 64f), BodyFont * 0.9f, UiPalette.SoftInk);
            ItemPicker picker = BuildPicker(screen, root, mine);

            // 카드의 위 가장자리에는 결승의 승수나 변형 규칙 하나가 걸린다 (둘이 함께인 판은 없다)
            Image plate = SceneKit.CreateImage(root, "Series", InnerPanel, Middle, new Vector2(0f, 630f), new Vector2(760f, 110f));
            plate.color = UiPalette.Gold;
            TextMeshProUGUI series = Label(plate.transform, "Label", MakjaStrings.CardSeries, Vector2.zero, new Vector2(700f, 76f), BodyFont, UiPalette.Ink);

            // 작은 폰에서도 오른쪽 위의 멈춤 단추를 가리지 않는 폭이다
            Image rule = SceneKit.CreateImage(root, "Mutator", InnerPanel, Middle, new Vector2(-14f, 648f), new Vector2(748f, 150f));
            rule.color = UiPalette.Mint;
            TextMeshProUGUI ruleName = Label(rule.transform, "Name", MakjaStrings.MutatorPrefix + "Balloon", new Vector2(0f, 32f), new Vector2(680f, 66f), BodyFont, UiPalette.Ink);
            TextMeshProUGUI ruleNote = Label(rule.transform, "Note", MakjaStrings.MutatorNotePrefix + "Balloon", new Vector2(0f, -32f), new Vector2(726f, 54f), SmallFont, UiPalette.SoftInk);
            var firstSize = new Vector2(800f, 60f);
            TextMeshProUGUI runFirst = Label(root, "First", MakjaStrings.CardWeFirst, new Vector2(0f, -426f), firstSize, BodyFont * 0.85f, UiPalette.Ink);
            TextMeshProUGUI blockFirst = Label(root, "Second", MakjaStrings.CardWeBlock, new Vector2(0f, -426f), firstSize, BodyFont * 0.85f, UiPalette.Ink);

            // 같은 편에 사람이 또 있으면 (M2 S7b) 같은 자리에 이 판에 누가 달리는지까지 알리는 한 줄이 선다
            string[] turnKeys = MakjaStrings.CardTurnKeys();
            TextMeshProUGUI turns = Label(root, "Turns", turnKeys[0], new Vector2(0f, -426f), new Vector2(860f, 60f), BodyFont * 0.85f, UiPalette.Ink);

            var lineup = new SerializedObject(canvas.gameObject.AddComponent<LineupCard>());
            SceneKit.SetObjects(lineup, "_faces", Faces(root));
            SceneKit.SetObject(lineup, "_items", picker);
            SceneKit.SetObject(lineup, "_plainTitle", title.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(lineup, "_mutatorPlate", rule.gameObject);
            SceneKit.SetObject(lineup, "_mutatorName", ruleName.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(lineup, "_mutatorNote", ruleNote.GetComponent<LocalizeStringEvent>());
            SceneKit.SetKeys(
                lineup, ("_freeTitleKey", MakjaStrings.CardLineup), ("_dailyTitleKey", MakjaStrings.DailyTitle), ("_mutatorKeyPrefix", MakjaStrings.MutatorPrefix),
                ("_mutatorNoteKeyPrefix", MakjaStrings.MutatorNotePrefix));
            SceneKit.SetObject(lineup, "_roundTitle", round.GetComponent<LocalizeStringEvent>());
            SceneKit.Find(lineup, "_roundKeyPrefix").stringValue = MakjaStrings.RoundPrefix;
            SceneKit.SetObject(lineup, "_gentleMark", gentle.gameObject);
            SceneKit.SetObject(lineup, "_seriesPlate", plate.gameObject);
            SceneKit.SetObject(lineup, "_series", series.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(lineup, "_runFirst", runFirst.gameObject);
            SceneKit.SetObject(lineup, "_blockFirst", blockFirst.gameObject);
            SceneKit.SetObject(lineup, "_turns", turns.GetComponent<LocalizeStringEvent>());
            SceneKit.SetStrings(lineup, "_turnKeys", turnKeys);
            SceneKit.SetKeys(lineup, ("_seriesKey", MakjaStrings.CardSeries), ("_roomSeriesKey", MakjaStrings.OnlineSeries));
            lineup.ApplyModifiedPropertiesWithoutUndo();
            BuildPickBar(canvas, root, mine, them);
            turns.gameObject.SetActive(false);
            round.gameObject.SetActive(false);
            gentle.gameObject.SetActive(false);
            plate.gameObject.SetActive(false);
            rule.gameObject.SetActive(false);
            blockFirst.gameObject.SetActive(false);
            return card;
        }

        private static string FirstRound()
        {
            return MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.Cup).GetRound(0).RoundName;
        }

        private static Object[] Faces(Component root)
        {
            return System.Array.ConvertAll(root.GetComponentsInChildren<LineupFace>(true), face => (Object)face);
        }

        // 경기가 차려질 때 바뀌는 얼굴. 이름과 소품은 있는 자리에만 준다.
        private static void AddFace(
            Image portrait, LineupRole role, CatPose pose, TextMeshProUGUI name = null, Image item = null, CatFacing? facing = null, GameObject runMark = null)
        {
            var face = new SerializedObject(portrait.gameObject.AddComponent<LineupFace>());
            SceneKit.Find(face, "_role").intValue = (int)role;
            SceneKit.Find(face, "_pose").intValue = (int)pose;
            SceneKit.SetObject(face, "_image", portrait);
            SceneKit.Find(face, "_namePrefix").stringValue = MakjaStrings.CatPrefix;
            SceneKit.Find(face, "_isFacingSet").boolValue = facing.HasValue;
            if (facing.HasValue) SceneKit.Find(face, "_facing").intValue = (int)facing.Value;
            if (name != null) SceneKit.SetObject(face, "_name", name.GetComponent<LocalizeStringEvent>());
            if (item != null)
            {
                SceneKit.SetObject(face, "_item", item);
                SceneKit.SetObjects(face, "_icons", HudBuilder.ItemIcons());
            }

            if (runMark != null) SceneKit.SetObject(face, "_runMark", runMark);
            face.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ItemPicker BuildPicker(RectTransform screen, Transform card, Image mine)
        {
            const float RowY = -155f;
            const float Gap = 176f;
            var size = new Vector2(160f, 168f);

            // 단추 사이를 잘못 눌러 카드가 넘어가지 않게 줄 전체가 손가락을 받는다
            Image tray = SceneKit.CreateImage(card, TrayName, InnerPanel, Middle, new Vector2(0f, RowY), new Vector2(Gap * 5f + 24f, 196f));
            tray.raycastTarget = true;
            tray.color = UiPalette.Tray;
            Object[] icons = HudBuilder.ItemIcons();
            var buttons = new Object[icons.Length];
            var plates = new Object[icons.Length];
            var notes = new Object[icons.Length];
            var pictures = new Object[icons.Length];
            var locks = new Object[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                string kind = ((ItemKind)(i + 1)).ToString();
                Image plate = SceneKit.CreateImage(tray.transform, "Pick_" + kind, InnerPanel, Middle, new Vector2((i - 2) * Gap, 0f), size);
                // 소리는 ItemPicker 가 낸다 (잠긴 것은 다르다)
                Button button = SceneKit.AddPlainButton(plate, null);
                pictures[i] = SceneKit.CreateImage(plate.transform, "Icon", (Sprite)icons[i], Middle, Vector2.zero, new Vector2(128f, 128f));
                Image padlock = SceneKit.CreateImage(plate.transform, "Lock", "SPR_Icon_Lock", Middle, new Vector2(0f, -4f), new Vector2(84f, 84f));
                padlock.gameObject.SetActive(false);
                locks[i] = padlock.gameObject;
                buttons[i] = button;
                plates[i] = plate;

                RectTransform note = SceneKit.CreateRect(card, "Note_" + kind, Middle, new Vector2(0f, -330f), Vector2.zero);
                Label(note, "Name", MakjaStrings.ItemPrefix + kind, new Vector2(0f, 40f), new Vector2(800f, 76f), BodyFont * 1.1f, UiPalette.Ink);
                Label(note, "Note", MakjaStrings.ItemNotePrefix + kind, new Vector2(0f, -32f), new Vector2(900f, 60f), SmallFont, UiPalette.SoftInk);
                CanvasGroup group = note.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                notes[i] = group;
            }

            RectTransform lockedRect = SceneKit.CreateRect(card, "LockedNote", Middle, new Vector2(0f, -330f), Vector2.zero);
            Label(lockedRect, "Note", MakjaStrings.ItemLocked, Vector2.zero, new Vector2(900f, 76f), BodyFont, UiPalette.SoftInk);
            CanvasGroup lockedNote = lockedRect.gameObject.AddComponent<CanvasGroup>();
            lockedNote.alpha = 0f;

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

            var component = screen.gameObject.AddComponent<ItemPicker>();
            var picker = new SerializedObject(component);
            SceneKit.SetObjects(picker, "_buttons", buttons);
            SceneKit.SetObjects(picker, "_plates", plates);
            SceneKit.SetObjects(picker, "_notes", notes);
            SceneKit.SetObjects(picker, "_icons", icons);
            SceneKit.SetObject(picker, "_pointer", pointer.rectTransform);
            SceneKit.SetObject(picker, "_mine", mine);
            SceneKit.SetObject(picker, "_audio", MakjaDataBuilder.LoadRequired<AudioSetAsset>(MakjaPaths.AudioSet));
            SceneKit.SetObjects(picker, "_pictures", pictures);
            SceneKit.SetObjects(picker, "_locks", locks);
            SceneKit.SetObject(picker, "_lockedNote", lockedNote);
            SceneKit.SetObject(picker, "_timer", timer);
            SceneKit.SetObject(picker, "_startHint", hintGroup);
            SceneKit.Find(picker, "_plainColor").colorValue = Color.white;
            SceneKit.Find(picker, "_pickedColor").colorValue = UiPalette.Gold;
            picker.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        // 온라인 경기의 소품 고르기 (PickBar). 카드의 맨 아래 (혼자 하는 경기의 시작 안내 자리) 에 나와 상대가 골랐는지의 표시와 남은 시간,
        // 카드 바로 밑에 "골랐어요!" 단추, 상대의 발치에 드러나는 소품. 씬에서는 모두 꺼져 있다: 혼자 하는 경기에서는 깨지 않는다.
        private static void BuildPickBar(RectTransform canvas, Transform card, Image myItem, Image rivalItem)
        {
            const float ChipX = 229f;
            const float ChipY = -485f;
            const float TrackY = -524f;
            const float RevealFrom = 1.8f;

            // 단추는 카드의 아래 가장자리 (−565) 밑이다: 엄지가 닿는 자리이고, 이모트 줄과 기다림의 표시 (화면 아래에서 372 까지) 보다 위다
            var readyAt = new Vector2(0f, -663f);
            var readySize = new Vector2(560f, 156f);

            RectTransform root = SceneKit.CreateRect(card, "OnlinePick", Middle, Vector2.zero, Vector2.zero);
            Image mineLamp = PickChip(root, "Mine", -ChipX, ChipY, UiPalette.AllyFill, MakjaStrings.PickMineChoosing, MakjaStrings.PickMineLocked, out GameObject mineChoosing, out GameObject mineLocked);
            Image rivalLamp = PickChip(root, "Rival", ChipX, ChipY, UiPalette.EnemyFill, MakjaStrings.PickRivalChoosing, MakjaStrings.PickRivalLocked, out GameObject rivalChoosing, out GameObject rivalLocked);
            Image track = SceneKit.CreateImage(root, "TimerTrack", "SPR_Caption_Strip", Middle, new Vector2(0f, TrackY), new Vector2(420f, 18f));
            Image timer = SceneKit.CreateImage(track.transform, "Timer", "SPR_ProgressBar_Fill", Middle, Vector2.zero, new Vector2(408f, 12f));
            timer.type = Image.Type.Filled;
            timer.fillMethod = Image.FillMethod.Horizontal;
            Button ready = SceneKit.CreateButton(root, "ReadyButton", MakjaStrings.PickReady, Primary, SoundId.UiStart, Middle, readyAt, readySize, ButtonFont, UiPalette.Ink);

            // 상대가 고른 것은 그 고양이의 발치 (혼자 하는 경기에서 상대의 소품이 놓이는 자리) 에 튀어나온다
            RectTransform reveal = SceneKit.CreateRect(rivalItem.transform.parent, "PickedItem", Middle, rivalItem.rectTransform.anchoredPosition, Vector2.zero);
            Image icon = SceneKit.CreateImage(reveal, "Icon", HudBuilder.ItemIconName(ItemKind.Yarn), Middle, Vector2.zero, rivalItem.rectTransform.sizeDelta);
            AddPop(reveal, 0f, RevealFrom);

            // 상대 편의 둘째 사람의 것 (2:2) 도 제 발치에 함께 드러난다
            Image mateFoot = rivalItem.transform.parent.Find("Item_" + BalanceReport.Mochi).GetComponent<Image>();
            RectTransform mateReveal = SceneKit.CreateRect(mateFoot.transform.parent, "PickedMateItem", Middle, mateFoot.rectTransform.anchoredPosition, Vector2.zero);
            Image mateIcon = SceneKit.CreateImage(mateReveal, "Icon", HudBuilder.ItemIconName(ItemKind.Yarn), Middle, Vector2.zero, mateFoot.rectTransform.sizeDelta);
            AddPop(mateReveal, 0f, RevealFrom);

            // 같은 편의 다른 사람이 지금 고른 것 (M2 S7b): 그 고양이의 발치에 고르는 동안에도 보이고, 잠그면 구석의 불이 켜진다
            Image allyFoot = myItem.transform.parent.Find("Item_" + BalanceReport.Kkami).GetComponent<Image>();
            RectTransform ally = SceneKit.CreateRect(allyFoot.transform.parent, "AllyItem", Middle, allyFoot.rectTransform.anchoredPosition, Vector2.zero);
            Image allyIcon = SceneKit.CreateImage(ally, "Icon", HudBuilder.ItemIconName(ItemKind.Yarn), Middle, Vector2.zero, allyFoot.rectTransform.sizeDelta);
            Image allyLamp = SceneKit.CreateImage(ally, "Lamp", "SPR_UseDot_Off", Middle, new Vector2(34f, -34f), new Vector2(36f, 36f));

            CanvasGroup tray = card.Find(TrayName).gameObject.AddComponent<CanvasGroup>();
            var bar = new SerializedObject(canvas.gameObject.AddComponent<PickBar>());
            SceneKit.SetObject(bar, "_root", root.gameObject);
            SceneKit.SetObject(bar, "_ready", ready);
            SceneKit.SetObject(bar, "_mineChoosing", mineChoosing);
            SceneKit.SetObject(bar, "_mineLocked", mineLocked);
            SceneKit.SetObject(bar, "_rivalChoosing", rivalChoosing);
            SceneKit.SetObject(bar, "_rivalLocked", rivalLocked);
            SceneKit.SetObject(bar, "_mineLamp", mineLamp);
            SceneKit.SetObject(bar, "_rivalLamp", rivalLamp);
            SceneKit.SetObject(bar, "_lampOff", MakjaViewBuilder.LoadSprite("UI", "SPR_UseDot_Off"));
            SceneKit.SetObject(bar, "_lampOn", MakjaViewBuilder.LoadSprite("UI", "SPR_UseDot_On"));
            SceneKit.SetObject(bar, "_timerTrack", track.gameObject);
            SceneKit.SetObject(bar, "_timer", timer);
            SceneKit.SetObject(bar, "_rivalItem", reveal.gameObject);
            SceneKit.SetObject(bar, "_rivalIcon", icon);
            SceneKit.SetObject(bar, "_rivalMateItem", mateReveal.gameObject);
            SceneKit.SetObject(bar, "_rivalMateIcon", mateIcon);
            SceneKit.SetObject(bar, "_rivalChip", rivalLamp.transform.parent.gameObject);
            SceneKit.SetObject(bar, "_allyItem", ally.gameObject);
            SceneKit.SetObject(bar, "_allyIcon", allyIcon);
            SceneKit.SetObject(bar, "_allyLamp", allyLamp);
            SceneKit.SetObjects(bar, "_icons", HudBuilder.ItemIcons());
            SceneKit.SetObject(bar, "_tray", tray);
            SceneKit.Find(bar, "_timerColor").colorValue = Color.white;
            SceneKit.Find(bar, "_rushColor").colorValue = UiPalette.Rush;
            bar.ApplyModifiedPropertiesWithoutUndo();
            reveal.gameObject.SetActive(false);
            mateReveal.gameObject.SetActive(false);
            ally.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        // 한 사람의 표시: 불 하나와, 겹쳐 두고 하나만 켜는 두 글 (고르는 중, 다 골랐다). 돌려주는 것은 불이다.
        private static Image PickChip(Transform parent, string name, float x, float y, Color fill, string choosingKey, string lockedKey, out GameObject choosing, out GameObject locked)
        {
            var size = new Vector2(432f, 52f);
            var textAt = new Vector2(20f, 0f);
            var textSize = new Vector2(344f, 52f);
            Image plate = SceneKit.CreateImage(parent, name, InnerPanel, Middle, new Vector2(x, y), size);
            plate.color = fill;
            Image lamp = SceneKit.CreateImage(plate.transform, "Lamp", "SPR_UseDot_Off", Middle, new Vector2(-184f, 0f), new Vector2(36f, 36f));
            // 글자는 작은 폰에서도 읽히는 바닥 (MinFont) 이다. 앞에서는 그보다 작았다 (M2 S7b 의 배치 단언이 잡았다).
            choosing = Label(plate.transform, "Choosing", choosingKey, textAt, textSize, MinFont, UiPalette.SoftInk).gameObject;
            locked = Label(plate.transform, "Locked", lockedKey, textAt, textSize, MinFont, UiPalette.Ink).gameObject;
            locked.SetActive(false);
            return lamp;
        }

        // 돌려주는 것은 첫 고양이가 가져온 소품의 그림이다
        private static Image Team(Transform parent, string name, string teamKey, float x, Color fill, (string Cat, LineupRole Role) first, (string Cat, LineupRole Role) second)
        {
            Image box = SceneKit.CreateImage(parent, name, InnerPanel, Middle, new Vector2(x, 225f), new Vector2(446f, 366f));
            box.color = fill;
            Label(box.transform, "Team", teamKey, new Vector2(0f, 148f), new Vector2(300f, 52f), SmallFont, UiPalette.SoftInk);
            Image item = Member(box.transform, first, -106f);
            Member(box.transform, second, 106f);
            return item;
        }

        private static Image Member(Transform parent, (string Cat, LineupRole Role) who, float x)
        {
            string cat = who.Cat;
            Image portrait = Portrait(parent, cat, CatPose.Stand, new Vector2(x, 20f), 204f, x * 0.002f);
            TextMeshProUGUI name = Label(parent, "Name_" + cat, MakjaStrings.CatPrefix + cat, new Vector2(x, -146f), new Vector2(200f, 56f), SmallFont, UiPalette.Ink);

            // 가져온 소품이 발치에 놓인다
            ItemKind kind = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(cat)).ToSim().Item;
            string icon = HudBuilder.ItemIconName(kind == ItemKind.None ? ItemKind.Yarn : kind);
            Image item = SceneKit.CreateImage(parent, "Item_" + cat, icon, Middle, new Vector2(x + 58f, -78f), new Vector2(84f, 84f));

            // 이 판에 달리는 사람의 깃발 (M2 S7b). 사람이 둘인 팀에서만 켠다: 누가 달리는지가 판마다 바뀐다.
            // 카드의 바깥쪽 어깨에 선다 (우리는 왼쪽, 상대는 오른쪽): 가운데의 "대" 가 안쪽 어깨를 가린다.
            bool isRival = who.Role == LineupRole.EnemyRunner || who.Role == LineupRole.EnemyMate;
            Image flag = SceneKit.CreateImage(
                parent, "Run_" + cat, MakjaViewBuilder.LoadSprite("Props", "SPR_FishFlag_A"), Middle, new Vector2(x + (isRival ? RunMarkX : -RunMarkX), RunMarkY), RunMarkSize);
            flag.preserveAspect = true;
            flag.gameObject.SetActive(false);

            // 내 소품은 고르는 줄(ItemPicker)이 바꾼다. 내 이름은 온라인 경기에서만 바뀐다 (중계가 부르는 이름).
            if (who.Role == LineupRole.Hero) AddFace(portrait, who.Role, CatPose.Stand, name, null, null, flag.gameObject);
            else AddFace(portrait, who.Role, CatPose.Stand, name, item, null, flag.gameObject);
            return item;
        }

        private static Image BuildSwap(
            RectTransform screen, out GameObject run, out GameObject block, out GameObject rest, out ScoreLabel record, out LocalizeStringEvent deadline)
        {
            // 아래쪽에 넘기기 안내(SkipHint)의 자리가 있다: 카드 밖에 두면 소품 단추와 겹친다
            Image card = Card(screen, new Vector2(0f, 30f), new Vector2(920f, 1220f));
            Label(card.transform, "Title", MakjaStrings.CardSwap, new Vector2(0f, 470f), new Vector2(780f, 140f), TitleFont * 1.15f, UiPalette.Ink);
            run = SwapSide(card.transform, "Run", "SPR_RoleBadge_Run", MakjaStrings.HudRun, MakjaStrings.CardNextRun, MakjaStrings.CardBeat, CatPose.Walk);
            block = SwapSide(card.transform, "Block", "SPR_RoleBadge_Block", MakjaStrings.HudBlock, MakjaStrings.CardNextBlock, MakjaStrings.CardDefend, CatPose.Stand);

            // 우리가 달릴 차례인데 이 판에 달리는 사람이 짝꿍이다 (M2 S7b): 달리는 모습의 자리에 짝꿍이 선다
            rest = SwapSide(
                card.transform, "Rest", "SPR_RoleBadge_Run", MakjaStrings.HudRun, MakjaStrings.CardNextRest, MakjaStrings.CardBeat, CatPose.Walk, BalanceReport.Kkami,
                LineupRole.Partner);
            rest.SetActive(false);
            TextMeshProUGUI hurry = Label(run.transform, "Deadline", MakjaStrings.CardDeadline, new Vector2(0f, -105f), new Vector2(820f, 110f), 78f, UiPalette.Rush);
            deadline = hurry.GetComponent<LocalizeStringEvent>();
            hurry.gameObject.SetActive(false);
            Image plate = SceneKit.CreateImage(card.transform, "Record", "SPR_Clock_Plate", Middle, new Vector2(0f, -425f), new Vector2(560f, 200f));
            AddPop(plate, RecordDelay, 0f);
            RectTransform number = SceneKit.CreateRect(plate.transform, "Number", Middle, new Vector2(0f, 8f), new Vector2(480f, 160f));
            record = HudBuilder.AddScore(plate.rectTransform, SceneKit.AddNumber(number, 136f, UiPalette.Ink));
            return card;
        }

        private static GameObject SwapSide(
            Transform parent, string name, string badge, string badgeKey, string roleKey, string recordKey, CatPose pose, string cat = BalanceReport.Hero,
            LineupRole role = LineupRole.Hero)
        {
            RectTransform root = SceneKit.CreateRect(parent, name, Middle, Vector2.zero, Vector2.zero);
            AddFace(Portrait(root, cat, pose, new Vector2(0f, 180f), 470f, 0f), role, pose);
            Image icon = HudBuilder.CreateBadge(root, "Badge", badge, badgeKey, Middle, new Vector2(-250f, 310f));
            icon.transform.localRotation = Quaternion.Euler(0f, 0f, BadgeTilt);
            AddPop(icon, BadgeDelay, StampFrom);
            Label(root, "Role", roleKey, new Vector2(0f, -105f), new Vector2(800f, 100f), 72f, UiPalette.Ink);
            Label(root, "Caption", recordKey, new Vector2(0f, -275f), new Vector2(800f, 80f), BodyFont, UiPalette.SoftInk);
            return root.gameObject;
        }

        private static GameObject Outcome(Transform parent, string name, string titleKey, string noteKey, CatPose pose)
        {
            RectTransform root = SceneKit.CreateRect(parent, name, Middle, Vector2.zero, Vector2.zero);
            AddFace(Portrait(root, BalanceReport.Kkami, pose, new Vector2(190f, 300f), 320f, 0.35f), LineupRole.Partner, pose);
            AddFace(Portrait(root, BalanceReport.Hero, pose, new Vector2(-170f, 290f), 370f, 0f), LineupRole.Hero, pose);
            Image plate = SceneKit.CreateImage(
                root, "Plate", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_WordSticker_Burst"), Middle, new Vector2(0f, 590f), new Vector2(720f, 360f));
            plate.gameObject.AddComponent<PopIn>();
            Label(plate.transform, "Title", titleKey, Vector2.zero, HudBuilder.BurstText(plate, 160f), 128f, UiPalette.Ink);
            Label(root, "Note", noteKey, new Vector2(0f, ResultLineY), new Vector2(820f, 62f), SmallFont, UiPalette.SoftInk);
            return root.gameObject;
        }

        // 진 뒤에 대진표로 나갔다 오지 않고 소품을 바꾸는 칩: 지금 든 것의 그림과 "바꾸기". 큰 단추의 오른쪽에 서고, 설 때만 큰 단추가 좁아진다 (ResultItem).
        private static Button BuildItemChip(RectTransform buttons, RectTransform rematch)
        {
            const float LabelHeight = 50f;
            const float LabelBottom = 20f;
            const float Margin = 4f;
            const float Gap = 14f;
            float x = (ResultRematchSize.x - ResultChipSize.x) * 0.5f;
            Button chip = SceneKit.CreateButton(
                buttons, "ItemSwapButton", MakjaStrings.ResultSwapItem, Secondary, SoundId.UiTap, Middle, new Vector2(x, ResultRematchY), ResultChipSize, MinFont,
                UiPalette.Ink);

            // 글은 단추의 아래쪽에, 그림은 그 위에 선다
            TextMeshProUGUI label = chip.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSizeMin = MinFont;
            RectTransform rect = label.rectTransform;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.offsetMin = new Vector2(Margin, LabelBottom);
            rect.offsetMax = new Vector2(-Margin, LabelBottom + LabelHeight);
            Object[] icons = HudBuilder.ItemIcons();
            Image icon = SceneKit.CreateImage(chip.transform, "Icon", (Sprite)icons[0], Middle, new Vector2(0f, 30f), new Vector2(78f, 78f));

            // 카드는 꺼져 있는 동안 소식을 못 듣는다: 늘 켜져 있는 캔버스에 붙인다 (대진과 결과의 소식은 카드가 켜지기 전에 온다)
            var item = new SerializedObject(buttons.GetComponentInParent<Canvas>().rootCanvas.gameObject.AddComponent<ResultItem>());
            SceneKit.SetObject(item, "_button", chip);
            SceneKit.SetObject(item, "_icon", icon);
            SceneKit.SetObjects(item, "_icons", icons);
            SceneKit.SetObject(item, "_rematch", rematch);
            float width = ResultRematchSize.x - ResultChipSize.x - Gap;
            SceneKit.Find(item, "_sharedWidth").floatValue = width;
            SceneKit.Find(item, "_sharedX").floatValue = (width - ResultRematchSize.x) * 0.5f;
            item.ApplyModifiedPropertiesWithoutUndo();
            return chip;
        }

        // 결과 카드의 한 줄: 이름표, 달리는 길, 기록이 저마다 제 칸에 선다. 달리는 동안에는 기록의 자리에서 시간이 올라간다.
        // 출발선과 결승선에 선 고양이의 그림까지 길의 칸에 들게 한다: 거의 못 간 고양이가 이름표를 가리지 않게.
        private static RecordLane BuildLane(Transform parent, string name, string key, float y, Color fill, string cat, LineupRole role)
        {
            const float LaneWidth = 304f;
            const float LaneX = -52f;
            const float LaneY = -38f;
            const float RunnerSize = 124f;
            const float ValueFont = 80f;
            const float AsideFont = 40f;
            const float AsideY = -38f;
            var valueAt = new Vector2(282f, 0f);
            var valueSize = new Vector2(250f, 100f);
            var low = new Vector2(0f, 0.5f);

            Image row = SceneKit.CreateImage(parent, name, InnerPanel, Middle, new Vector2(0f, y), new Vector2(832f, 128f));
            row.color = fill;

            // 두 줄의 이름표가 같은 왼쪽 선에서 시작한다
            Label(row.transform, "Label", key, new Vector2(-327f, 0f), new Vector2(130f, 56f), SmallFont, UiPalette.SoftInk).alignment = TextAlignmentOptions.Left;
            Image track = SceneKit.CreateImage(row.transform, "Track", "SPR_Caption_Strip", Middle, new Vector2(LaneX, LaneY), new Vector2(LaneWidth + 12f, 18f));
            RectTransform lane = SceneKit.CreateRect(track.transform, "Lane", Middle, Vector2.zero, new Vector2(LaneWidth, 12f));
            Image filled = SceneKit.CreateImage(lane, "Fill", "SPR_ProgressBar_Fill", low, Vector2.zero, new Vector2(LaneWidth, 12f));
            filled.rectTransform.pivot = low;
            SceneKit.CreateImage(lane, "Finish", "SPR_ProgressBar_Finish", new Vector2(1f, 0.5f), new Vector2(8f, 20f), new Vector2(60f, 50f));
            RectTransform runner = SceneKit.CreateRect(lane, "Runner", low, Vector2.zero, Vector2.zero);
            Sprite pose = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(cat)).Look.GetPicture(CatPose.Walk);
            Image portrait = SceneKit.CreateImage(runner, "Cat_" + cat, pose, Middle, new Vector2(0f, RunnerSize * 0.5f - 8f), new Vector2(RunnerSize, RunnerSize));
            portrait.preserveAspect = true;
            AddFace(portrait, role, CatPose.Walk, null, null, CatFacing.Right);

            RectTransform score = SceneKit.CreateRect(row.transform, "Score", Middle, valueAt, valueSize);
            RectTransform value = SceneKit.CreateRect(score, "Value", Middle, Vector2.zero, valueSize);
            RectTransform clock = SceneKit.CreateRect(row.transform, "Clock", Middle, valueAt, valueSize);
            var component = row.gameObject.AddComponent<RecordLane>();
            var serialized = new SerializedObject(component);
            SceneKit.SetObject(serialized, "_lane", lane);
            SceneKit.SetObject(serialized, "_fill", filled.rectTransform);
            SceneKit.SetObject(serialized, "_runner", runner);
            SceneKit.SetObject(serialized, "_score", HudBuilder.AddScore(score, SceneKit.AddNumber(value, ValueFont, UiPalette.Ink)));
            SceneKit.SetObject(serialized, "_clock", SceneKit.AddNumber(clock, ValueFont, UiPalette.SoftInk));
            RectTransform aside = SceneKit.CreateRect(row.transform, "Aside", Middle, new Vector2(valueAt.x, AsideY), new Vector2(valueSize.x, 46f));
            SceneKit.SetObject(serialized, "_aside", SceneKit.AddNumber(aside, AsideFont, UiPalette.SoftInk));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        private static RecordRace BuildRace(RectTransform canvas, RectTransform content, RecordLane ours, RecordLane theirs)
        {
            Button skip = HudBuilder.CreateSkipArea(content);
            var component = canvas.gameObject.AddComponent<RecordRace>();
            var race = new SerializedObject(component);
            SceneKit.SetObject(race, "_ours", ours);
            SceneKit.SetObject(race, "_theirs", theirs);
            SceneKit.SetObject(race, "_skipArea", skip);
            race.ApplyModifiedPropertiesWithoutUndo();
            skip.gameObject.SetActive(false);
            return component;
        }

        private static void AddSlide(Component target, float fromX, float delay)
        {
            var slide = new SerializedObject(target.gameObject.AddComponent<SlideIn>());
            SceneKit.Find(slide, "_from").vector2Value = new Vector2(fromX, 0f);
            SceneKit.Find(slide, "_delay").floatValue = delay;
            slide.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddPop(Component target, float delay, float from)
        {
            var pop = new SerializedObject(target.gameObject.AddComponent<PopIn>());
            SceneKit.Find(pop, "_delay").floatValue = delay;
            SceneKit.Find(pop, "_from").floatValue = from;
            pop.ApplyModifiedPropertiesWithoutUndo();
        }

        // 어두운 바탕이 깔린 한 화면
        internal static RectTransform Screen(Transform canvas, string name)
        {
            RectTransform screen = SceneKit.CreateRect(canvas, name, Vector2.zero, Vector2.zero, Vector2.zero);
            screen.anchorMax = Vector2.one;
            Image dim = SceneKit.CreateImage(screen, DimName, "SPR_Panel_Dim", Vector2.zero, Vector2.zero, Vector2.zero);
            dim.rectTransform.anchorMax = Vector2.one;
            dim.type = Image.Type.Simple;
            dim.color = new Color(1f, 1f, 1f, DimAlpha);
            return screen;
        }

        internal static Image Card(Transform screen, Vector2 position, Vector2 size)
        {
            Image card = SceneKit.CreateImage(screen, "Card", Panel, Middle, position, size);
            card.gameObject.AddComponent<PopIn>();
            return card;
        }

        /// <summary>카드의 위 가장자리에 올려 두는 장식의 자리. 키가 큰 화면에서 남는 자리에만 보인다 (SpareRoom). reach 는 장식의 키다.</summary>
        internal static RectTransform Topper(RectTransform canvas, Image card, float reach)
        {
            return Spare(canvas, card, "Topper", new Vector2(0.5f, 1f), reach, false);
        }

        /// <summary>카드의 아래 가장자리 밑에 놓는 장식의 자리.</summary>
        internal static RectTransform Footer(RectTransform canvas, Image card, float reach)
        {
            return Spare(canvas, card, "Footer", new Vector2(0.5f, 0f), reach, true);
        }

        /// <summary>장식 하나. 밑변의 가운데가 자리다 (아래 장식은 윗변). 그림의 크기에 배율을 곱한다.</summary>
        internal static Image Decor(RectTransform spot, string group, string sprite, float x, float y, float scale, float tilt = 0f)
        {
            Sprite picture = MakjaViewBuilder.LoadSprite(group, sprite);
            Image decor = SceneKit.CreateImage(spot, sprite, picture, Middle, Vector2.zero, picture.rect.size * scale);
            decor.rectTransform.pivot = new Vector2(0.5f, spot.anchorMin.y > 0.5f ? 0f : 1f);
            decor.rectTransform.anchoredPosition = new Vector2(x, y);
            decor.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            return decor;
        }

        /// <summary>참새 둘. 화면마다 되풀이되는 작은 손님이다.</summary>
        internal static void Sparrows(RectTransform spot, float x, float y)
        {
            Decor(spot, FxGroup, "SPR_Sparrow_Sit", x, y, SparrowScale);
            Decor(spot, FxGroup, "SPR_Sparrow_Hop", x + SparrowGap, y, SparrowScale);
        }

        private static RectTransform Spare(RectTransform canvas, Image card, string name, Vector2 anchor, float reach, bool isBelow)
        {
            RectTransform spot = SceneKit.CreateRect(card.transform, name, anchor, Vector2.zero, Vector2.zero);
            HudBuilder.Group(spot);
            var room = new SerializedObject(spot.gameObject.AddComponent<SpareRoom>());
            SceneKit.SetObject(room, "_fitter", canvas.GetComponent<SafeAreaFitter>());
            SceneKit.SetObject(room, "_canvas", canvas);
            SceneKit.SetObject(room, "_card", card.rectTransform);
            SceneKit.Find(room, "_reach").floatValue = reach;
            SceneKit.Find(room, "_isBelow").boolValue = isBelow;
            room.ApplyModifiedPropertiesWithoutUndo();
            return spot;
        }

        /// <summary>고양이 하나의 자세 그림. 발밑을 축으로 숨을 쉰다.</summary>
        internal static Image Portrait(Transform parent, string cat, CatPose pose, Vector2 position, float size, float breathPhase)
        {
            CatLookAsset look = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(cat)).Look;
            Image image = SceneKit.CreateImage(parent, "Cat_" + cat, look.GetPicture(pose), Middle, position, new Vector2(size, size));
            image.preserveAspect = true;
            image.rectTransform.pivot = new Vector2(0.5f, 0f);
            image.rectTransform.anchoredPosition = position - new Vector2(0f, size * 0.5f);
            var bob = new SerializedObject(image.gameObject.AddComponent<IdleBob>());
            SceneKit.Find(bob, "_phase").floatValue = breathPhase;
            bob.ApplyModifiedPropertiesWithoutUndo();
            return image;
        }

        internal static TextMeshProUGUI Label(
            Transform parent, string name, string key, Vector2 position, Vector2 size, float fontSize, Color color, float minFontSize = MinFont)
        {
            RectTransform rect = SceneKit.CreateRect(parent, name, Middle, position, size);
            return SceneKit.AddLabel(rect, key, fontSize, Mathf.Min(fontSize, minFontSize), color);
        }
    }
}
