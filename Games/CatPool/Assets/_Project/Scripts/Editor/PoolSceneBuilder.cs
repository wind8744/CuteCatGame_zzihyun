using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.UI;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatPool.Editor
{
    /// <summary>Boot, Title, Game 씬을 다시 만든다. 씬에서 손으로 고친 것은 남지 않는다. 크기와 자리는 390 폭의 화면의 pt 다. 화면의 모양은 전부 임시다.</summary>
    internal static class PoolSceneBuilder
    {
        private const float ReferenceWidth = 390f;
        private const float ReferenceHeight = 844f;

        // 그림은 3 px 이 1 pt 다
        private const float ArtScale = 3f;
        private const float NameSize = 46f;
        private const float ButtonTextSize = 25f;
        private const float LeastTextSize = 13f;
        private const string ButtonArt = "SPR_Button_Plain";

        internal static Color Background => new Color32(0xF3, 0xEC, 0xDD, 0xFF);
        private static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);
        private static Vector2 Middle => new Vector2(0.5f, 0.5f);
        private static LabelKit Labels => new LabelKit(GameText.TableName, GameText.AssetTableName, GameText.FontKey);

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
            RectTransform content = AddScreen("UI_Title");
            RectTransform name = UiSceneKit.CreateRect(content, "GameName", Middle, new Vector2(0f, 150f), new Vector2(340f, 80f));
            Labels.AddLabel(name, GameText.TitleName, GameName.Korean, NameSize, LeastTextSize, Ink);
            Button start = AddButton(content, "StartButton", Middle, new Vector2(0f, -120f), new Vector2(220f, 72f), GameText.TitleStart, "시작");
            SceneFields.Fill(new GameObject(nameof(TitleScreen)).AddComponent<TitleScreen>(), ("_start", start));
            UiSceneKit.Save(scene);
        }

        private static void BuildGame()
        {
            Scene scene = UiSceneKit.OpenEmptied(PoolPaths.GameScene, PoolPaths.TemplateScene, Background, out _);
            RectTransform content = AddScreen("UI_Game");
            Button back = AddButton(content, "BackButton", new Vector2(0f, 1f), new Vector2(82f, -45f), new Vector2(140f, 66f), GameText.GameBack, "돌아가기");
            SceneFields.Fill(new GameObject(nameof(GameScreen)).AddComponent<GameScreen>(), ("_back", back));
            UiSceneKit.Save(scene);
        }

        // 입력을 듣는 캔버스 하나. 돌려준 자리는 안전 영역 안이다.
        private static RectTransform AddScreen(string name)
        {
            UiSceneKit.CreateEventSystem(PoolPaths.UiActions);
            RectTransform canvas = UiSceneKit.CreateCanvas(name, 0, new Vector2(ReferenceWidth, ReferenceHeight));
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            UiSceneKit.FitSafeArea(canvas, content);
            return content;
        }

        private static Button AddButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string key, string preview)
        {
            const float Margin = 14f;
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, size);
            var plate = rect.gameObject.AddComponent<Image>();
            plate.sprite = PoolArtBuilder.Ui(ButtonArt);
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = ArtScale;
            RectTransform label = UiSceneKit.CreateFill(rect, name + "Text");
            label.offsetMin = Vector2.one * Margin;
            label.offsetMax = Vector2.one * -Margin;
            Labels.AddLabel(label, key, preview, ButtonTextSize, LeastTextSize, Ink);
            return UiSceneKit.AddButton(plate);
        }
    }
}
