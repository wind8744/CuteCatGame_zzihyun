using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using CatGames.CatMakja.View;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// Boot, Title, Game 씬의 내용을 만든다. Title 은 로고와 고양이, 시작과 언어 단추이고, Game 은 진짜 그림의 판에 HUD(HudBuilder)와 창들(CardBuilder), 소리와 진동을 더한 것이다.
    /// 캔버스의 길이는 기준 1080×1920 의 단위다. 가장 작은 폰(750×1334)에서 1 단위가 0.35 pt 라 누르는 것의 높이는 128 이상이다 (44 pt).
    /// </summary>
    public static class MakjaSceneBuilder
    {
        internal const string BootstrapName = "GameBootstrap";
        internal const string TitleCanvasName = "UI_Title";
        internal const string SessionName = "GameSession";
        internal const string LanguageButtonPrefix = "LanguageButton_";

        private const string NameLabelName = "NameLabel";
        private const string LogoName = "Logo";
        private const string StartButtonName = "StartButton";
        private const string LogoGroup = "Logo";
        private const string LogoSprite = "SPR_Logo_Ko";
        private const float NameFontSize = 200f;
        private const float NameMinFontSize = 100f;
        private const float StartFontSize = 96f;
        private const float LanguageFontSize = 54f;
        private const float LanguageGap = 40f;
        private const float LanguageBottom = 110f;
        private const float LogoWidth = 900f;
        private const string BackdropName = "Backdrop";
        private const float HorizonY = 0.49f;
        private const float WallHeight = 220f;
        private const float WallOverhang = 40f;
        private const float PropDrop = 26f;

        private static readonly Vector2 NameAnchor = new Vector2(0.5f, 0.735f);
        private static readonly Vector2 NameSize = new Vector2(840f, 280f);
        private static readonly Vector2 CatsAnchor = new Vector2(0.5f, 0.42f);
        private static readonly Vector2 StartAnchor = new Vector2(0.5f, 0.215f);
        private static readonly Vector2 StartSize = new Vector2(640f, 200f);
        private static readonly Vector2 LanguageSize = new Vector2(340f, 140f);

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
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.BootScene, UiPalette.Cream, out _);
            new GameObject(BootstrapName, typeof(GameBootstrap));
            SceneKit.Save(scene);
        }

        private static void BuildTitle()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.TitleScene, UiPalette.Cream, out _);
            RectTransform canvas = SceneKit.CreateCanvas(TitleCanvasName, 0, true);
            BuildBackdrop(canvas);

            Sprite logoSprite = MakjaViewBuilder.LoadSprite(LogoGroup, LogoSprite);
            float logoHeight = LogoWidth * logoSprite.rect.height / logoSprite.rect.width;
            Image logo = SceneKit.CreateImage(canvas, LogoName, logoSprite, NameAnchor, Vector2.zero, new Vector2(LogoWidth, logoHeight));
            logo.gameObject.AddComponent<PopIn>();
            RectTransform nameLabel = SceneKit.CreateRect(canvas, NameLabelName, NameAnchor, Vector2.zero, NameSize);
            SceneKit.AddLabel(nameLabel, MakjaStrings.TitleName, NameFontSize, NameMinFontSize, UiPalette.Ink);

            RectTransform cats = SceneKit.CreateRect(canvas, "Cats", CatsAnchor, Vector2.zero, Vector2.zero);

            // 막는 둘의 사이로 깃발을 든 주인공이 나서고 짝꿍이 곁에 선다
            TitleCat(cats, BalanceReport.Mochi, -335f, 110f, 400f, 0.2f);
            TitleCat(cats, BalanceReport.Nabi, 335f, 110f, 380f, 0.55f);
            TitleCat(cats, BalanceReport.Kkami, 175f, 5f, 330f, 0.8f);
            Image hero = TitleCat(cats, BalanceReport.Hero, -95f, 0f, 440f, 0f);
            Image flag = SceneKit.CreateImage(
                hero.transform, "Flag", MakjaViewBuilder.LoadSprite("Props", "SPR_FishFlag_A"), new Vector2(0.47f, 0.57f), Vector2.zero, new Vector2(200f, 248f));
            flag.rectTransform.pivot = new Vector2(0.12f, 0f);
            flag.rectTransform.anchoredPosition = Vector2.zero;
            flag.transform.SetAsFirstSibling();

            Button start = SceneKit.CreateButton(
                canvas, StartButtonName, MakjaStrings.TitleStart, "SPR_WideButton_Primary", SoundId.UiStart,
                StartAnchor, Vector2.zero, StartSize, StartFontSize, UiPalette.Ink);

            string[] codes = MakjaStrings.LocaleCodes();
            var languages = new Button[codes.Length];
            float step = LanguageSize.x + LanguageGap;
            for (int i = 0; i < codes.Length; i++)
            {
                var position = new Vector2((i - (codes.Length - 1) * 0.5f) * step, LanguageBottom);
                languages[i] = SceneKit.CreateButton(
                    canvas, LanguageButtonPrefix + codes[i], MakjaStrings.LanguagePrefix + codes[i], "SPR_WideButton_Secondary", SoundId.UiTap,
                    new Vector2(0.5f, 0f), position, LanguageSize, LanguageFontSize, UiPalette.Ink, codes[i]);
            }

            var screen = new SerializedObject(canvas.gameObject.AddComponent<TitleScreen>());
            SceneKit.SetObject(screen, "_startButton", start);
            SceneKit.SetObject(screen, "_audio", MakjaDataBuilder.LoadRequired<AudioSetAsset>(MakjaPaths.AudioSet));
            SceneKit.SetObject(screen, "_logo", logo.gameObject);
            SceneKit.SetObject(screen, "_nameLabel", nameLabel.gameObject);
            SceneKit.Find(screen, "_logoLocaleCode").stringValue = MakjaStrings.KoreanCode;
            screen.ApplyModifiedPropertiesWithoutUndo();

            var picker = new SerializedObject(canvas.gameObject.AddComponent<LanguagePicker>());
            SceneKit.SetObjects(picker, "_buttons", languages);
            SerializedProperty localeCodes = SceneKit.Find(picker, "_localeCodes");
            localeCodes.arraySize = codes.Length;
            for (int i = 0; i < codes.Length; i++)
            {
                localeCodes.GetArrayElementAtIndex(i).stringValue = codes[i];
            }

            SceneKit.Find(picker, "_idleColor").colorValue = Color.white;
            SceneKit.Find(picker, "_pickedColor").colorValue = UiPalette.Mint;
            picker.ApplyModifiedPropertiesWithoutUndo();

            SceneKit.Fit(canvas, logo, nameLabel, cats, start, languages[0], languages[1]);
            SceneKit.CreateEventSystem();
            SceneKit.Save(scene);
        }

        // 골목의 담과 바닥. 세이프에어리어와 상관없이 화면 끝까지 깐다.
        private static void BuildBackdrop(Transform canvas)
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
            Prop(backdrop, "SPR_Alley_FlowerPot_B", 0.14f, 1.5f);
            Prop(backdrop, "SPR_Alley_TrashCan", 0.9f, 1.5f);
        }

        private static void Prop(Transform backdrop, string sprite, float x, float scale)
        {
            Sprite picture = MakjaViewBuilder.LoadSprite("Alley", sprite);
            Image prop = SceneKit.CreateImage(backdrop, BackdropName, picture, new Vector2(x, HorizonY), Vector2.zero, picture.rect.size * scale);
            prop.rectTransform.pivot = new Vector2(0.5f, 0.1f);
            prop.rectTransform.anchoredPosition = new Vector2(0f, -PropDrop);
        }

        private static Image TitleCat(Transform parent, string cat, float x, float y, float size, float phase)
        {
            Image shadow = SceneKit.CreateImage(
                parent, "Shadow_" + cat, MakjaViewBuilder.LoadSprite("Fx", "SPR_Shadow_Cat"), new Vector2(0.5f, 0.5f),
                new Vector2(x, y - size * 0.42f), new Vector2(size * 0.62f, size * 0.2f));
            shadow.transform.SetAsFirstSibling();
            return CardBuilder.Portrait(parent, cat, CatPose.Stand, new Vector2(x, y), size, phase);
        }

        private static void BuildGame()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.GameScene, Color.black, out Camera camera);

            MatchRunner match = ProtoSceneBuilder.AddMatch(camera, out PaintedMatchView view);
            var runner = new SerializedObject(match);
            SceneKit.Find(runner, "_isStaged").boolValue = true;
            ProtoSceneBuilder.SetCourses(runner, MakjaPaths.Courses);
            ProtoSceneBuilder.SetRivals(runner, ProtoSceneBuilder.Rivals);
            runner.ApplyModifiedPropertiesWithoutUndo();

            var session = new SerializedObject(new GameObject(SessionName).AddComponent<GameSession>());
            SceneKit.SetObject(session, "_match", match);
            session.ApplyModifiedPropertiesWithoutUndo();

            var painted = new SerializedObject(view);
            SceneKit.SetObjects(painted, "_maps", System.Array.ConvertAll(System.Enum.GetNames(typeof(MapKind)), kind => (Object)MakjaDataBuilder.LoadRequired<MapAsset>(MakjaPaths.Map(kind))));
            SceneKit.SetObject(painted, "_camera", camera);
            SceneKit.SetObject(painted, "_art", MakjaDataBuilder.LoadRequired<MatchArtAsset>(MakjaPaths.MatchArt));
            SceneKit.SetObject(painted, "_catPrefab", MakjaDataBuilder.LoadRequired<CatView>(MakjaPaths.MatchCatPrefab));
            SceneKit.SetObject(painted, "_move", MakjaDataBuilder.LoadRequired<CatMoveAsset>(MakjaPaths.CatMove));
            SceneKit.SetObject(painted, "_itemFx", MakjaDataBuilder.LoadRequired<ItemFxAsset>(MakjaPaths.ItemFx));
            SceneKit.SetObject(painted, "_hazardFx", MakjaDataBuilder.LoadRequired<HazardFxAsset>(MakjaPaths.HazardFx));
            SceneKit.SetObject(painted, "_impactFx", MakjaDataBuilder.LoadRequired<ImpactFxAsset>(MakjaPaths.ImpactFx));
            SceneKit.SetObject(painted, "_stickerPrefab", MakjaDataBuilder.LoadRequired<WordSticker>(MakjaPaths.WordStickerPrefab));
            painted.ApplyModifiedPropertiesWithoutUndo();

            var audio = new SerializedObject(match.gameObject.AddComponent<MatchAudio>());
            SceneKit.SetObject(audio, "_match", match);
            SceneKit.SetObject(audio, "_set", MakjaDataBuilder.LoadRequired<AudioSetAsset>(MakjaPaths.AudioSet));
            audio.ApplyModifiedPropertiesWithoutUndo();
            var haptics = new SerializedObject(match.gameObject.AddComponent<MatchHaptics>());
            SceneKit.SetObject(haptics, "_match", match);
            haptics.ApplyModifiedPropertiesWithoutUndo();

            HudBuilder.Build(out Button skipArea);
            CardBuilder.BuildCards(skipArea);
            CardBuilder.BuildResult();
            CardBuilder.BuildPause();
            SceneKit.Save(scene);
        }
    }
}
