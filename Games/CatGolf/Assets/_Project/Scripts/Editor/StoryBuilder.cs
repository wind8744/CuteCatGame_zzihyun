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

        private static Vector2 CatPivot => new Vector2(0.5f, 4f / 256f);
        private static Vector2 PickPivot => new Vector2(0.357143f, 0.191304f);
        private static Vector2 RollPivot => new Vector2(0.148936f, 0.313333f);

        public static StoryScreen AddStory(RectTransform canvas, out RectTransform area)
        {
            RectTransform root = AddPaper(canvas, "StoryScreen");
            area = UiSceneKit.CreateFill(root, "Area");
            var content = area.gameObject.AddComponent<CanvasGroup>();
            RectTransform frame = AddFrame(area, "StoryFrame", out Image picture);
            Image cat = AddCat(frame, "StoryCat", new Vector2(0.24f, 0.09f));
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
            root.gameObject.SetActive(false);
            return story;
        }

        public static EndingScreen AddEnding(RectTransform canvas, out RectTransform area)
        {
            RectTransform root = AddPaper(canvas, "EndingScreen");
            area = UiSceneKit.CreateFill(root, "Area");
            RectTransform scene = UiSceneKit.CreateFill(area, "Scene");
            RectTransform frame = AddFrame(scene, "EndingFrame", out Image picture);
            RectTransform shoesRect = UiSceneKit.CreateRect(frame, "Shoes", new Vector2(0.43f, 0.31f), Vector2.zero, new Vector2(360f, 190f) * (PixelToPoint * ShoesScale));
            shoesRect.pivot = new Vector2(0.5f, 0.115789f);
            Image shoes = AddEmptyPicture(shoesRect);
            Image cat = AddCat(frame, "EndingCat", new Vector2(0.24f, 0.06f));
            RollingBall sceneBall = AddBall(frame, "SceneBall", Vector2.zero);
            Image pick = AddHand(frame, "PickHand", Vector2.zero, new Vector2(420f, 460f), PickPivot);
            Image roll = AddHand(frame, "RollHand", Vector2.zero, new Vector2(470f, 300f), RollPivot);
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
            Image stageHand = AddHand(stage, "StageHand", Middle, new Vector2(470f, 300f), RollPivot);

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

        private static RectTransform AddPaper(RectTransform canvas, string name)
        {
            RectTransform root = UiSceneKit.CreateFill(canvas, name);
            root.gameObject.AddComponent<Image>().color = Paper;
            root.gameObject.AddComponent<CanvasGroup>();
            return root;
        }

        // 그림 밖으로 나간 손과 공은 잘린다
        private static RectTransform AddFrame(RectTransform area, string name, out Image picture)
        {
            RectTransform frame = UiSceneKit.CreateRect(area, name, Top, new Vector2(0f, -FrameTop - FrameHeight * 0.5f), new Vector2(FrameWidth, FrameHeight));
            frame.gameObject.AddComponent<RectMask2D>();
            picture = AddEmptyPicture(UiSceneKit.CreateFill(frame, name + "Picture"));
            return frame;
        }

        private static Image AddCat(RectTransform parent, string name, Vector2 anchor)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, Vector2.zero, Vector2.one * CatSize);
            rect.pivot = CatPivot;
            return AddEmptyPicture(rect);
        }

        private static Image AddHand(RectTransform parent, string name, Vector2 anchor, Vector2 pixels, Vector2 pivot)
        {
            RectTransform rect = UiSceneKit.CreateRect(parent, name, anchor, Vector2.zero, pixels * PixelToPoint);
            rect.pivot = pivot;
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
