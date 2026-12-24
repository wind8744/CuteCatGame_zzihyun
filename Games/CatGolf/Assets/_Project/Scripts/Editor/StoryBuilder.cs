using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.UI;
using CatGames.UI.SceneBuilding;
using TMPro;
using static CatGames.CatGolf.Editor.GolfUiKit;

namespace CatGames.CatGolf.Editor
{
    /// <summary>코스 사이의 그림과 엔딩의 화면을 만든다. 둘 다 홀의 씬에서 홀 위를 덮는다. 큰 그림은 열릴 때 읽으므로 씬에는 자리만 있다.</summary>
    internal static class StoryBuilder
    {
        private const float FrameWidth = 360f;
        private const float FrameHeight = 450f;
        private const float FrameTop = 14f;

        // 이야기의 그림은 폭이 1024 px 이다
        private const float PixelToPoint = FrameWidth / 1024f;

        // 그림에 선 고양이는 원본의 1.5 배 (sheet_story 의 견본), 손에 든 공은 0.8 배, 신은 0.7 배다
        private const float CatSize = 256f * 1.5f * PixelToPoint;
        private const float BallSize = 120f * 0.8f * PixelToPoint;
        private const float ShoesScale = 0.7f;

        // 낚싯대 그림의 배율은 컵의 크기의 0.87 배다 (golf_story.py 의 1.16 / WAND_K)
        private const float WandScale = 0.87f;
        private const float WandDegrees = 5f;
        private const float TuftDegrees = 7f;
        private const float DustRise = 34f;
        private const float LampSize = 190f;
        private const string ArtPrefix = "SPR_";
        private const string PickHand = "SPR_Hand_Pick";
        private const string RollHand = "SPR_Hand_Roll";

        // 그림의 먹선 테 (pt). 테를 넘어가는 손은 그 안쪽에서 잘린다.
        private const float FrameLine = 3f;

        private static Color LampLight => new Color32(0xFF, 0xDF, 0x8E, 0x90);

        private static Vector2 CatPivot => new Vector2(0.5f, 4f / 256f);

        public static StoryScreen AddStory(RectTransform canvas, out RectTransform area)
        {
            RectTransform root = AddPaper(canvas, "StoryScreen");
            area = UiSceneKit.CreateFill(root, "Area");
            var content = area.gameObject.AddComponent<CanvasGroup>();
            RectTransform frame = AddFrame(area, "StoryFrame", out Image picture);
            StoryLife[] lives = AddLives(picture.rectTransform);
            Image cat = AddCat(picture.rectTransform, "StoryCat", new Vector2(0.24f, 0.09f));
            TMP_Text line = AddText(UiSceneKit.CreateRect(area, "StoryLine", Top, new Vector2(0f, -FrameTop - FrameHeight - 80f), new Vector2(336f, 128f)), GameText.Story(StoryPage.Start), "토요일.", 23f, TextAlignmentOptions.Center);
            line.gameObject.AddComponent<EvenLines>();
            RectTransform hint = AddPicture(area, "StoryHint", "SPR_NextButton_Normal", Bottom, new Vector2(0f, 46f));
            var story = root.gameObject.AddComponent<StoryScreen>();
            SceneFields.Fill(
                story,
                ("_content", content),
                ("_picture", picture),
                ("_cat", cat),
                ("_line", EventOf(line)),
                ("_hint", hint.gameObject.AddComponent<CanvasGroup>()),
                ("_sounds", Sounds()));
            SceneFields.FillArray(story, "_lives", lives);
            root.gameObject.SetActive(false);
            return story;
        }

        public static EndingScreen AddEnding(RectTransform canvas, out RectTransform area)
        {
            RectTransform root = AddPaper(canvas, "EndingScreen");
            area = UiSceneKit.CreateFill(root, "Area");
            RectTransform scene = UiSceneKit.CreateFill(area, "Scene");
            RectTransform frame = AddFrame(scene, "EndingFrame", out Image picture);
            AddEndingLife(picture.rectTransform);
            RectTransform shoesRect = UiSceneKit.CreateRect(frame, "Shoes", new Vector2(0.43f, 0.31f), Vector2.zero, new Vector2(360f, 190f) * (PixelToPoint * ShoesScale));
            shoesRect.pivot = new Vector2(0.5f, 0.115789f);
            Image shoes = AddEmptyPicture(shoesRect);
            Image cat = AddCat(frame, "EndingCat", new Vector2(0.24f, 0.06f));
            RollingBall sceneBall = AddBall(frame, "SceneBall", Vector2.zero);
            Image pick = AddHand(frame, "PickHand", Vector2.zero, PickHand);
            Image roll = AddHand(frame, "RollHand", Vector2.zero, RollHand);
            CanvasGroup first = AddSceneLine(scene, "EndingFirst", -48f, 72f, 22f, GolfStrings.EndingFirst, "제36조. 넣으면, 다시 굴려 준다.");
            CanvasGroup second = AddSceneLine(scene, "EndingSecond", -112f, 44f, 27f, GolfStrings.EndingSecond, "그래서 넣는다.");

            RectTransform pages = UiSceneKit.CreateFill(area, "Pages");
            RectTransform page = UiSceneKit.CreateRect(pages, "EndingPage", Bottom, Vector2.zero, Vector2.zero);
            page.anchorMax = Top;
            page.offsetMin = new Vector2(-180f, 196f);
            page.offsetMax = new Vector2(180f, -12f);
            Slice(page, "SPR_Book_Page");
            RectTransform sheetArea = UiSceneKit.CreateFill(page, "EndingSheet");
            var turn = sheetArea.gameObject.AddComponent<BookPageTurn>();
            CreditsSheet sheet = BookBuilder.AddCredits(sheetArea, 26f);
            RectTransform stage = UiSceneKit.CreateRect(pages, "Stage", Bottom, new Vector2(0f, 92f), Vector2.zero);
            Image stageCat = AddCat(stage, "StageCat", Middle);
            ((RectTransform)stageCat.transform).anchoredPosition = new Vector2(-122f, -20f);
            Image stageHand = AddHand(stage, "StageHand", Middle, RollHand);

            RollingBall ball = AddBall(area, "EndingBall", Middle);
            RectTransform guide = UiSceneKit.CreateRect(area, "EndingGuide", Middle, Vector2.zero, new Vector2(280f, 352f) * 0.2f);
            guide.pivot = new Vector2(0.335714f, 0.920455f);
            AddPicture(guide, GolfArtBuilder.Load<PlayArtAsset>(GolfPaths.PlayArt).GuideHand);
            guide.gameObject.SetActive(false);
            Button back = AddArtButton(area, "EndingBackButton", Vector2.zero, new Vector2(40f, 40f), "SPR_BackButton", GolfSoundId.UiBack);

            var ending = root.gameObject.AddComponent<EndingScreen>();
            SceneFields.Fill(
                ending,
                ("_scene", scene.gameObject.AddComponent<CanvasGroup>()),
                ("_picture", picture),
                ("_frame", frame),
                ("_shoes", shoes),
                ("_cat", cat.gameObject.AddComponent<EndingCat>()),
                ("_pickHand", pick),
                ("_rollHand", roll),
                ("_sceneBall", sceneBall),
                ("_firstLine", first),
                ("_secondLine", second),
                ("_pages", pages.gameObject.AddComponent<CanvasGroup>()),
                ("_sheet", sheet),
                ("_turn", turn),
                ("_stageCat", stageCat.gameObject.AddComponent<EndingCat>()),
                ("_stageHand", stageHand),
                ("_stage", stage),
                ("_ball", ball),
                ("_guide", guide),
                ("_back", back),
                ("_sounds", Sounds()));
            root.gameObject.SetActive(false);
            return ending;
        }

        // 그림마다 하나. StoryPage 의 차례다. 자리는 그림의 px 다 (golf_story.py 와 같은 좌표).
        private static StoryLife[] AddLives(RectTransform picture)
        {
            RectTransform door = AddLife(picture, "LifeStart");
            StoryLife start = Fill(door, 0f, new Object[0], AddMotes(door, new Rect(480f, 380f, 420f, 700f), 8), DustRise);

            RectTransform flap = AddLife(picture, "LifeAfterLiving");
            StoryLife living = Fill(flap, 0f, new Object[0], AddMotes(flap, new Rect(250f, 620f, 520f, 560f), 8), DustRise);

            RectTransform fence = AddLife(picture, "LifeAfterBackyard");
            Image lamp = AddPicture(UiSceneKit.CreateRect(fence, "Lamp", AnchorOf(534f, 632f), Vector2.zero, Vector2.one * (LampSize * PixelToPoint)), GolfArtBuilder.Load<GimmickArtAsset>(GolfPaths.GimmickArt).CatGlow);
            lamp.color = LampLight;
            var dusk = new[] { new Vector3(300f, 1030f, 1f), new Vector3(90f, 1120f, 1f), new Vector3(930f, 1160f, 1f), new Vector3(180f, 1230f, 1f), new Vector3(420f, 1230f, 1f), new Vector3(700f, 1250f, 1f) };
            StoryLife backyard = Fill(fence, TuftDegrees, AddProps(fence, "SPR_Story_Tuft_Dusk", dusk), AddMotes(fence, new Rect(60f, 40f, 900f, 190f), 5), 0f);
            SceneFields.Fill(backyard, ("_glow", lamp));

            RectTransform hill = AddLife(picture, "LifeAfterAlley");
            var cups = new[] { new Vector3(520f, 722f, 0.36f), new Vector3(300f, 746f, 0.42f), new Vector3(748f, 752f, 0.42f), new Vector3(150f, 850f, 0.62f), new Vector3(620f, 862f, 0.72f), new Vector3(900f, 886f, 0.72f), new Vector3(690f, 1086f, 1.15f) };
            StoryLife alley = Fill(hill, WandDegrees, AddWands(hill, cups), AddMotes(hill, new Rect(60f, 60f, 700f, 330f), 9), 0f);
            return new[] { start, living, backyard, alley };
        }

        private static void AddEndingLife(RectTransform picture)
        {
            RectTransform lawn = AddLife(picture, "LifeEnding");
            var cups = new[] { new Vector3(420f, 752f, 0.4f), new Vector3(190f, 790f, 0.5f) };
            var dawn = new[] { new Vector3(250f, 1040f, 1f), new Vector3(560f, 1100f, 1f), new Vector3(90f, 1130f, 1f), new Vector3(880f, 1180f, 1f), new Vector3(420f, 1200f, 1f) };
            Object[] swaying = AddWands(lawn, cups).Concat(AddProps(lawn, "SPR_Story_Tuft_Dawn", dawn)).ToArray();
            Fill(lawn, WandDegrees, swaying, AddMotes(lawn, new Rect(120f, 480f, 700f, 560f), 9), DustRise);
        }

        private static RectTransform AddLife(RectTransform picture, string name)
        {
            RectTransform root = UiSceneKit.CreateFill(picture, name);
            root.gameObject.AddComponent<StoryLife>();
            return root;
        }

        private static StoryLife Fill(RectTransform root, float degrees, Object[] swaying, Object[] motes, float rise)
        {
            var life = root.GetComponent<StoryLife>();
            SceneFields.FillArray(life, "_swaying", swaying);
            SceneFields.FillArray(life, "_motes", motes);
            SetNumber(life, "_swayDegrees", degrees);
            SetNumber(life, "_moteRise", rise);
            return life;
        }

        // 컵마다의 낚싯대. z 는 컵의 크기다.
        private static Object[] AddWands(RectTransform root, Vector3[] cups)
        {
            return AddProps(root, "SPR_Story_Wand", System.Array.ConvertAll(cups, cup => new Vector3(cup.x - 1f, cup.y + 4f * cup.z, WandScale * cup.z)));
        }

        /// <param name="places">그림의 px 와 배율 (z).</param>
        private static Object[] AddProps(RectTransform root, string art, Vector3[] places)
        {
            Sprite sprite = StorySprite(art);
            return System.Array.ConvertAll(places, place =>
            {
                RectTransform rect = UiSceneKit.CreateRect(root, art.Substring(ArtPrefix.Length), AnchorOf(place.x, place.y), Vector2.zero, sprite.rect.size * (place.z * PixelToPoint));
                rect.pivot = sprite.pivot / sprite.rect.size;
                AddPicture(rect, sprite);
                return (Object)rect;
            });
        }

        private static Sprite StorySprite(string art)
        {
            return GolfArtBuilder.Load<Sprite>(GolfPaths.ArtFolder + "/Story/" + art + ".png");
        }

        // 네모 안에 고르게 흩어 놓는다 (황금비와 그 제곱의 역수)
        private static Object[] AddMotes(RectTransform root, Rect area, int count)
        {
            const float AcrossStep = 0.618034f;
            const float AlongStep = 0.381966f;
            const float Size = 14f;
            Sprite mote = GolfArtBuilder.Load<GimmickArtAsset>(GolfPaths.GimmickArt).Mote;
            var motes = new Object[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 anchor = AnchorOf(area.x + area.width * ((i + 1) * AcrossStep % 1f), area.y + area.height * ((i * 2 + 1) * AlongStep % 1f));
                Image image = AddPicture(UiSceneKit.CreateRect(root, "Mote", anchor, Vector2.zero, Vector2.one * Size), mote);
                image.color = new Color(1f, 1f, 1f, 0f);
                motes[i] = image;
            }

            return motes;
        }

        // 그림의 px (왼쪽 위에서) 를 앵커로
        private static Vector2 AnchorOf(float x, float y)
        {
            return new Vector2(x * PixelToPoint / FrameWidth, 1f - y * PixelToPoint / FrameHeight);
        }

        private static RectTransform AddPaper(RectTransform canvas, string name)
        {
            RectTransform root = UiSceneKit.CreateFill(canvas, name);
            root.gameObject.AddComponent<Image>().color = Paper;
            root.gameObject.AddComponent<CanvasGroup>();
            return root;
        }

        // 그림 밖으로 나간 손과 공은 테의 안쪽에서 잘린다. 테가 있는 그림은 자르지 않는다: 손이 테를 덮으면 액자가 끊겨 보인다.
        private static RectTransform AddFrame(RectTransform area, string name, out Image picture)
        {
            RectTransform frame = UiSceneKit.CreateRect(area, name, Top, new Vector2(0f, -FrameTop - FrameHeight * 0.5f), new Vector2(FrameWidth, FrameHeight));
            frame.gameObject.AddComponent<RectMask2D>().padding = Vector4.one * FrameLine;
            picture = AddEmptyPicture(UiSceneKit.CreateFill(frame, name + "Picture"));
            picture.maskable = false;
            return frame;
        }

        private static Image AddCat(RectTransform parent, string name, Vector2 anchor)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, Vector2.zero, Vector2.one * CatSize);
            rect.pivot = CatPivot;
            return AddEmptyPicture(rect);
        }

        // 크기와 피벗은 그림에서 읽는다. 그림은 화면이 열릴 때 넣는다.
        private static Image AddHand(RectTransform parent, string name, Vector2 anchor, string art)
        {
            Sprite sprite = StorySprite(art);
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, Vector2.zero, sprite.rect.size * PixelToPoint);
            rect.pivot = sprite.pivot / sprite.rect.size;
            return AddEmptyPicture(rect);
        }

        private static RollingBall AddBall(RectTransform parent, string name, Vector2 anchor)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, Vector2.zero, Vector2.one * BallSize);
            var art = GolfArtBuilder.Load<PlayArtAsset>(GolfPaths.PlayArt);
            AddPicture(rect, art.GetBallRoll(BallKind.Bell, 0));
            var ball = rect.gameObject.AddComponent<RollingBall>();
            SceneFields.Fill(ball, ("_art", art));
            return ball;
        }

        private static CanvasGroup AddSceneLine(RectTransform scene, string name, float y, float height, float size, string key, string preview)
        {
            TMP_Text line = AddText(UiSceneKit.CreateRect(scene, name, Top, new Vector2(0f, -FrameTop - FrameHeight + y), new Vector2(336f, height)), key, preview, size, TextAlignmentOptions.Center);
            line.gameObject.AddComponent<EvenLines>();
            return line.gameObject.AddComponent<CanvasGroup>();
        }
    }
}
