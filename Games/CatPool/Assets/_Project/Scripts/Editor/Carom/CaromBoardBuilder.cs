using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.UI.SceneBuilding;
using TMPro;

namespace CatGames.CatPool.Editor
{
    /// <summary>구슬판과 둘이서의 판 고르기를 짠다 (M2 §5.2, §5.11). 벽시계와 같이 가장 작은 화면 (320×568) 에 꼭 맞는 크기로 짜고 나머지는 FitBox 가 키운다.</summary>
    internal static class CaromBoardBuilder
    {
        private const float GamesY = 202f;
        private const float GamesX = 77f;
        private const float GamesWidth = 148f;
        private const float Touch = 44f;
        private const float RowsTop = 130f;
        private const float RowStep = 92f;
        private const float RowWidth = 312f;

        // 밑의 단추 줄. 하던 판을 접을지 묻는 답도 여기 선다.
        private const float PlayY = -179f;
        private const float PlayHeight = 60f;

        internal static BeadBoard BuildBeads(Transform content)
        {
            var shapes = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes);
            var hall = PoolArtBuilder.Load<CaromHallAsset>(CaromPaths.Hall);
            RectTransform root = PoolTitleBuilder.AddPanel(content, "Beads", GameText.CaromTitle, "옆 당구대", shapes, out RectTransform box, out Button back);
            var board = root.gameObject.AddComponent<BeadBoard>();
            ChoiceButton[] games = AddGames(box, shapes);
            var cells = new Object[CaromCell.Count];
            var habits = new Object[CaromCell.Rivals];
            for (int rival = 0; rival < CaromCell.Rivals; rival++) habits[rival] = AddRival(box, rival, hall.Rivals[rival].ToRival().Cat, shapes, cells);

            // 고른 칸의 목표. 둘째 줄에 칸의 이름과 가장 길게 이어 친 수가 선다.
            const float CardY = -123f;
            RectTransform card = PoolUi.AddPlate(box, "Card", PoolUi.Middle, new Vector2(0f, CardY), new Vector2(RowWidth, 42f), out _);
            TMP_Text terms = PoolUi.AddLine(card, "Terms", new Vector2(0f, 9f), new Vector2(292f, 20f), 16f);
            TMP_Text step = PoolUi.AddLine(card, "StepName", new Vector2(0f, -10f), new Vector2(292f, 18f), 14f);
            TMP_Text closed = PoolUi.AddLabel(card, "Closed", Vector2.zero, new Vector2(292f, 26f), GameText.CaromClosed, "앞 구슬을 먼저 얻자.", 17f);

            RectTransform actions = UiSceneKit.CreateFill(box, "Actions");
            Button play = PoolUi.Stress(PoolUi.AddButton(actions, "PlayButton", PoolUi.Middle, new Vector2(-52f, PlayY), new Vector2(184f, PlayHeight), GameText.TitleStart, "시작"));
            Button resume = PoolUi.Stress(PoolUi.AddButton(actions, "ResumeButton", PoolUi.Middle, new Vector2(-52f, PlayY), new Vector2(184f, PlayHeight), GameText.NightResume, "이어 하기"));
            Button duo = PoolUi.AddButton(actions, "DuoButton", PoolUi.Middle, new Vector2(96f, PlayY), new Vector2(96f, PlayHeight), GameText.DuoTitle, "둘이서", 21f);
            Button lessons = PoolUi.AddButton(actions, "LessonsButton", PoolUi.Middle, new Vector2(0f, -232f), new Vector2(120f, Touch), GameText.CaromLessons, "연습", 18f);

            // 글 단추다: 바탕은 안 보이고 누르는 자리만 있다
            lessons.image.color = Color.clear;
            TapGuard guard = PoolUi.AddGuard(root);
            CaromFold fold = AddFold(box, "Beads", CardY, guard, card.gameObject, actions.gameObject);
            SaveNotice notice = PoolClockBuilder.AddNotice(box, new Vector2(0f, -270f), new Vector2(300f, 18f));
            SceneFields.Fill(
                board,
                ("_hall", hall),
                ("_back", back),
                ("_terms", terms),
                ("_step", step),
                ("_closed", closed),
                ("_play", play),
                ("_resume", resume),
                ("_duo", duo),
                ("_lessons", lessons),
                ("_fold", fold),
                ("_notice", notice),
                ("_guard", guard));
            SceneFields.FillArray(board, "_games", games);
            SceneFields.FillArray(board, "_cells", cells);
            SceneFields.FillArray(board, "_habits", habits);
            root.gameObject.SetActive(false);
            return board;
        }

        internal static CaromDuoPanel BuildDuo(Transform content)
        {
            var shapes = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes);
            var looks = PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks);
            RectTransform root = PoolTitleBuilder.AddPanel(content, "CaromDuo", GameText.DuoTitle, "둘이서", shapes, out RectTransform box, out Button back);
            var panel = root.gameObject.AddComponent<CaromDuoPanel>();
            ChoiceButton[] games = AddGames(box, shapes);
            PoolUi.AddLabel(box, "DuoLine", new Vector2(0f, 162f), new Vector2(300f, 24f), GameText.DuoLine, "폰 하나로 번갈아 친다.", 17f);
            var less = new Object[CaromMatch.Sides];
            var more = new Object[CaromMatch.Sides];
            var targets = new Object[CaromMatch.Sides];
            Image mine = null;
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                const float StepY = -56f;
                string name = "Side" + side;
                RectTransform plate = PoolUi.AddPlate(box, name, PoolUi.Middle, new Vector2(side == 0 ? -GamesX : GamesX, 54f), new Vector2(GamesWidth, 178f), out _);
                PoolUi.AddImage(plate, name + "Mark", new Vector2(-48f, 62f), Vector2.one * 28f, shapes.MarkOf(side), PoolPalette.Of(side));
                CatLooksAsset.Look look = side == CaromPlay.Me ? looks.Mine(FurChoice.Cheese) : looks.Find(SecondCat);
                Image face = PoolUi.AddImage(plate, name + "Face", new Vector2(8f, 38f), Vector2.one * 78f, look.Bust, look.Tint);
                face.preserveAspect = true;
                if (side == CaromPlay.Me) mine = face;
                PoolUi.AddLabel(plate, name + "Label", new Vector2(0f, -17f), new Vector2(130f, 22f), GameText.CaromTarget, "목표 점수", 15f);
                less[side] = AddStep(plate, name + "LessButton", new Vector2(-46f, StepY), false, shapes);
                more[side] = AddStep(plate, name + "MoreButton", new Vector2(46f, StepY), true, shapes);
                targets[side] = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(plate, name + "Target", PoolUi.Middle, new Vector2(0f, StepY), new Vector2(40f, 40f)), PoolStrings.EnglishCode, 32f, PoolUi.Ink);
            }

            RectTransform cushionRow = UiSceneKit.CreateRect(box, "CushionRow", PoolUi.Middle, new Vector2(0f, -70f), new Vector2(RowWidth, 48f));
            var cushions = new Object[CaromDeal.MostCushions - CaromDeal.LeastCushions + 1];
            for (int i = 0; i < cushions.Length; i++) cushions[i] = AddChoice(cushionRow, "Cushions" + i, new Vector2(i == 0 ? -GamesX : GamesX, 0f), GameText.CushionsOf(CaromDeal.LeastCushions + i), "쿠션", shapes);

            RectTransform actions = UiSceneKit.CreateFill(box, "Actions");
            Button play = PoolUi.Stress(PoolUi.AddButton(actions, "DuoPlayButton", PoolUi.Middle, new Vector2(0f, PlayY), new Vector2(216f, PlayHeight), GameText.TitleStart, "시작"));
            Button resume = PoolUi.Stress(PoolUi.AddButton(actions, "DuoResumeButton", PoolUi.Middle, new Vector2(0f, PlayY), new Vector2(216f, PlayHeight), GameText.NightResume, "이어 하기"));
            TapGuard guard = PoolUi.AddGuard(root);
            CaromFold fold = AddFold(box, "Duo", -123f, guard, actions.gameObject);
            SceneFields.Fill(panel, ("_looks", looks), ("_mine", mine), ("_back", back), ("_cushionRow", cushionRow.gameObject), ("_play", play), ("_resume", resume), ("_fold", fold), ("_guard", guard));
            SceneFields.FillArray(panel, "_games", games);
            SceneFields.FillArray(panel, "_less", less);
            SceneFields.FillArray(panel, "_more", more);
            SceneFields.FillArray(panel, "_targets", targets);
            SceneFields.FillArray(panel, "_cushions", cushions);
            root.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>결과 띠의 왼쪽 위에 그 고양이의 구슬 셋을 세운다. 나는 구슬은 띠보다 위에 그려진다.</summary>
        internal static WonBeads AddWonBeads(RectTransform content, ResultBar bar)
        {
            const float Size = 20f;
            const float Step = 22f;
            const float Left = -138f;
            const float Y = 26f;
            var shapes = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes);
            RectTransform row = UiSceneKit.CreateRect(bar.transform, nameof(WonBeads), PoolUi.Middle, new Vector2(Left + Step, Y), new Vector2(Step * CaromRival.Steps, Size));
            AddWire(row, Step * CaromRival.Steps, shapes);
            var full = new Object[CaromRival.Steps];
            var empty = new Object[CaromRival.Steps];
            for (int i = 0; i < CaromRival.Steps; i++) AddBead(row, new Vector2((i - 1) * Step, 0f), Size, shapes, out full[i], out empty[i]);

            // 칠판에서 떠난다
            RectTransform from = UiSceneKit.CreateRect(content, "BeadFrom", new Vector2(0.5f, 1f), new Vector2(0f, -65f), Vector2.zero);
            Image flying = PoolUi.AddImage(content, "FlyingBead", Vector2.zero, Vector2.one * Size, Bead, PoolPalette.Of(CaromPlay.Me));
            flying.gameObject.SetActive(false);
            var beads = row.gameObject.AddComponent<WonBeads>();
            SceneFields.Fill(beads, ("_flying", flying.rectTransform), ("_from", from));
            SceneFields.FillArray(beads, "_full", full);
            SceneFields.FillArray(beads, "_empty", empty);
            row.gameObject.SetActive(false);
            return beads;
        }

        private static Sprite Bead => PoolArtBuilder.Load<CaromArtAsset>(CaromPaths.Art).Bead;

        // 둘이서의 둘째 편으로 앉는 고양이 (CaromScene 과 같다)
        private static string SecondCat => PoolArtBuilder.Load<CaromHallAsset>(CaromPaths.Hall).Rivals[0].ToRival().Cat;

        private static ChoiceButton[] AddGames(Transform box, PoolShapesAsset shapes)
        {
            return new[]
            {
                AddChoice(box, "GameFour", new Vector2(-GamesX, GamesY), GameText.NameOf(CaromGame.Four), "사구", shapes),
                AddChoice(box, "GameThree", new Vector2(GamesX, GamesY), GameText.NameOf(CaromGame.Three), "삼구", shapes),
            };
        }

        private static ChoiceButton AddChoice(Transform parent, string name, Vector2 position, string key, string preview, PoolShapesAsset shapes)
        {
            PoolUi.AddPlate(parent, name, PoolUi.Middle, position, new Vector2(GamesWidth, Touch), out Image plate);
            PoolUi.AddLabel(plate.transform, name + "Text", new Vector2(6f, 0f), new Vector2(108f, 28f), key, preview, 20f);
            return PoolSettingsBuilder.AddChoice(plate, shapes, new Vector2(-58f, 0f));
        }

        // 한 줄에 고양이 하나: 위에 머리와 이름과 구슬 셋, 밑에 버릇 한 줄
        private static TMP_Text AddRival(Transform box, int rival, string cat, PoolShapesAsset shapes, Object[] cells)
        {
            const float Top = 14f;
            const float FirstBead = 30f;
            const float BeadStep = 50f;
            const float WireEnds = 36f;
            string name = "Rival" + rival;
            RectTransform row = PoolUi.AddPlate(box, name, PoolUi.Middle, new Vector2(0f, RowsTop - RowStep * rival), new Vector2(RowWidth, RowStep - 6f), out _);
            CatLooksAsset.Look look = PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks).Find(cat);
            PoolUi.AddImage(row, name + "Face", new Vector2(-124f, Top), Vector2.one * 48f, look.Bust, look.Tint).preserveAspect = true;
            TMP_Text label = PoolUi.AddLabel(row, name + "Name", new Vector2(-48f, Top), new Vector2(88f, 28f), GameText.CatOf(cat), cat, 21f);
            label.alignment = TextAlignmentOptions.CaplineLeft;
            RectTransform wire = UiSceneKit.CreateRect(row, name + "Wire", PoolUi.Middle, new Vector2(FirstBead + BeadStep, Top), Vector2.zero);
            AddWire(wire, BeadStep * (CaromRival.Steps - 1) + WireEnds, shapes);
            for (int step = 0; step < CaromRival.Steps; step++) cells[rival * CaromRival.Steps + step] = AddCell(row, "Bead" + rival + step, new Vector2(FirstBead + BeadStep * step, Top), shapes);
            return PoolUi.AddLine(row, name + "Habit", new Vector2(0f, -26f), new Vector2(292f, 22f), 15f);
        }

        private static BeadCell AddCell(Transform row, string name, Vector2 place, PoolShapesAsset shapes)
        {
            const float Size = 48f;
            const float BeadSize = 32f;
            RectTransform rect = UiSceneKit.CreateRect(row, name, PoolUi.Middle, place, Vector2.one * Size);
            var touch = rect.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button button = UiSceneKit.AddButton(touch);
            Image picked = PoolUi.AddImage(rect, "Picked", Vector2.zero, Vector2.one * (Size - 2f), shapes.Disc, PoolPalette.Lamp);
            picked.transform.SetAsFirstSibling();
            AddBead(rect, Vector2.zero, BeadSize, shapes, out Object full, out Object empty);
            Image going = PoolUi.AddImage(rect, "Going", new Vector2(15f, -15f), Vector2.one * 20f, shapes.Disc, PoolUi.Ink);
            Image goingMark = PoolUi.AddImage(rect, "GoingMark", new Vector2(16f, -15f), Vector2.one * 11f, shapes.Chevron, PoolPalette.Chalk);
            var cell = rect.gameObject.AddComponent<BeadCell>();
            SceneFields.Fill(cell, ("_button", button), ("_picked", picked), ("_full", full), ("_empty", empty), ("_going", going), ("_goingMark", goingMark));
            return cell;
        }

        // 구슬은 줄에 꿰여 있다. 빈 구슬은 줄이 비치지 않는 흰 알이다.
        private static void AddBead(Transform parent, Vector2 place, float size, PoolShapesAsset shapes, out Object full, out Object empty)
        {
            empty = PoolUi.AddImage(parent, "Empty", place, Vector2.one * size, Bead, Color.white);
            full = PoolUi.AddImage(parent, "Full", place, Vector2.one * size, Bead, PoolPalette.Of(CaromPlay.Me));
        }

        private static void AddWire(Transform parent, float length, PoolShapesAsset shapes)
        {
            PoolUi.AddImage(parent, "Wire", Vector2.zero, new Vector2(length, 2.5f), shapes.Square, PoolPalette.Slot);
        }

        private static Button AddStep(Transform parent, string name, Vector2 place, bool isMore, PoolShapesAsset shapes)
        {
            PoolUi.AddPlate(parent, name, PoolUi.Middle, place, Vector2.one * Touch, out Image plate);
            PoolUi.AddImage(plate.transform, name + "Bar", Vector2.zero, new Vector2(16f, 4f), shapes.Square, PoolUi.Ink);
            if (isMore) PoolUi.AddImage(plate.transform, name + "Post", Vector2.zero, new Vector2(4f, 16f), shapes.Square, PoolUi.Ink);
            return UiSceneKit.AddButton(plate);
        }

        // 카드와 단추의 자리에서 묻는다
        private static CaromFold AddFold(Transform box, string name, float y, TapGuard guard, params GameObject[] behind)
        {
            RectTransform root = UiSceneKit.CreateFill(box, name + "Fold");
            RectTransform plate = PoolUi.AddPlate(root, name + "FoldPlate", PoolUi.Middle, new Vector2(0f, y), new Vector2(RowWidth, 42f), out _);
            TMP_Text line = PoolUi.AddLine(plate, name + "FoldLine", Vector2.zero, new Vector2(292f, 30f), 20f);
            Button yes = PoolUi.AddButton(root, name + "FoldYesButton", PoolUi.Middle, new Vector2(-79f, PlayY), new Vector2(150f, PlayHeight), GameText.FoldYes, "접는다", 21f);
            Button no = PoolUi.AddButton(root, name + "FoldNoButton", PoolUi.Middle, new Vector2(79f, PlayY), new Vector2(150f, PlayHeight), GameText.FoldNo, "그대로 둔다", 21f);
            var fold = root.gameObject.AddComponent<CaromFold>();
            SceneFields.Fill(fold, ("_line", line), ("_yes", yes), ("_no", no), ("_guard", guard));
            SceneFields.FillArray(fold, "_behind", behind);
            root.gameObject.SetActive(false);
            return fold;
        }
    }
}
