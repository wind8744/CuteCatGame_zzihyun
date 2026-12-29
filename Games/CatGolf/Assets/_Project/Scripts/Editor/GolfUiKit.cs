using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.UI;
using CatGames.UI.SceneBuilding;
using TMPro;

namespace CatGames.CatGolf.Editor
{
    /// <summary>화면의 빌더들이 함께 쓰는 자리, 색, 단추, 글자. 크기와 자리는 390 폭의 화면의 pt 다.</summary>
    internal static class GolfUiKit
    {
        public const float ReferenceWidth = 390f;
        public const float ReferenceHeight = 844f;

        // 그림은 3 px 이 1 pt 다
        public const float ArtScale = 3f;
        public const float ButtonWidth = 150f / ArtScale;
        public const float ButtonHeight = 158f / ArtScale;
        public const float LeastTextSize = 11f;

        /// <summary>누르는 자리의 가장 짧은 변. 가장 작은 화면(640×1136 px)에서 1 pt 가 0.67 pt 로 줄어도 44 pt 가 남는다.</summary>
        public const float LeastTouch = 66f;

        private const float WideTextSize = 21f;
        private const float LeastWideTextSize = 13f;

        // 넓은 단추의 그림은 아래에 두께가 있다. 글자는 윗면의 가운데에 온다.
        private const float WideFaceLift = 2f;

        public static Vector2 Middle => new Vector2(0.5f, 0.5f);
        public static Vector2 Top => new Vector2(0.5f, 1f);
        public static Vector2 Bottom => new Vector2(0.5f, 0f);
        public static Vector2 Left => new Vector2(0f, 0.5f);
        public static Vector2 Right => new Vector2(1f, 0.5f);
        public static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);
        public static Color Dim => new Color32(0x26, 0x20, 0x24, 0xC4);
        public static Color Paper => new Color32(0xFF, 0xF8, 0xE6, 0xFF);
        public static LabelKit Labels => new LabelKit(GameText.TableName, GameText.AssetTableName, GameText.FontKey);

        public static RectTransform CreateCanvas(string name, int order)
        {
            return UiSceneKit.CreateCanvas(name, order, new Vector2(ReferenceWidth, ReferenceHeight));
        }

        /// <summary>창 하나: 화면을 덮는 바탕, 안전 영역 안의 자리(area), 여닫을 때 움직이는 몸(body). 꺼진 채로 둔다: 다 채운 뒤 Hide 를 부른다.</summary>
        public static WindowMotion AddWindow(RectTransform canvas, string name, Color back, out RectTransform area, out RectTransform body)
        {
            RectTransform root = UiSceneKit.CreateFill(canvas, name);
            root.gameObject.AddComponent<Image>().color = back;
            var window = root.gameObject.AddComponent<WindowMotion>();
            area = UiSceneKit.CreateFill(root, "Area");
            body = UiSceneKit.CreateFill(area, "Body");
            SceneFields.Fill(window, ("_body", body));
            return window;
        }

        /// <summary>창의 몸을 남는 자리만큼 키운다 (RoomyArea). 돌려준 자리에 창의 것을 넣고, WindowMotion 이 움직이는 몸도 이것이 된다.</summary>
        /// <param name="height">안에 든 것이 다 들어가는 높이.</param>
        public static RectTransform AddRoom(RectTransform body, float height)
        {
            var roomy = body.gameObject.AddComponent<RoomyArea>();
            RectTransform room = UiSceneKit.CreateRect(body, "Room", Middle, Vector2.zero, new Vector2(ReferenceWidth, height));
            SceneFields.Fill(roomy, ("_room", room));
            var serialized = new SerializedObject(roomy);
            SceneFields.Find(serialized, "_need").vector2Value = new Vector2(ReferenceWidth, height);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return room;
        }

        /// <summary>누르는 자리를 그림보다 넓혀 least 까지 채운다. 그림은 그대로다.</summary>
        /// <param name="down">화면의 위 끝에 붙은 단추가 자리를 아래로 옮기는 거리.</param>
        public static void Reach(Image image, float least = LeastTouch, float down = 0f)
        {
            Vector2 size = image.rectTransform.sizeDelta;
            float wide = Mathf.Min(0f, (size.x - least) * 0.5f);
            float tall = Mathf.Min(0f, (size.y - least) * 0.5f);
            image.raycastPadding = new Vector4(wide, tall - down, wide, tall + down);
        }

        /// <summary>표의 글. 여러 줄로 접히고, 자리에 안 들어가면 줄어든다.</summary>
        public static TMP_Text AddText(RectTransform rect, string key, string preview, float size, TextAlignmentOptions alignment, float leastSize = LeastTextSize)
        {
            TMP_Text text = Labels.AddLabel(rect, key, preview, size, leastSize, Ink);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = alignment;
            return text;
        }

        /// <summary>표의 한 줄짜리 글.</summary>
        public static TMP_Text AddLine(RectTransform rect, string key, string preview, float size, float leastSize = LeastTextSize)
        {
            return Labels.AddLabel(rect, key, preview, size, leastSize, Ink);
        }

        public static LocalizeStringEvent EventOf(TMP_Text label)
        {
            return label.GetComponent<LocalizeStringEvent>();
        }

        public static RectTransform AddPlate(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string art = "SPR_Hud_Plate")
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, size);
            Slice(rect, art);
            return rect;
        }

        /// <summary>늘이는 그림을 깐다.</summary>
        public static Image Slice(RectTransform rect, string art, float grow = 1f)
        {
            Image plate = AddPicture(rect, GolfArtBuilder.Ui(art));
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = ArtScale / grow;
            return plate;
        }

        /// <summary>글자가 든 넓은 단추.</summary>
        public static Button AddWideButton(
            Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, bool isAccent, string key, string preview, GolfSoundId sound, float fontSize = WideTextSize)
        {
            string art = isAccent ? "SPR_WideButton_Accent" : "SPR_WideButton_Plain";
            RectTransform rect = AddPlate(parent, name, anchor, position, size, art + "_Normal");
            Button button = UiSceneKit.AddButton(rect.GetComponent<Image>());
            Reach(rect.GetComponent<Image>());
            SwapWhenPressed(button, art);
            RectTransform label = UiSceneKit.CreateFill(rect, name + "Text");
            label.offsetMin = new Vector2(14f, 6f + WideFaceLift);
            label.offsetMax = new Vector2(-14f, -6f + WideFaceLift);
            AddLine(label, key, preview, fontSize, LeastWideTextSize);
            SceneFields.Fill(rect.gameObject.AddComponent<PressSink>(), ("_content", label));
            AddSound(button, sound);
            return button;
        }

        /// <summary>그림 단추. 누르는 자리는 그림보다 조금 넓다.</summary>
        public static Button AddArtButton(Transform parent, string name, Vector2 anchor, Vector2 position, string art, GolfSoundId sound, float grow = 1f)
        {
            Button button = AddArtButton(parent, name, anchor, position, art, grow);
            AddSound(button, sound);
            return button;
        }

        /// <summary>소리 없는 그림 단추 (소리를 누르는 쪽이 낸다).</summary>
        public static Button AddArtButton(Transform parent, string name, Vector2 anchor, Vector2 position, string art, float grow = 1f)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, new Vector2(ButtonWidth, ButtonHeight) * grow);
            Image image = AddPicture(rect, GolfArtBuilder.Ui(art + "_Normal"));
            Reach(image);
            Button button = UiSceneKit.AddButton(image);
            SwapWhenPressed(button, art);
            return button;
        }

        public static void AddSound(Button button, GolfSoundId sound)
        {
            var player = button.gameObject.AddComponent<ButtonSound>();
            SceneFields.Fill(player, ("_set", Sounds()));
            var serialized = new SerializedObject(player);
            SceneFields.Find(serialized, "_sound").intValue = (int)sound;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static RectTransform AddPicture(Transform parent, string name, string art, Vector2 anchor, Vector2 position, float grow = 1f)
        {
            Sprite sprite = GolfArtBuilder.Ui(art);
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, sprite.rect.size * grow / ArtScale);
            AddPicture(rect, sprite);
            return rect;
        }

        public static Image AddPicture(RectTransform rect, Sprite sprite)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>아틀라스에 없는 큰 그림의 자리. 그림은 화면이 열릴 때 읽는다 (PictureShelf).</summary>
        public static Image AddEmptyPicture(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>도장 하나의 자리: 빈 테두리와 찍힌 도장.</summary>
        public static StampSlot AddStamp(Transform parent, string name, Vector2 position, float size, string art)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, Middle, position, Vector2.one * size);
            Image empty = AddPicture(UiSceneKit.CreateFill(rect, "Empty"), GolfArtBuilder.Ui(art + "_Empty"));
            Image full = AddPicture(UiSceneKit.CreateFill(rect, "Full"), GolfArtBuilder.Ui(art));
            full.enabled = false;
            var stamp = rect.gameObject.AddComponent<StampSlot>();
            SceneFields.Fill(stamp, ("_empty", empty), ("_full", full));
            return stamp;
        }

        /// <summary>발바닥 도장의 자리. 비어 있는 동안 큰 발볼 위에 몇 타에 넣으면 되는지가 적힌다.</summary>
        public static StampSlot AddPaw(Transform parent, string name, Vector2 position, float size)
        {
            // 그림(120 px)에서 큰 발볼의 가운데는 그림의 가운데보다 11 px 아래다
            const float PadDrop = 11f / 120f;
            const float DigitPart = 0.5f;
            const float LeastDigit = 14f;
            StampSlot stamp = AddStamp(parent, name, position, size, "SPR_Stamp_Paw");
            RectTransform place = UiSceneKit.CreateRect(stamp.transform, "Target", Middle, new Vector2(0f, -PadDrop * size), Vector2.one * size * 0.75f);
            TMP_Text target = Labels.AddNumber(place, GolfStrings.KoreanCode, Mathf.Max(LeastDigit, size * DigitPart), Ink);
            target.enabled = false;
            SceneFields.Fill(stamp, ("_target", target));
            return stamp;
        }

        /// <summary>여럿 가운데 하나를 고르는 단추. rect 의 그림이 바탕이다.</summary>
        /// <param name="hasSound">false 면 소리를 고르는 쪽이 낸다.</param>
        public static ChoiceButton AddChoice(RectTransform rect, string plain, string chosen, float lift, bool hasSound = true)
        {
            Image plate = rect.GetComponent<Image>();
            Button button = UiSceneKit.AddButton(plate);
            if (hasSound) AddSound(button, GolfSoundId.UiTap);
            var choice = rect.gameObject.AddComponent<ChoiceButton>();
            SceneFields.Fill(choice, ("_plate", plate), ("_plain", GolfArtBuilder.Ui(plain)), ("_chosen", GolfArtBuilder.Ui(chosen)));
            SetNumber(choice, "_lift", lift);
            return choice;
        }

        /// <summary>새로 얻은 것을 말하는 딱지 둘. 번갈아 쓴다.</summary>
        /// <param name="step">둘째 딱지가 첫째에서 떨어진 자리.</param>
        /// <param name="height">딱지의 높이.</param>
        public static NewsTag AddNews(Transform parent, Vector2 anchor, Vector2 position, Vector2 step, float height)
        {
            RectTransform root = UiSceneKit.CreateRect(parent, "NewsTag", anchor, position, new Vector2(306f, height));
            var tag = root.gameObject.AddComponent<NewsTag>();
            SceneFields.Fill(
                tag,
                ("_best", GolfArtBuilder.Ui("SPR_Stamp_Flag")),
                ("_rule", GolfArtBuilder.Ui("SPR_BookButton_Normal")),
                ("_daily", GolfArtBuilder.Ui("SPR_DailyButton_Normal")),
                ("_sounds", Sounds()));
            SceneFields.FillArray(tag, "_balls", BallIcons());
            SceneFields.FillArray(tag, "_rows", AddNewsRow(root, "NewsRow1", Vector2.zero, height), AddNewsRow(root, "NewsRow2", step, height));
            return tag;
        }

        private static NewsRow AddNewsRow(RectTransform parent, string name, Vector2 position, float height)
        {
            const float IconGap = 5f;
            RectTransform plate = AddPlate(parent, name, Middle, position, new Vector2(306f, height));
            Image icon = AddPicture(UiSceneKit.CreateRect(plate, "NewsIcon", Left, new Vector2(28f, 0f), Vector2.one * (height - 2f * IconGap)), GolfArtBuilder.Ui("SPR_Stamp_Flag"));
            icon.preserveAspect = true;
            TMP_Text line = AddLine(UiSceneKit.CreateRect(plate, "NewsLine", Middle, new Vector2(18f, 0f), new Vector2(246f, 30f)), GameText.NewsRule, "규칙서에 부칙이 늘었다", 18f);
            var row = plate.gameObject.AddComponent<NewsRow>();
            var group = plate.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            SceneFields.Fill(row, ("_icon", icon), ("_line", EventOf(line)));
            return row;
        }

        /// <summary>공마다의 그림. BallKind 의 차례다.</summary>
        public static Object[] BallIcons()
        {
            return System.Array.ConvertAll(System.Enum.GetNames(typeof(Data.BallKind)), ball => (Object)GolfArtBuilder.Ui("SPR_BallIcon_" + ball));
        }

        /// <summary>홀마다의 작은 배치 그림. 첫 홀부터다.</summary>
        public static Object[] Maps()
        {
            var maps = new Object[Data.HoleNumbers.Last];
            for (int i = 0; i < maps.Length; i++) maps[i] = GolfArtBuilder.Ui("SPR_Mini_" + (i + 1).ToString("00"));
            return maps;
        }

        /// <summary>오늘의 홀의 작은 배치 그림. 목록이 도는 차례다. 티와 컵이 바탕 홀과 달라 Maps 를 쓰지 않는다.</summary>
        public static Object[] DailyMaps()
        {
            var maps = new Object[GolfArtBuilder.Load<Data.DailySetAsset>(GolfPaths.DailySet).Count];
            for (int i = 0; i < maps.Length; i++) maps[i] = GolfArtBuilder.Ui("SPR_DailyMini_" + (i + 1).ToString("00"));
            return maps;
        }

        public static void SetNumber(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            SceneFields.Find(serialized, field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static SoundSetAsset Sounds()
        {
            return GolfArtBuilder.Load<SoundSetAsset>(GolfPaths.SoundSet);
        }

        private static void SwapWhenPressed(Button button, string art)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = GolfArtBuilder.Ui(art + "_Pressed") };
        }
    }
}
