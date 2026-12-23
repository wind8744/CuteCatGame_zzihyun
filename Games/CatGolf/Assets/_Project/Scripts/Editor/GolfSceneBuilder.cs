using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.UI;
using CatGames.CatGolf.View;
using CatGames.UI.SceneBuilding;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Editor
{
    /// <summary>Boot, Title, Game 씬을 다시 만든다. 씬에서 손으로 고친 것은 남지 않는다.</summary>
    internal static class GolfSceneBuilder
    {
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // 폰의 크기 (pt). 단추의 띠는 화면의 위아래 끝에 붙는다.
        private const float ReferenceWidth = 390f;
        private const float ReferenceHeight = 844f;
        private const float Side = 30f;
        private const float ButtonGap = 58f;
        private const float ButtonSize = 52f;
        private const float BottomLine = 46f;
        private const float TopLine = -58f;
        private const float NumberSize = 34f;
        private const float NameSize = 24f;
        private const float LeastNameSize = 14f;
        private const float GameNameSize = 64f;
        private const float StartSize = 30f;
        private const float LeastStartSize = 18f;

        private static Vector2 Middle => new Vector2(0.5f, 0.5f);
        private static Color Background => new Color32(0x2F, 0x4F, 0x47, 0xFF);
        private static Color ButtonShade => new Color(0f, 0f, 0f, 0.28f);
        private static LabelKit Labels => new LabelKit(GameText.TableName, GameText.AssetTableName, GameText.FontKey);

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
            Scene scene = UiSceneKit.OpenEmptied(GolfPaths.TitleScene, GolfPaths.TemplateScene, Background, out _);
            UiSceneKit.CreateEventSystem(GolfPaths.UiActions);
            RectTransform canvas = UiSceneKit.CreateCanvas("UI_Title", 0, new Vector2(ReferenceWidth, ReferenceHeight));
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            RectTransform name = UiSceneKit.CreateRect(content, "Name", Middle, new Vector2(0f, 170f), new Vector2(340f, 90f));
            Labels.AddLabel(name, GolfStrings.TitleName, GameName.Korean, GameNameSize, NumberSize, Color.white);

            Button start = AddButton(content, "StartButton", Middle, new Vector2(0f, -190f), new Vector2(200f, 64f));
            RectTransform label = UiSceneKit.CreateFill(start.transform, "Label");
            Labels.AddLabel(label, GolfStrings.TitleStart, "시작", StartSize, LeastStartSize, Color.white);
            UiSceneKit.FitSafeArea(canvas, content);

            var title = new GameObject(nameof(TitleScreen)).AddComponent<TitleScreen>();
            SceneFields.Fill(title, ("_start", start));
            UiSceneKit.Save(scene);
        }

        private static void BuildGame()
        {
            Scene scene = UiSceneKit.OpenEmptied(GolfPaths.GameScene, GolfPaths.TemplateScene, Background, out Camera camera);
            if (!camera.TryGetComponent(out HoleFraming framing)) framing = camera.gameObject.AddComponent<HoleFraming>();
            UiSceneKit.CreateEventSystem(GolfPaths.UiActions);

            RectTransform canvas = UiSceneKit.CreateCanvas("UI_Hole", 0, new Vector2(ReferenceWidth, ReferenceHeight));
            RectTransform padRect = UiSceneKit.CreateFill(canvas, "AimPad");
            padRect.gameObject.AddComponent<Image>().color = Color.clear;
            var pad = padRect.gameObject.AddComponent<AimPad>();
            HoleHud hud = AddHud(UiSceneKit.CreateFill(canvas, "Hud"));
            UiSceneKit.FitSafeArea(canvas, (RectTransform)hud.transform);

            // 씬을 연 뒤에 불러온다: 열면 앞서 불러온 참조가 무효가 된다
            var feel = Load<FeelSettingsAsset>(GolfPaths.FeelSettings);
            var runner = new GameObject(nameof(HoleRunner)).AddComponent<HoleRunner>();
            SceneFields.Fill(runner, ("_tuning", Load<ShotTuningAsset>(GolfPaths.ShotTuning)), ("_feel", feel), ("_pad", pad));
            var view = new GameObject(nameof(ShapeHoleView)).AddComponent<ShapeHoleView>();
            SceneFields.Fill(view, ("_runner", runner), ("_pad", pad), ("_framing", framing), ("_feel", feel), ("_material", Load<Material>(UnlitMaterial)));
            var game = new GameObject(nameof(GameScreen)).AddComponent<GameScreen>();
            SceneFields.Fill(game, ("_runner", runner), ("_hud", hud));
            UiSceneKit.Save(scene);
        }

        private static HoleHud AddHud(RectTransform root)
        {
            var topLeft = new Vector2(0f, 1f);
            var topRight = Vector2.one;
            var bottomLeft = Vector2.zero;
            var bottomRight = new Vector2(1f, 0f);
            var numberBox = new Vector2(56f, 44f);
            Vector2 button = Vector2.one * ButtonSize;

            RectTransform holeIcon = UiSceneKit.CreateRect(root, "HoleIcon", topLeft, new Vector2(Side, TopLine), Vector2.one * 30f);
            TMP_Text hole = Labels.AddNumber(
                UiSceneKit.CreateRect(root, "HoleNumber", topLeft, new Vector2(Side + 42f, TopLine), numberBox), GolfStrings.KoreanCode, NumberSize, Color.white);
            TMP_Text name = Labels.AddLabel(
                UiSceneKit.CreateRect(root, "HoleName", new Vector2(0.5f, 1f), new Vector2(-2f, TopLine), new Vector2(162f, 44f)),
                GameText.HoleName(HoleNumbers.First), "첫 톡", NameSize, LeastNameSize, Color.white);
            RectTransform strokeIcon = UiSceneKit.CreateRect(root, "StrokeIcon", topRight, new Vector2(-Side - 64f, TopLine), Vector2.one * 24f);
            TMP_Text strokes = Labels.AddNumber(
                UiSceneKit.CreateRect(root, "Strokes", topRight, new Vector2(-Side - 16f, TopLine), new Vector2(70f, 44f)), GolfStrings.KoreanCode, NumberSize, Color.white);

            Button previous = AddButton(root, "PreviousButton", bottomLeft, new Vector2(Side, BottomLine), button);
            Button next = AddButton(root, "NextButton", bottomLeft, new Vector2(Side + ButtonGap, BottomLine), button);
            RectTransform paw = UiSceneKit.CreateRect(root, "PounceLeft", new Vector2(0.5f, 0f), new Vector2(0f, BottomLine), Vector2.one * 40f);
            Button slow = AddButton(root, "SlowButton", bottomRight, new Vector2(-Side - ButtonGap, BottomLine), button);
            Button restart = AddButton(root, "RestartButton", bottomRight, new Vector2(-Side, BottomLine), button);
            RectTransform suspended = UiSceneKit.CreateRect(root, "Suspended", Middle, Vector2.zero, Vector2.one * 90f);

            var hud = root.gameObject.AddComponent<HoleHud>();
            SceneFields.Fill(
                hud,
                ("_hole", hole),
                ("_strokes", strokes),
                ("_name", name.GetComponent<LocalizeStringEvent>()),
                ("_previous", previous),
                ("_next", next),
                ("_slow", slow),
                ("_restart", restart),
                ("_slowGroup", slow.gameObject.AddComponent<CanvasGroup>()),
                ("_pounceLeft", paw.gameObject.AddComponent<CanvasGroup>()),
                ("_suspended", suspended.gameObject));
            var art = root.gameObject.AddComponent<ShapeHudArt>();
            SceneFields.Fill(
                art,
                ("_holeIcon", holeIcon),
                ("_strokeIcon", strokeIcon),
                ("_previous", previous.transform),
                ("_next", next.transform),
                ("_slow", slow.transform),
                ("_restart", restart.transform),
                ("_pounceLeft", paw),
                ("_suspended", suspended));
            return hud;
        }

        private static Button AddButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var plate = UiSceneKit.CreateRect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            plate.color = ButtonShade;
            return UiSceneKit.AddButton(plate);
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException("에셋이 없다: " + path);
        }
    }
}
