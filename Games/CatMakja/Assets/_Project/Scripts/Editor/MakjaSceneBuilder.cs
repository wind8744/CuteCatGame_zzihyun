using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.UI;
using CatGames.CatMakja.View;
using CatGames.UI;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// Boot, Title, Game 씬의 내용을 만든다. Title 은 임시 배치고 (로고와 그림은 S3 뒤), Game 은 진짜 그림의 판에 결과 단추를 더한 것이다.
    /// 캔버스의 길이는 기준 1080×1920 의 단위다. 가장 작은 폰(750×1334)에서 1 단위가 0.35 pt 라 누르는 것의 높이는 128 이상이다 (44 pt).
    /// </summary>
    public static class MakjaSceneBuilder
    {
        internal const string BootstrapName = "GameBootstrap";
        internal const string TitleCanvasName = "UI_Title";
        internal const string SessionName = "GameSession";
        internal const string ResultCanvasName = "UI_Result";
        internal const string LanguageButtonPrefix = "LanguageButton_";

        private const string NameLabelName = "NameLabel";
        private const string StartButtonName = "StartButton";
        private const string ContentName = "Content";
        private const string RematchButtonName = "RematchButton";
        private const string TitleButtonName = "TitleButton";
        private const int ResultSortingOrder = 10;

        private const float NameFontSize = 220f;
        private const float NameMinFontSize = 110f;
        private const float StartFontSize = 92f;
        private const float LanguageFontSize = 56f;
        private const float ResultFontSize = 64f;

        private const float LanguageGap = 40f;
        private const float LanguageBottom = 130f;

        private static readonly Color32 Cream = new Color32(255, 240, 218, 255);
        private static readonly Color32 Brown = new Color32(96, 70, 52, 255);
        private static readonly Color32 Coral = new Color32(255, 172, 140, 255);
        private static readonly Color32 Paper = new Color32(255, 252, 245, 255);
        private static readonly Color32 Mint = new Color32(184, 230, 196, 255);

        private static readonly Vector2 NameAnchor = new Vector2(0.5f, 0.7f);
        private static readonly Vector2 NameSize = new Vector2(980f, 280f);
        private static readonly Vector2 StartAnchor = new Vector2(0.5f, 0.36f);
        private static readonly Vector2 StartSize = new Vector2(620f, 190f);
        private static readonly Vector2 LanguageSize = new Vector2(340f, 136f);
        private static readonly Vector2 ResultButtonSize = new Vector2(560f, 130f);

        // 임시 HUD 의 결과 카드(아랫변 −80)와 엄지 자리(노치 폰에서 −425 부터) 사이에 든다. 밀치던 엄지가 바로 누르지 않는다 (LayoutTests).
        private static readonly Vector2 RematchPosition = new Vector2(0f, -165f);
        private static readonly Vector2 ToTitlePosition = new Vector2(0f, -315f);

        [MenuItem("CatGames/Makja/Build Game Scenes (overwrites)")]
        public static void Build()
        {
            BuildBoot();
            BuildTitle();
            BuildGame();
            ProjectSetup.RegisterBuildScenes();
        }

        private static void BuildBoot()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.BootScene, Cream, out _);
            new GameObject(BootstrapName, typeof(GameBootstrap));
            SceneKit.Save(scene);
        }

        private static void BuildTitle()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.TitleScene, Cream, out _);
            RectTransform canvas = SceneKit.CreateCanvas(TitleCanvasName, 0, true);

            RectTransform nameLabel = SceneKit.CreateRect(canvas, NameLabelName, NameAnchor, Vector2.zero, NameSize);
            SceneKit.AddLabel(nameLabel, MakjaStrings.TitleName, NameFontSize, NameMinFontSize, Brown);

            Button start = SceneKit.CreateButton(
                canvas, StartButtonName, MakjaStrings.TitleStart, StartAnchor, Vector2.zero, StartSize, StartFontSize, Coral, Brown);

            string[] codes = MakjaStrings.LocaleCodes();
            var languages = new Button[codes.Length];
            float step = LanguageSize.x + LanguageGap;
            for (int i = 0; i < codes.Length; i++)
            {
                var position = new Vector2((i - (codes.Length - 1) * 0.5f) * step, LanguageBottom);
                languages[i] = SceneKit.CreateButton(
                    canvas, LanguageButtonPrefix + codes[i], MakjaStrings.LanguagePrefix + codes[i],
                    new Vector2(0.5f, 0f), position, LanguageSize, LanguageFontSize, Paper, Brown, codes[i]);
            }

            var screen = new SerializedObject(canvas.gameObject.AddComponent<TitleScreen>());
            SceneKit.SetObject(screen, "_startButton", start);
            screen.ApplyModifiedPropertiesWithoutUndo();

            var picker = new SerializedObject(canvas.gameObject.AddComponent<LanguagePicker>());
            SceneKit.SetObjects(picker, "_buttons", languages);
            SerializedProperty localeCodes = SceneKit.Find(picker, "_localeCodes");
            localeCodes.arraySize = codes.Length;
            for (int i = 0; i < codes.Length; i++)
            {
                localeCodes.GetArrayElementAtIndex(i).stringValue = codes[i];
            }

            SceneKit.Find(picker, "_idleColor").colorValue = Paper;
            SceneKit.Find(picker, "_pickedColor").colorValue = Mint;
            picker.ApplyModifiedPropertiesWithoutUndo();

            FitAllChildren(canvas);

            SceneKit.CreateEventSystem();
            SceneKit.Save(scene);
        }

        private static void BuildGame()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.GameScene, Color.black, out Camera camera);
            MapAsset map = MakjaDataBuilder.LoadRequired<MapAsset>(MakjaPaths.MapAlley);
            camera.backgroundColor = map.OutsideColor;

            var session = new SerializedObject(new GameObject(SessionName).AddComponent<GameSession>());
            SceneKit.SetObject(session, "_match", ProtoSceneBuilder.AddMatch(camera, out PaintedMatchView view));
            session.ApplyModifiedPropertiesWithoutUndo();

            var painted = new SerializedObject(view);
            SceneKit.SetObject(painted, "_map", map);
            SceneKit.SetObject(painted, "_art", MakjaDataBuilder.LoadRequired<MatchArtAsset>(MakjaPaths.MatchArt));
            SceneKit.SetObject(painted, "_catPrefab", MakjaDataBuilder.LoadRequired<CatView>(MakjaPaths.MatchCatPrefab));
            painted.ApplyModifiedPropertiesWithoutUndo();

            // 임시 HUD 와 같은 배율이라 결과 카드 바로 아래에 놓인다
            RectTransform canvas = SceneKit.CreateCanvas(ResultCanvasName, ResultSortingOrder, false);
            RectTransform content = SceneKit.CreateRect(canvas, ContentName, Vector2.zero, Vector2.zero, Vector2.zero);
            content.anchorMax = Vector2.one;
            Button rematch = CreateResultButton(content, RematchButtonName, MakjaStrings.ResultRematch, RematchPosition, Coral);
            Button toTitle = CreateResultButton(content, TitleButtonName, MakjaStrings.ResultToTitle, ToTitlePosition, Paper);

            var panel = new SerializedObject(canvas.gameObject.AddComponent<ResultPanel>());
            SceneKit.SetObject(panel, "_content", content.gameObject);
            SceneKit.SetObject(panel, "_rematchButton", rematch);
            SceneKit.SetObject(panel, "_titleButton", toTitle);
            panel.ApplyModifiedPropertiesWithoutUndo();
            FitAllChildren(canvas);
            content.gameObject.SetActive(false);
            SceneKit.Save(scene);
        }

        private static Button CreateResultButton(Transform parent, string name, string key, Vector2 position, Color fill)
        {
            return SceneKit.CreateButton(
                parent, name, key, new Vector2(0.5f, 0.5f), position, ResultButtonSize, ResultFontSize, fill, Brown);
        }

        private static void FitAllChildren(RectTransform canvas)
        {
            var targets = new Object[canvas.childCount];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = canvas.GetChild(i);
            }

            var fitter = new SerializedObject(canvas.GetComponent<SafeAreaFitter>());
            SceneKit.SetObjects(fitter, "_targets", targets);
            fitter.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
