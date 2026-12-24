using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.UI;
using CatGames.CatGolf.View;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.UI.SceneBuilding;
using TMPro;
using Delegate = System.Delegate;

namespace CatGames.CatGolf.Editor
{
    /// <summary>Boot, Title, Game 씬을 다시 만든다. 씬에서 손으로 고친 것은 남지 않는다. 크기와 자리는 390 폭의 화면의 pt 다.</summary>
    internal static class GolfSceneBuilder
    {
        // 털 고르기는 S5 에서 붙는다. 그때까지 주인공은 치즈다.
        private const string FirstFur = "CheeseTabby";
        private const string CatMotionPath = "Packages/com.catgames.cats/Runtime/Animation/SO_CatMotion_Standard.asset";

        private const float ReferenceWidth = 390f;
        private const float ReferenceHeight = 844f;

        // 그림은 3 px 이 1 pt 다
        private const float ArtScale = 3f;
        private const float ButtonWidth = 150f / ArtScale;
        private const float ButtonHeight = 158f / ArtScale;
        private const float LeastTouch = 60f;

        // 위의 줄
        private const float TopLine = -24f;
        private const float PlateHeight = 34f;
        private const float NumberSize = 21f;
        private const float NameSize = 18f;
        private const float LeastNameSize = 11f;

        // 아래의 줄
        private const float BottomLine = 30f;

        // 방의 테는 단추에서 이만큼 떨어진다
        private const float RoomGap = 6f;
        private const float RoomTop = ButtonHeight * 0.5f - TopLine + RoomGap;
        private const float RoomBottom = BottomLine + ButtonHeight * 0.5f + RoomGap;

        private const float RuleSize = 15f;
        private const float LeastRuleSize = 11f;
        private const float ChoiceSize = 21f;
        private const float LeastChoiceSize = 14f;
        private const float BandHeight = 112f;

        // 띠가 홈 표시줄 밑까지 이어지고, 튀어 올라도 아래가 비지 않는다
        private const float BandDepth = 80f;

        private static Vector2 Middle => new Vector2(0.5f, 0.5f);
        private static Vector2 Top => new Vector2(0.5f, 1f);
        private static Vector2 Bottom => new Vector2(0.5f, 0f);
        private static Vector2 Left => new Vector2(0f, 0.5f);
        private static Vector2 Right => new Vector2(1f, 0.5f);
        private static Color Background => new Color32(0x9C, 0xB6, 0xA0, 0xFF);
        private static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);
        private static Color Dim => new Color32(0x26, 0x20, 0x24, 0x8C);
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
            Scene scene = UiSceneKit.OpenEmptied(GolfPaths.TitleScene, GolfPaths.TemplateScene, Background, out Camera camera);
            AddTitleRoom(camera);
            UiSceneKit.CreateEventSystem(GolfPaths.UiActions);
            RectTransform canvas = UiSceneKit.CreateCanvas("UI_Title", 0, new Vector2(ReferenceWidth, ReferenceHeight));
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            AddLogo(UiSceneKit.CreateRect(content, "Logo", Middle, new Vector2(0f, 205f), new Vector2(340f, 222f)));
            Button start = AddTextButton(content, "StartButton", new Vector2(0f, -230f), new Vector2(190f, 60f), GolfStrings.TitleStart, "시작", 28f, GolfSoundId.UiTap);
            UiSceneKit.FitSafeArea(canvas, content);

            var title = new GameObject(nameof(TitleScreen)).AddComponent<TitleScreen>();
            SceneFields.Fill(title, ("_start", start), ("_sounds", Sounds()));
            UiSceneKit.Save(scene);
        }

        // 거실의 무늬 위에 고양이와 공. 카메라는 화면의 높이를 10 u 로 본다.
        private static void AddTitleRoom(Camera camera)
        {
            const float HalfHeight = 5f;
            const float RoomSize = 48f;
            const float CatScale = 1.15f;
            var catPlace = new Vector2(-0.25f, -1.55f);
            var ballPlace = new Vector2(0.95f, -1.5f);
            camera.orthographicSize = HalfHeight;
            var art = GolfArtBuilder.Load<PlayArtAsset>(GolfPaths.PlayArt);
            Transform room = new GameObject("Room").transform;
            SpriteRenderer backdrop = AddSprite(room, "Backdrop", GolfArtBuilder.Load<GimmickArtAsset>(GolfPaths.GimmickArt).GetBackdrop(HoleNumbers.First), Vector2.zero, ViewOrder.Backdrop);
            backdrop.drawMode = SpriteDrawMode.Tiled;
            backdrop.size = Vector2.one * RoomSize;
            AddSprite(room, "Mat", art.TeeMat, ballPlace, ViewOrder.Mat);
            AddSprite(room, "CatShadow", art.CatShadow, catPlace, ViewOrder.CatShadow).transform.localScale = Vector3.one * CatScale;
            AddSprite(room, "BallShadow", art.BallShadow, ballPlace, ViewOrder.BallShadow);
            AddSprite(room, "Ball", art.GetBallRoll(BallKind.Bell, 0), ballPlace, ViewOrder.Ball);
            CatAnimator cat = AddCat("Hero", Look().Poses, ViewOrder.Cat);
            cat.transform.SetParent(room, false);
            cat.transform.localPosition = catPlace;
            cat.transform.localScale = Vector3.one * CatScale;
        }

        private static void AddLogo(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            var localized = rect.gameObject.AddComponent<LocalizeSpriteEvent>();
            localized.AssetReference.SetReference(GameText.AssetTableName, GameText.LogoKey);
            var setSprite = (UnityAction<Sprite>)Delegate.CreateDelegate(typeof(UnityAction<Sprite>), image, "set_sprite");
            UnityEventTools.AddPersistentListener(localized.OnUpdateAsset, setSprite);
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
            HoleCard card = AddCard(canvas, out RectTransform cardArea);
            HoleHud hud = AddHud(canvas);
            ResultBand result = AddResult(canvas, out RectTransform resultArea);
            PausePanel pause = AddPause(canvas, out RectTransform pauseArea);
            RectTransform room = UiSceneKit.CreateFill(canvas, "Room");
            room.offsetMin = new Vector2(0f, RoomBottom);
            room.offsetMax = new Vector2(0f, -RoomTop);
            SceneFields.Fill(framing, ("_room", room));
            UiSceneKit.FitSafeArea(canvas, cardArea, (RectTransform)hud.transform, resultArea, pauseArea, room);

            // 씬을 연 뒤에 불러온다: 열면 앞서 불러온 참조가 무효가 된다
            var feel = GolfArtBuilder.Load<FeelSettingsAsset>(GolfPaths.FeelSettings);
            var runner = new GameObject(nameof(HoleRunner)).AddComponent<HoleRunner>();
            SceneFields.Fill(runner, ("_tuning", GolfArtBuilder.Load<ShotTuningAsset>(GolfPaths.ShotTuning)), ("_feel", feel), ("_pad", pad));
            SceneFields.Fill(runner.gameObject.AddComponent<HoleHaptics>(), ("_runner", runner));
            var sound = new GameObject(nameof(HoleAudio)).AddComponent<HoleAudio>();
            SceneFields.Fill(sound, ("_runner", runner), ("_set", Sounds()));

            var view = new GameObject(nameof(HoleView)).AddComponent<HoleView>();
            CatAnimator hero = AddCat("Hero", Look().Poses, ViewOrder.Cat);
            hero.transform.SetParent(view.transform, false);
            CatAnimator mochi = AddResident(GolfArtBuilder.Mochi, view.transform);
            CatAnimator nabi = AddResident(GolfArtBuilder.Nabi, view.transform);
            CatAnimator kkami = AddResident(GolfArtBuilder.Kkami, view.transform);
            SceneFields.Fill(
                view,
                ("_runner", runner),
                ("_pad", pad),
                ("_framing", framing),
                ("_feel", feel),
                ("_art", GolfArtBuilder.Load<PlayArtAsset>(GolfPaths.PlayArt)),
                ("_gimmickArt", GolfArtBuilder.Load<GimmickArtAsset>(GolfPaths.GimmickArt)),
                ("_look", Look()),
                ("_hero", hero),
                ("_mochi", mochi),
                ("_nabi", nabi),
                ("_kkami", kkami),
                ("_nabiActions", GolfArtBuilder.Load<CatActionSet>(CatPoseSetBuilder.ResidentActionSetPath(GolfArtBuilder.Nabi))),
                ("_kkamiActions", GolfArtBuilder.Load<CatActionSet>(CatPoseSetBuilder.ResidentActionSetPath(GolfArtBuilder.Kkami))));

            var game = new GameObject(nameof(GameScreen)).AddComponent<GameScreen>();
            SceneFields.Fill(
                game,
                ("_runner", runner),
                ("_view", view),
                ("_audio", sound),
                ("_hud", hud),
                ("_card", card),
                ("_result", result),
                ("_pause", pause),
                ("_daily", GolfArtBuilder.Load<DailySetAsset>(GolfPaths.DailySet)));
            UiSceneKit.Save(scene);
        }

        // 이름, 타수, 파, 일시정지. 넓은 화면에서도 가운데에 모여 있다.
        private static HoleHud AddHud(RectTransform canvas)
        {
            RectTransform root = UiSceneKit.CreateFill(canvas, "Hud");
            RectTransform namePlate = AddPlate(root, "NamePlate", Top, new Vector2(-94f, TopLine), new Vector2(150f, PlateHeight));
            TMP_Text name = Labels.AddLabel(
                UiSceneKit.CreateRect(namePlate, "HoleName", Middle, new Vector2(9f, 0f), new Vector2(116f, 30f)),
                GameText.HoleName(HoleNumbers.First), "첫 톡", NameSize, LeastNameSize, Ink);
            RectTransform badge = AddPicture(root, "HoleBadge", "SPR_Hud_HoleBadge", Top, new Vector2(-163f, TopLine));
            TMP_Text hole = Labels.AddNumber(UiSceneKit.CreateRect(badge, "HoleNumber", Middle, Vector2.zero, Vector2.one * 30f), GolfStrings.KoreanCode, 19f, Ink);

            RectTransform strokePlate = AddPlate(root, "StrokePlate", Top, new Vector2(25f, TopLine), new Vector2(72f, PlateHeight));
            AddPicture(strokePlate, "Icon", "SPR_Hud_Strokes", Middle, new Vector2(-12f, 0f));
            TMP_Text strokes = Labels.AddNumber(
                UiSceneKit.CreateRect(strokePlate, "Strokes", Middle, new Vector2(20f, 0f), new Vector2(28f, 30f)), GolfStrings.KoreanCode, NumberSize, Ink);
            RectTransform parPlate = AddPlate(root, "ParPlate", Top, new Vector2(99f, TopLine), new Vector2(64f, PlateHeight));
            AddPicture(parPlate, "Icon", "SPR_Hud_Par", Middle, new Vector2(-12f, 1f));
            TMP_Text par = Labels.AddNumber(
                UiSceneKit.CreateRect(parPlate, "Par", Middle, new Vector2(15f, 0f), new Vector2(26f, 30f)), GolfStrings.KoreanCode, NumberSize, Ink);

            Button pause = AddArtButton(root, "PauseButton", Vector2.one, new Vector2(-34f, TopLine), "SPR_PauseButton");
            Button restart = AddArtButton(root, "RestartButton", new Vector2(1f, 0f), new Vector2(-44f, BottomLine), "SPR_RestartButton", GolfSoundId.UiTap);
            RectTransform suspended = UiSceneKit.CreateRect(root, "Suspended", Middle, Vector2.zero, new Vector2(ButtonWidth, ButtonHeight) * 1.6f);
            AddPicture(suspended, GolfArtBuilder.Ui("SPR_PauseButton_Normal"));
            suspended.gameObject.SetActive(false);

            var hud = root.gameObject.AddComponent<HoleHud>();
            SceneFields.Fill(
                hud,
                ("_hole", hole),
                ("_strokes", strokes),
                ("_par", par),
                ("_name", name.GetComponent<LocalizeStringEvent>()),
                ("_pause", pause),
                ("_restart", restart),
                ("_suspended", suspended.gameObject));
            return hud;
        }

        private static HoleCard AddCard(RectTransform canvas, out RectTransform area)
        {
            area = UiSceneKit.CreateFill(canvas, "CardArea");
            RectTransform plate = AddPlate(area, "HoleCard", Top, new Vector2(0f, -70f), new Vector2(354f, 44f));
            var card = plate.gameObject.AddComponent<HoleCard>();
            var group = plate.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            SceneFields.Fill(card, ("_rule", AddRule(plate, 0f, new Vector2(334f, 38f))));
            return card;
        }

        private static ResultBand AddResult(RectTransform canvas, out RectTransform area)
        {
            area = UiSceneKit.CreateFill(canvas, "ResultArea");
            RectTransform band = UiSceneKit.CreateRect(area, "ResultBand", Bottom, Vector2.zero, new Vector2(ReferenceWidth, BandHeight));
            band.pivot = Bottom;
            RectTransform plate = AddPlate(band, "Plate", Middle, new Vector2(0f, -BandDepth * 0.5f), new Vector2(ReferenceWidth - 12f, BandHeight + BandDepth));
            plate.SetAsFirstSibling();
            TMP_Text score = Labels.AddLabel(
                UiSceneKit.CreateRect(band, "Score", Left, new Vector2(118f, 28f), new Vector2(196f, 40f)), GameText.Score(ScoreName.Par), "파", 30f, 18f, Ink);
            var stamps = new Object[]
            {
                AddStamp(band, "StampIn", 58f, GolfArtBuilder.Load<PlayArtAsset>(GolfPaths.PlayArt).CupHole, 26f),
                AddStamp(band, "StampPar", 118f, GolfArtBuilder.Ui("SPR_Hud_Par"), 28f),
                AddStamp(band, "StampBest", 178f, Look().PawPrint, 28f),
            };
            Button restart = AddArtButton(band, "ResultRestartButton", Right, new Vector2(-116f, 4f), "SPR_RestartButton", GolfSoundId.UiTap);
            Button next = AddArtButton(band, "NextButton", Right, new Vector2(-48f, 4f), "SPR_NextButton", GolfSoundId.UiTap);

            var result = area.gameObject.AddComponent<ResultBand>();
            SceneFields.Fill(result, ("_plate", band), ("_score", score.GetComponent<LocalizeStringEvent>()), ("_restart", restart), ("_next", next), ("_sounds", Sounds()));
            SceneFields.FillArray(result, "_stamps", stamps);
            return result;
        }

        private static CanvasGroup AddStamp(RectTransform band, string name, float x, Sprite icon, float iconSize)
        {
            RectTransform stamp = AddPicture(band, name, "SPR_Hud_HoleBadge", Left, new Vector2(x, -22f));
            stamp.sizeDelta *= 1.25f;
            AddPicture(UiSceneKit.CreateRect(stamp, "Icon", Middle, Vector2.zero, Vector2.one * iconSize), icon);
            return stamp.gameObject.AddComponent<CanvasGroup>();
        }

        private static PausePanel AddPause(RectTransform canvas, out RectTransform area)
        {
            RectTransform panel = UiSceneKit.CreateFill(canvas, "PausePanel");

            // 어두운 바탕이 뒤의 판을 막는다: 멈춘 동안에는 겨눌 수 없다
            panel.gameObject.AddComponent<Image>().color = Dim;
            area = UiSceneKit.CreateFill(panel, "Area");
            RectTransform card = AddPlate(area, "Card", Middle, new Vector2(0f, 180f), new Vector2(330f, 96f));
            LocalizeStringEvent name = AddName(card, 28f);
            LocalizeStringEvent rule = AddRule(card, -14f, new Vector2(302f, 48f));
            var size = new Vector2(230f, 58f);
            Button resume = AddTextButton(area, "ResumeButton", new Vector2(0f, 82f), size, GolfStrings.PauseResume, "계속", ChoiceSize, GolfSoundId.UiBack);
            Button restart = AddTextButton(area, "PauseRestartButton", new Vector2(0f, 12f), size, GolfStrings.PauseRestart, "다시", ChoiceSize, GolfSoundId.UiTap);
            Button title = AddTextButton(area, "TitleButton", new Vector2(0f, -58f), size, GolfStrings.PauseTitle, "타이틀로", ChoiceSize, GolfSoundId.UiBack);

            RectTransform tools = UiSceneKit.CreateRect(area, "Tools", Middle, new Vector2(0f, -140f), new Vector2(240f, 60f));
            Button previous = AddArtButton(tools, "PreviousButton", Middle, new Vector2(-76f, 0f), "SPR_NextButton", GolfSoundId.UiTap);
            previous.transform.localScale = new Vector3(-1f, 1f, 1f);
            Button slow = AddArtButton(tools, "SlowButton", Middle, Vector2.zero, "SPR_PauseButton", GolfSoundId.UiTap);
            Button next = AddArtButton(tools, "SkipButton", Middle, new Vector2(76f, 0f), "SPR_NextButton", GolfSoundId.UiTap);

            var pause = new GameObject(nameof(PausePanel)).AddComponent<PausePanel>();
            SceneFields.Fill(
                pause,
                ("_panel", panel.gameObject),
                ("_name", name),
                ("_rule", rule),
                ("_resume", resume),
                ("_restart", restart),
                ("_title", title),
                ("_tools", tools.gameObject),
                ("_previous", previous),
                ("_next", next),
                ("_slow", slow),
                ("_slowGroup", slow.gameObject.AddComponent<CanvasGroup>()));
            return pause;
        }

        private static LocalizeStringEvent AddName(RectTransform plate, float y)
        {
            RectTransform rect = UiSceneKit.CreateRect(plate, "Name", Middle, new Vector2(0f, y), new Vector2(300f, 26f));
            return Labels.AddLabel(rect, GameText.HoleName(HoleNumbers.First), "첫 톡", NameSize, LeastNameSize, Ink).GetComponent<LocalizeStringEvent>();
        }

        private static LocalizeStringEvent AddRule(RectTransform plate, float y, Vector2 size)
        {
            RectTransform rect = UiSceneKit.CreateRect(plate, "Rule", Middle, new Vector2(0f, y), size);
            TMP_Text rule = Labels.AddLabel(rect, GameText.Rule(HoleNumbers.First), "공은 톡 친다.", RuleSize, LeastRuleSize, Ink);
            rule.textWrappingMode = TextWrappingModes.Normal;
            rule.alignment = TextAlignmentOptions.Center;
            rect.gameObject.AddComponent<EvenLines>();
            return rule.GetComponent<LocalizeStringEvent>();
        }

        private static RectTransform AddPlate(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, size);
            Image plate = AddPicture(rect, GolfArtBuilder.Ui("SPR_Hud_Plate"));
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = ArtScale;
            return rect;
        }

        private static Button AddTextButton(
            Transform parent, string name, Vector2 position, Vector2 size, string key, string preview, float fontSize, GolfSoundId sound)
        {
            RectTransform rect = AddPlate(parent, name, Middle, position, size);
            Button button = UiSceneKit.AddButton(rect.GetComponent<Image>());
            Labels.AddLabel(UiSceneKit.CreateFill(rect, "Label"), key, preview, fontSize, LeastChoiceSize, Ink);
            AddSound(button, sound);
            return button;
        }

        // 그림 단추. 누르는 자리는 그림보다 조금 넓다.
        private static Button AddArtButton(Transform parent, string name, Vector2 anchor, Vector2 position, string art, GolfSoundId sound)
        {
            Button button = AddArtButton(parent, name, anchor, position, art);
            AddSound(button, sound);
            return button;
        }

        private static Button AddArtButton(Transform parent, string name, Vector2 anchor, Vector2 position, string art)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, new Vector2(ButtonWidth, ButtonHeight));
            Image image = AddPicture(rect, GolfArtBuilder.Ui(art + "_Normal"));
            image.raycastPadding = Vector4.one * ((ButtonWidth - LeastTouch) * 0.5f);
            Button button = UiSceneKit.AddButton(image);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = GolfArtBuilder.Ui(art + "_Pressed") };
            return button;
        }

        private static void AddSound(Button button, GolfSoundId sound)
        {
            var player = button.gameObject.AddComponent<ButtonSound>();
            SceneFields.Fill(player, ("_set", Sounds()));
            var serialized = new SerializedObject(player);
            SceneFields.Find(serialized, "_sound").intValue = (int)sound;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform AddPicture(Transform parent, string name, string art, Vector2 anchor, Vector2 position)
        {
            Sprite sprite = GolfArtBuilder.Ui(art);
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, position, sprite.rect.size / ArtScale);
            AddPicture(rect, sprite);
            return rect;
        }

        private static Image AddPicture(RectTransform rect, Sprite sprite)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        // 표준 상태의 움직임은 자식 그림에 걸린다. 자리와 기울임은 부모에 준다.
        private static CatAnimator AddCat(string name, CatPoseSet poses, int order)
        {
            var root = new GameObject(name);
            SpriteRenderer body = AddSprite(root.transform, "Body", poses.GetSprite(CatPose.Stand), Vector2.zero, order);
            var animator = root.AddComponent<CatAnimator>();
            SceneFields.Fill(animator, ("_renderer", body), ("_poses", poses), ("_motion", GolfArtBuilder.Load<CatMotion>(CatMotionPath)));
            return animator;
        }

        // 홀에 사는 고양이의 본. 꺼 두고 뷰가 홀마다 베껴 쓴다.
        private static CatAnimator AddResident(string name, Transform parent)
        {
            CatAnimator cat = AddCat(name, GolfArtBuilder.Load<CatPoseSet>(CatPoseSetBuilder.ResidentPoseSetPath(name)), ViewOrder.OtherCat);
            cat.transform.SetParent(parent, false);
            cat.gameObject.SetActive(false);
            return cat;
        }

        private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Vector2 position, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localPosition = position;
            renderer.sharedMaterial = GolfArtBuilder.Load<Material>(GolfPaths.UnlitMaterial);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static HeroLookAsset Look()
        {
            return GolfArtBuilder.Load<HeroLookAsset>(GolfPaths.HeroLook(FirstFur));
        }

        private static SoundSetAsset Sounds()
        {
            return GolfArtBuilder.Load<SoundSetAsset>(GolfPaths.SoundSet);
        }
    }
}
