using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using TMPro;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 친구와 온라인의 들머리 (`UI_OnlineDoor`, M2 S6b) 를 만든다. 한 카드에 보기가 다섯이고 하나만 켜진다 (OnlinePage):
    /// 처음 안내, 문 (방 만들기와 코드로 들어가기), 코드 적기, 기다림, 탈. 새 그림은 없다: 자유 대전의 카드와 단추, 고양이의 자세 그림을 쓴다.
    /// 코드를 적는 보기는 카드의 위쪽 절반만 쓴다: 기기의 자판이 화면 아래를 덮는다.
    /// </summary>
    internal static class OnlinePageBuilder
    {
        internal const string CanvasName = "UI_OnlineDoor";

        private const float TitleY = 672f;
        private const float CatsY = 430f;
        private const float MainY = -414f;
        private const float BackY = -600f;
        private const float CodeFont = 110f;
        private const float AsideX = 215f;

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Vector2 MainSize = new Vector2(640f, 176f);
        private static readonly Vector2 BackSize = new Vector2(360f, CardBuilder.MinTouch);
        private static readonly Vector2 HalfSize = new Vector2(400f, CardBuilder.MinTouch);
        private static readonly Vector2 LineSize = new Vector2(860f, 150f);

        public static OnlinePage Build(int order)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, order, true);
            Image card = CardBuilder.Card(canvas, Vector2.zero, new Vector2(1000f, 1510f));
            Transform root = card.transform;
            CardBuilder.Label(root, "Title", MakjaStrings.OnlineIntroTitle, new Vector2(0f, TitleY), new Vector2(820f, 104f), CardBuilder.TitleFont * 0.8f, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<OnlinePage>();
            var page = new SerializedObject(component);
            SceneKit.SetObject(page, "_kit", MakjaDataBuilder.LoadRequired<OnlineKitAsset>(MakjaPaths.OnlineKit));
            BuildIntro(root, page);
            BuildDoor(root, page);
            BuildCode(root, page);
            BuildWait(root, page);
            BuildTrouble(root, page);
            SceneKit.SetKeys(
                page, ("_digitsHintKey", MakjaStrings.OnlineCodeDigits), ("_lettersHintKey", MakjaStrings.OnlineCodeLetters), ("_badShapeKey", MakjaStrings.OnlineCodeBad),
                ("_noPasteKey", MakjaStrings.OnlineCodeNoPaste), ("_preparingKey", MakjaStrings.OnlinePreparing), ("_creatingKey", MakjaStrings.OnlineCreating),
                ("_joiningKey", MakjaStrings.OnlineJoining), ("_greetingKey", MakjaStrings.OnlineGreeting));
            SceneKit.SetStrings(page, "_troubleKeys", MakjaStrings.TroubleKeys());
            SceneKit.SetStrings(page, "_nextKeys", MakjaStrings.TroubleNextKeys());
            page.ApplyModifiedPropertiesWithoutUndo();

            // 친구를 만나러 가는 길은 골목의 담 위다
            RectTransform topper = CardBuilder.Topper(canvas, card, 150f);
            CardBuilder.Sparrows(topper, -60f, 0f);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        // 처음 한 번: 온라인이 무엇을 하는지. 세 줄과 단추 하나다.
        private static void BuildIntro(Transform root, SerializedObject page)
        {
            RectTransform view = View(root, "Intro");
            Friends(view, CatPose.Happy, CatPose.Happy);
            CardBuilder.Label(view, "Meet", MakjaStrings.OnlineIntroMeet, new Vector2(0f, 212f), new Vector2(860f, 80f), 60f, UiPalette.Ink);
            Lines(view, "Code", MakjaStrings.OnlineIntroCode, 70f, UiPalette.SoftInk);
            Lines(view, "Save", MakjaStrings.OnlineIntroSave, -110f, UiPalette.SoftInk);
            Button ok = SceneKit.CreateButton(view, "OkButton", MakjaStrings.OnlineIntroOk, CardBuilder.Primary, SoundId.UiTap, Middle, new Vector2(0f, MainY), MainSize, 76f, UiPalette.Ink);
            SceneKit.SetObject(page, "_intro", view.gameObject);
            SceneKit.SetObject(page, "_introButton", ok);
            SceneKit.AddKeyMenu(view, ok, null, ok);
            view.gameObject.SetActive(false);
        }

        private static void BuildDoor(Transform root, SerializedObject page)
        {
            RectTransform view = View(root, "Door");
            Friends(view, CatPose.Stand, CatPose.Stand);
            Lines(view, "Note", MakjaStrings.OnlineDoorNote, 212f, UiPalette.SoftInk);
            Button create = SceneKit.CreateButton(
                view, "CreateButton", MakjaStrings.OnlineCreate, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, 10f), new Vector2(700f, 190f), 80f, UiPalette.Ink);
            Button join = SceneKit.CreateButton(
                view, "JoinButton", MakjaStrings.OnlineJoin, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(0f, -210f), new Vector2(700f, 176f), 70f, UiPalette.Ink);
            Button back = Back(view, "BackButton", BackY);
            SceneKit.SetObject(page, "_door", view.gameObject);
            SceneKit.SetObject(page, "_createButton", create);
            SceneKit.SetObject(page, "_joinButton", join);
            SceneKit.SetObject(page, "_backButton", back);
            SceneKit.AddKeyMenu(view, create, back, create, join, back);
            view.gameObject.SetActive(false);
        }

        // 코드 적기. 모두 카드의 위쪽 절반에 있다: 기기의 자판이 아래를 덮어도 붙여 넣기와 들어가기가 보인다.
        private static void BuildCode(Transform root, SerializedObject page)
        {
            RectTransform view = View(root, "Code");
            CardBuilder.Label(view, "Caption", MakjaStrings.OnlineCodeTitle, new Vector2(0f, 540f), new Vector2(860f, 76f), CardBuilder.BodyFont, UiPalette.Ink);
            TMP_InputField input = CodeField(view, new Vector2(0f, 392f), new Vector2(640f, 180f));

            // 수가 들어가는 글이라 수 없는 글로 만들어 두고 OnlinePage 가 쓴다
            TextMeshProUGUI hint = CardBuilder.Label(
                view, "Hint", MakjaStrings.OnlineCodeNoPaste, new Vector2(0f, 262f), new Vector2(860f, 60f), CardBuilder.SmallFont, UiPalette.SoftInk);
            Button paste = SceneKit.CreateButton(
                view, "PasteButton", MakjaStrings.OnlinePaste, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(-AsideX, 130f), HalfSize, CardBuilder.BodyFont, UiPalette.Ink);
            Button enter = SceneKit.CreateButton(
                view, "EnterButton", MakjaStrings.OnlineEnter, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(AsideX, 130f), HalfSize, 60f, UiPalette.Ink);
            Button back = Back(view, "BackButton", -50f);
            SceneKit.SetObject(page, "_code", view.gameObject);
            SceneKit.SetObject(page, "_codeInput", input);
            SceneKit.SetObject(page, "_codeHint", Text(hint));
            SceneKit.SetObject(page, "_pasteButton", paste);
            SceneKit.SetObject(page, "_enterButton", enter);
            SceneKit.SetObject(page, "_codeBackButton", back);
            SceneKit.AddKeyMenu(view, enter, back, paste, enter, back);
            view.gameObject.SetActive(false);
        }

        // 기다림: 무엇을 기다리는지 한 줄, 그리고 늘 취소
        private static void BuildWait(Transform root, SerializedObject page)
        {
            RectTransform view = View(root, "Wait");
            CardBuilder.Portrait(view, BalanceReport.Hero, CatPose.Walk, new Vector2(0f, 300f), 300f, 0f);
            TextMeshProUGUI line = Lines(view, "Line", MakjaStrings.OnlineCreating, 40f, UiPalette.Ink);
            Button cancel = SceneKit.CreateButton(
                view, "CancelButton", MakjaStrings.OnlineCancel, CardBuilder.Secondary, SoundId.UiBack, Middle, new Vector2(0f, MainY), new Vector2(520f, 160f), 60f, UiPalette.Ink);
            SceneKit.SetObject(page, "_wait", view.gameObject);
            SceneKit.SetObject(page, "_waitLine", Text(line));
            SceneKit.SetObject(page, "_cancelButton", cancel);
            SceneKit.AddKeyMenu(view, null, cancel, cancel);
            view.gameObject.SetActive(false);
        }

        // 탈: 까닭 한 줄, 다음 행동의 큰 단추 (없는 까닭도 있다), 그리고 늘 뒤로
        private static void BuildTrouble(Transform root, SerializedObject page)
        {
            RectTransform view = View(root, "Trouble");
            CardBuilder.Portrait(view, BalanceReport.Hero, CatPose.Sad, new Vector2(0f, 320f), 300f, 0f);
            string[] keys = MakjaStrings.TroubleKeys();
            TextMeshProUGUI line = Lines(view, "Line", keys[keys.Length - 1], 20f, UiPalette.Ink);
            line.rectTransform.sizeDelta = new Vector2(LineSize.x, 220f);
            string[] nexts = MakjaStrings.TroubleNextKeys();
            Button next = SceneKit.CreateButton(view, "NextButton", nexts[nexts.Length - 1], CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, MainY), MainSize, 70f, UiPalette.Ink);
            Button back = Back(view, "BackButton", BackY);
            SceneKit.SetObject(page, "_trouble", view.gameObject);
            SceneKit.SetObject(page, "_troubleLine", Text(line));
            SceneKit.SetObject(page, "_troubleButton", next);
            SceneKit.SetObject(page, "_troubleLabel", next.GetComponentInChildren<LocalizeStringEvent>());
            SceneKit.SetObject(page, "_troubleBackButton", back);
            SceneKit.AddKeyMenu(view, next, back, next, back);
            view.gameObject.SetActive(false);
        }

        private static RectTransform View(Transform root, string name)
        {
            RectTransform view = SceneKit.CreateRect(root, name, Middle, Vector2.zero, Vector2.zero);
            return view;
        }

        // 마주 선 두 고양이: 나와 친구
        private static void Friends(Transform view, CatPose mine, CatPose theirs)
        {
            CardBuilder.Portrait(view, BalanceReport.Hero, mine, new Vector2(-150f, CatsY), 250f, 0f);
            Image friend = CardBuilder.Portrait(view, BalanceReport.Nabi, theirs, new Vector2(150f, CatsY), 250f, 0.5f);
            friend.name = "Friend";
        }

        // 두 줄까지 접히는 글
        private static TextMeshProUGUI Lines(Transform view, string name, string key, float y, Color color)
        {
            TextMeshProUGUI label = CardBuilder.Label(view, name, key, new Vector2(0f, y), LineSize, CardBuilder.BodyFont * 0.9f, color);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Midline;
            return label;
        }

        private static Button Back(Transform view, string name, float y)
        {
            return SceneKit.CreateButton(view, name, MakjaStrings.CupBack, CardBuilder.Secondary, SoundId.UiBack, Middle, new Vector2(0f, y), BackSize, CardBuilder.BodyFont, UiPalette.Ink);
        }

        // 코드를 적는 칸. 글은 사람이 적은 그대로라 표에서 오지 않는다 (숫자와 로마자뿐이다). 무엇을 받을지는 OnlinePage 가 방 서비스의 모양을 보고 정한다.
        private static TMP_InputField CodeField(Transform view, Vector2 position, Vector2 size)
        {
            Image plate = SceneKit.CreateImage(view, "CodeInput", CardBuilder.InnerPanel, Middle, position, size);
            plate.raycastTarget = true;
            RectTransform area = SceneKit.CreateRect(plate.transform, "TextArea", Vector2.zero, Vector2.zero, Vector2.zero);
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(30f, 16f);
            area.offsetMax = new Vector2(-30f, -16f);
            area.gameObject.AddComponent<RectMask2D>();
            RectTransform rect = SceneKit.CreateRect(area, "Number", Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            TextMeshProUGUI text = SceneKit.AddNumber(rect, CodeFont, UiPalette.Ink, TextAlignmentOptions.Center);
            text.text = string.Empty;
            text.characterSpacing = 12f;
            var field = plate.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = area;
            field.textComponent = text;
            field.targetGraphic = plate;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.pointSize = CodeFont;
            field.caretWidth = 4;
            field.customCaretColor = true;
            field.caretColor = UiPalette.Ink;
            field.selectionColor = UiPalette.Mint;
            return field;
        }

        private static LocalizeStringEvent Text(TextMeshProUGUI label)
        {
            return label.GetComponent<LocalizeStringEvent>();
        }
    }
}
