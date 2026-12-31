using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Proto;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Cats;
using CatGames.UI;
using CatGames.UI.SceneBuilding;
using TMPro;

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
        private const float BoardTextSize = 17f;
        private const float LeastTextSize = 13f;
        private const string ButtonArt = "SPR_Button_Plain";

        private const string LastRival = "10_Six";

        // 시제품이 여는 판 (M1 S3). 진짜 벽시계는 S5b 에서 만든다.
        private static (string Clock, string Rival, string Poses, string Line)[] Hours => new[]
        {
            ("9:00", "01_Nine", "Mochi", GameText.BoardNine),
            ("10:00", "02_Ten", "Mochi", GameText.BoardTen),
            ("11:00", "03_Eleven", "Nabi", GameText.BoardEleven),
            ("12:00", "04_Twelve", "Kkami", GameText.BoardTwelve),
            ("6:00", LastRival, "HeroCheeseTabby", GameText.BoardSix),
        };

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
            Scene scene = UiSceneKit.OpenEmptied(PoolPaths.GameScene, PoolPaths.TemplateScene, Background, out Camera camera);
            UiSceneKit.CreateEventSystem(PoolPaths.UiActions);
            RectTransform canvas = UiSceneKit.CreateCanvas("UI_Game", 0, new Vector2(ReferenceWidth, ReferenceHeight));

            // 당구대와 띠의 크기가 pt 라서 이 화면만은 비율이 아니라 pt 로 맞춘다 (배율은 GameTable 이 준다)
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            RectTransform padRect = UiSceneKit.CreateFill(canvas, "TouchPad");
            padRect.gameObject.AddComponent<Image>().color = Color.clear;
            var pad = padRect.gameObject.AddComponent<TouchPad>();
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            UiSceneKit.FitSafeArea(canvas, content);
            TextMeshProUGUI line = AddBoardLine(content);
            TMP_Text again = AddBoardNews(content, "BoardAgain", GameText.BoardAgain, "바로 넣었다! 한 번 더 친다.");
            TMP_Text againLost = AddBoardNews(content, "BoardAgainLost", GameText.BoardAgainLost, "흰 공도 빠져서 한 번 더는 없다.");
            TMP_Text turnSpent = AddBoardNews(content, "BoardTurnSpent", GameText.BoardTurnSpent, "또 넣었다! 한 차례는 두 샷까지다.");
            TMP_Text cueSpared = AddBoardNews(content, "BoardCueSpared", GameText.BoardCueSpared, "흰 공은 점수가 아니다. 제자리로 돌아온다.");
            TMP_Text whySit = AddBoardNews(content, "TipWhySit", GameText.TipWhySit, "앉아서 막거나, 선에 닿은 공을 먹는다.");
            TMP_Text holdToSee = AddBoardNews(content, "TipHoldToSee", GameText.TipHoldToSee, "꾹 눌러 보자. 상대가 어디로 칠지 보인다.");
            TMP_Text seatPrompt = AddSeatPrompt(content);
            Button menu = AddMenuButton(content);
            RectTransform panel = UiSceneKit.CreateFill(content, "HourPanel");
            Button[] hours = AddHours(panel);
            Button[] sounds = AddSounds(panel);
            Button back = AddButton(panel, "BackButton", Middle, new Vector2(0f, -232f), new Vector2(180f, 56f), GameText.GameBack, "돌아가기");
            SceneFields.Fill(new GameObject(nameof(GameScreen)).AddComponent<GameScreen>(), ("_back", back));

            var table = new GameObject(nameof(GameTable)).AddComponent<GameTable>();
            SceneFields.Fill(
                table,
                ("_camera", camera),
                ("_scaler", scaler),
                ("_fitter", canvas.GetComponent<SafeAreaFitter>()),
                ("_pad", pad),
                ("_tuning", PoolArtBuilder.Load<PoolTuningAsset>(PoolPaths.PoolTuning)),
                ("_normalHand", PoolArtBuilder.Load<HandAsset>(PoolPaths.HandAsset(PoolData.NormalHand))),
                ("_feel", PoolArtBuilder.Load<PoolFeelAsset>(PoolPaths.PoolFeel)),
                ("_shapes", PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes)),
                ("_art", PoolArtBuilder.Load<TableArtAsset>(PoolPaths.TableArt)),
                ("_looks", PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks)));
            var tones = table.gameObject.AddComponent<TableSounds>();
            SceneFields.Fill(tones, ("_table", table));

            var picker = new GameObject(nameof(HourPanel)).AddComponent<HourPanel>();
            SceneFields.Fill(picker, ("_table", table), ("_sounds", tones), ("_panel", panel.gameObject), ("_menu", menu), ("_line", line), ("_again", again), ("_againLost", againLost), ("_turnSpent", turnSpent), ("_cueSpared", cueSpared), ("_whySit", whySit), ("_holdToSee", holdToSee), ("_seatPrompt", seatPrompt));
            SceneFields.FillArray(picker, "_rivals", System.Array.ConvertAll(Hours, hour => (Object)PoolArtBuilder.Load<RivalAsset>(PoolPaths.RivalAsset(hour.Rival))));
            SceneFields.FillArray(picker, "_hours", hours);
            SceneFields.FillArray(picker, "_ballSounds", sounds);
            var serialized = new SerializedObject(picker);
            SerializedProperty lines = SceneFields.Find(serialized, "_lines");
            lines.arraySize = Hours.Length;
            for (int i = 0; i < Hours.Length; i++) lines.GetArrayElementAtIndex(i).stringValue = Hours[i].Line;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            UiSceneKit.Save(scene);
        }

        private static TextMeshProUGUI AddBoardLine(Transform parent)
        {
            TextMeshProUGUI line = Labels.AddNumber(AddBoardRow(parent, "BoardLine"), null, BoardTextSize, PoolPalette.Chalk);
            line.text = string.Empty;
            line.enableAutoSizing = true;
            line.fontSizeMin = LeastTextSize;
            line.fontSizeMax = BoardTextSize;
            return line;
        }

        // 버릇의 줄과 같은 자리에 잠깐 비치는 줄
        private static TMP_Text AddBoardNews(Transform parent, string name, string key, string preview)
        {
            return Labels.AddLabel(AddBoardRow(parent, name), key, preview, BoardTextSize, LeastTextSize, PoolPalette.Chalk);
        }

        private static RectTransform AddBoardRow(Transform parent, string name)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, new Vector2(0.5f, 1f), new Vector2(0f, -65f), new Vector2(ReferenceWidth, 24f));
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = new Vector2(-56f, 24f);
            return rect;
        }

        // 자리를 고르는 동안 쉬는 세기 띠의 자리에 선다. 누르는 것은 그 밑의 당구대가 받는다.
        private static TMP_Text AddSeatPrompt(Transform parent)
        {
            const float Size = 19f;
            const float Side = 20f;
            RectTransform rect = UiSceneKit.CreateRect(parent, "SeatPrompt", new Vector2(0.5f, 0f), new Vector2(0f, TableLayout.BandHeight * 0.5f), new Vector2(ReferenceWidth, TableLayout.BandHeight - 16f));
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(-2f * Side, TableLayout.BandHeight - 16f);
            return Labels.AddLabel(rect, GameText.SeatPrompt, "앉을 구멍을 누른다.", Size, LeastTextSize, Ink);
        }

        // 칠판 한가운데의 세 줄. 판을 그만두고 판 고르기로 간다.
        private static Button AddMenuButton(Transform parent)
        {
            const float Touch = 44f;
            RectTransform rect = UiSceneKit.CreateRect(parent, "MenuButton", new Vector2(0.5f, 1f), new Vector2(0f, -27f), new Vector2(Touch, Touch));
            var plate = rect.gameObject.AddComponent<Image>();
            plate.color = Color.clear;
            for (int i = -1; i <= 1; i++)
            {
                RectTransform bar = UiSceneKit.CreateRect(rect, "Bar" + (i + 1), Middle, new Vector2(0f, i * 6f), new Vector2(18f, 2.5f));
                var image = bar.gameObject.AddComponent<Image>();
                image.color = PoolPalette.Chalk;
                image.raycastTarget = false;
            }

            return UiSceneKit.AddButton(plate);
        }

        private static Button[] AddHours(Transform panel)
        {
            const float Top = 222f;
            const float Step = 68f;
            var buttons = new Button[Hours.Length];
            for (int i = 0; i < Hours.Length; i++)
            {
                (string clock, string rival, string poses, _) = Hours[i];
                RectTransform rect = AddPlate(panel, "Hour" + i, new Vector2(0f, Top - Step * i), new Vector2(220f, 60f), out Image plate);
                RectTransform face = UiSceneKit.CreateRect(rect, "Cat", new Vector2(0f, 0.5f), new Vector2(46f, 2f), new Vector2(58f, 58f));
                var cat = face.gameObject.AddComponent<Image>();
                cat.sprite = PoolArtBuilder.Load<CatPoseSet>(PoolPaths.CatPoses + poses + ".asset").GetSprite(CatPose.Stand);
                cat.raycastTarget = false;
                if (rival == LastRival) cat.color = PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks).Find("Reflection").Tint;
                Labels.AddNumber(UiSceneKit.CreateRect(rect, "Clock", Middle, new Vector2(28f, 0f), new Vector2(120f, 40f)), PoolStrings.EnglishCode, ButtonTextSize, Ink).text = clock;
                buttons[i] = UiSceneKit.AddButton(plate);
            }

            return buttons;
        }

        private static Button[] AddSounds(Transform panel)
        {
            const float Row = -130f;
            Labels.AddLabel(UiSceneKit.CreateRect(panel, "SoundName", Middle, new Vector2(-98f, Row - 18f), new Vector2(92f, 30f)), GameText.ProtoSound, "공 소리", 17f, LeastTextSize, Ink);
            var buttons = new Button[3];
            for (int i = 0; i < buttons.Length; i++)
            {
                RectTransform rect = AddPlate(panel, "Sound" + i, new Vector2(-18f + 58f * i, Row - 18f), new Vector2(52f, 52f), out Image plate);
                Labels.AddNumber(UiSceneKit.CreateFill(rect, "Number"), PoolStrings.EnglishCode, 20f, Ink).text = (i + 1).ToString();
                buttons[i] = UiSceneKit.AddButton(plate);
            }

            return buttons;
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

        private static RectTransform AddPlate(Transform parent, string name, Vector2 position, Vector2 size, out Image plate)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, Middle, position, size);
            plate = rect.gameObject.AddComponent<Image>();
            plate.sprite = PoolArtBuilder.Ui(ButtonArt);
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = ArtScale;
            return rect;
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
