using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using TMPro;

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
        private static readonly Vector2 ResultOffset = new Vector2(0f, 90f);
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

        private static Image BuildLineup(RectTransform screen)
        {
            Image card = Card(screen, new Vector2(0f, 60f), new Vector2(960f, 1330f));
            Label(card.transform, "Title", MakjaStrings.CardLineup, new Vector2(0f, 555f), new Vector2(800f, 120f), TitleFont * 0.85f, UiPalette.Ink);
            Team(card.transform, "Them", MakjaStrings.HudThem, 270f, UiPalette.EnemyFill, BalanceReport.Nabi, BalanceReport.Mochi);
            Team(card.transform, "Us", MakjaStrings.HudUs, -222f, UiPalette.AllyFill, BalanceReport.Hero, BalanceReport.Kkami);
            Image versus = SceneKit.CreateImage(
                card.transform, "Versus", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_WordSticker_Burst"), Middle, new Vector2(0f, 24f), new Vector2(270f, 180f));
            Label(versus.transform, "Label", MakjaStrings.CardVersus, Vector2.zero, new Vector2(150f, 90f), 80f, UiPalette.Ink);
            Label(card.transform, "First", MakjaStrings.CardWeFirst, new Vector2(0f, -550f), new Vector2(800f, 80f), BodyFont, UiPalette.Ink);
            return card;
        }

        private static void Team(Transform parent, string name, string teamKey, float y, Color fill, string first, string second)
        {
            Image box = SceneKit.CreateImage(parent, name, InnerPanel, Middle, new Vector2(0f, y), new Vector2(820f, 460f));
            box.color = fill;
            Label(box.transform, "Team", teamKey, new Vector2(-330f, 185f), new Vector2(140f, 64f), SmallFont, UiPalette.SoftInk);
            Member(box.transform, first, -190f);
            Member(box.transform, second, 190f);
        }

        private static void Member(Transform parent, string cat, float x)
        {
            Portrait(parent, cat, CatPose.Stand, new Vector2(x, 40f), 330f, x * 0.001f);
            Label(parent, "Name_" + cat, MakjaStrings.CatPrefix + cat, new Vector2(x, -176f), new Vector2(340f, 70f), BodyFont, UiPalette.Ink);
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
