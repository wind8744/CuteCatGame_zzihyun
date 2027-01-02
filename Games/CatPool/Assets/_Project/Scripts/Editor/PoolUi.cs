using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.UI.SceneBuilding;
using TMPro;

namespace CatGames.CatPool.Editor
{
    /// <summary>화면을 짜는 조각: 단추, 판, 그림, 글. 크기와 자리는 pt 다.</summary>
    internal static class PoolUi
    {
        internal const float LeastTextSize = 13f;
        private const float ButtonTextSize = 25f;

        // 그림은 3 px 이 1 pt 다
        private const float ArtScale = 3f;
        private const string ButtonArt = "SPR_Button_Plain";

        internal static Vector2 Middle => new Vector2(0.5f, 0.5f);
        internal static Color Ink => PoolPalette.Ink;
        internal static LabelKit Labels => new LabelKit(GameText.TableName, GameText.AssetTableName, GameText.FontKey);

        internal static RectTransform AddPlate(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, out Image plate)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, size);
            plate = rect.gameObject.AddComponent<Image>();
            plate.sprite = PoolArtBuilder.Ui(ButtonArt);
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = ArtScale;
            return rect;
        }

        internal static Button AddButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string key, string preview, float textSize = ButtonTextSize)
        {
            const float Side = 9f;
            RectTransform rect = AddPlate(parent, name, anchor, position, size, out Image plate);
            RectTransform label = UiSceneKit.CreateFill(rect, name + "Text");
            label.offsetMin = Vector2.one * Side;
            label.offsetMax = Vector2.one * -Side;
            Labels.AddLabel(label, key, preview, textSize, LeastTextSize, Ink);
            return UiSceneKit.AddButton(plate);
        }

        /// <summary>누름을 받지 않는 그림.</summary>
        internal static Image AddImage(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite, Color color)
        {
            var image = UiSceneKit.CreateRect(parent, name, Middle, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>표의 글이 드는 한 줄.</summary>
        internal static TMP_Text AddLabel(Transform parent, string name, Vector2 position, Vector2 size, string key, string preview, float textSize)
        {
            return Labels.AddLabel(UiSceneKit.CreateRect(parent, name, Middle, position, size), key, preview, textSize, LeastTextSize, Ink);
        }

        /// <summary>코드가 채우는 한 줄. 글꼴은 지금 언어의 것이다.</summary>
        internal static TMP_Text AddLine(RectTransform rect, float textSize, Color color)
        {
            TextMeshProUGUI line = Labels.AddNumber(rect, null, textSize, color);
            line.text = string.Empty;
            line.enableAutoSizing = true;
            line.fontSizeMin = LeastTextSize;
            line.fontSizeMax = textSize;
            return line;
        }

        internal static TMP_Text AddLine(Transform parent, string name, Vector2 position, Vector2 size, float textSize)
        {
            return AddLine(UiSceneKit.CreateRect(parent, name, Middle, position, size), textSize, Ink);
        }

        /// <summary>두 번째 톡을 막는 것. 화면 하나의 뿌리에 붙인다.</summary>
        internal static TapGuard AddGuard(RectTransform root)
        {
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var guard = root.gameObject.AddComponent<TapGuard>();
            SceneFields.Fill(guard, ("_group", group));
            return guard;
        }

        /// <summary>보이는 단추끼리 그 폭을 나눠 갖는 줄.</summary>
        internal static RectTransform AddRow(Transform parent, string name, Vector2 position, Vector2 size)
        {
            const float Gap = 8f;
            RectTransform row = UiSceneKit.CreateRect(parent, name, Middle, position, size);
            var group = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = Gap;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = true;
            return row;
        }

        /// <summary>화면의 으뜸 단추의 바탕: 여기를 누르면 놀이가 이어진다.</summary>
        internal static Color Accent => new Color32(0xFF, 0xBE, 0x73, 0xFF);

        internal static Button Stress(Button button)
        {
            button.image.color = Accent;
            return button;
        }

        /// <summary>타이틀과 같은 가게의 벽과 굽도리와 마루. 상자를 넘쳐 화면 끝까지 간다. 상자의 맨 먼저 놓는다.</summary>
        internal static void AddShop(Transform box)
        {
            const float Wide = 1400f;
            const float Tall = 1100f;
            const float FloorTop = -257f;
            const float BaseHeight = 14f;
            AddTiled(box, "Wall", new Vector2(0f, FloorTop + Tall * 0.5f), new Vector2(Wide, Tall), PoolArtBuilder.Art("Title", "Title_Wall"));
            AddTiled(box, "Floor", new Vector2(0f, FloorTop - Tall * 0.5f), new Vector2(Wide, Tall), PoolArtBuilder.Art("Room", "Room_Floor"));
            AddTiled(box, "Base", new Vector2(0f, FloorTop + BaseHeight * 0.5f), new Vector2(Wide, BaseHeight), PoolArtBuilder.Art("Title", "Title_Base"));
        }

        internal static Image AddTiled(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite)
        {
            Image image = AddImage(parent, name, position, size, sprite, Color.white);
            image.type = Image.Type.Tiled;
            return image;
        }

        internal static RectTransform AddFitBox(Transform parent, string name, Vector2 size)
        {
            RectTransform box = UiSceneKit.CreateRect(parent, name, Middle, Vector2.zero, size);
            box.gameObject.AddComponent<UI.FitBox>();
            return box;
        }
    }
}
