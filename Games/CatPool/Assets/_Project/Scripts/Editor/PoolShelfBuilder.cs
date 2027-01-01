using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.UI.SceneBuilding;
using TMPro;

namespace CatGames.CatPool.Editor
{
    /// <summary>한 수의 목록을 짠다 (허브 §9): 맨 위에 이름과 푼 수, 그 밑에 달력과 오늘의 한 수, 밑에 여섯 줄. 벽시계와 같은 크기의 상자다.</summary>
    internal static class PoolShelfBuilder
    {
        private const float Width = 320f;
        private const float Height = 560f;
        private const float HeadY = 252f;
        private const float TodayY = 168f;
        private const float RowsTop = 104f;
        private const float RowStep = 63f;
        private const float CellSize = 44f;
        private const float CellStep = 50f;

        internal static ShelfPanel Build(Transform parent)
        {
            RectTransform root = UiSceneKit.CreateFill(parent, nameof(ShelfPanel));
            RectTransform box = PoolUi.AddFitBox(root, "ShelfBox", new Vector2(Width, Height));
            var shapes = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes);
            var panel = root.gameObject.AddComponent<ShelfPanel>();
            PoolUi.AddShop(box);
            Button back = PoolClockBuilder.AddBack(box, shapes, HeadY);
            back.name = "ShelfBackButton";
            PoolUi.AddLabel(box, "ShelfTitle", new Vector2(0f, HeadY), new Vector2(150f, 34f), GameText.ShelfTitle, "한 수", 25f);
            TextMeshProUGUI count = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(box, "SolvedCount", PoolUi.Middle, new Vector2(114f, HeadY), new Vector2(76f, 28f)), PoolStrings.EnglishCode, 19f, PoolUi.Ink);
            count.alignment = TextAlignmentOptions.CaplineRight;

            RectTransform today = PoolUi.AddPlate(box, "TodayPlate", PoolUi.Middle, new Vector2(0f, TodayY), new Vector2(312f, 116f), out _);
            DayCalendar calendar = AddCalendar(today, shapes);
            TMP_Text todayTitle = PoolUi.AddLine(today, "TodayTitle", new Vector2(74f, 43f), new Vector2(134f, 20f), 18f);
            TMP_Text todayDate = PoolUi.AddLine(today, "TodayDate", new Vector2(74f, 24f), new Vector2(134f, 17f), 14f);
            TMP_Text todayKind = PoolUi.AddLine(today, "TodayKind", new Vector2(74f, 7f), new Vector2(134f, 17f), 15f);
            Button todayButton = PoolUi.AddButton(today, "TodayButton", PoolUi.Middle, new Vector2(74f, -28f), new Vector2(128f, 44f), GameText.ClockPlay, "친다", 21f);
            PoolUi.Stress(todayButton);
            TMP_Text todayAgain = PoolUi.AddLabel(todayButton.transform, "TodayAgainText", Vector2.zero, new Vector2(110f, 28f), GameText.ShelfAgain, "다시 친다", 20f);

            // 여섯 줄은 종이 한 장에 적혀 있다: 벽지의 줄무늬와 굽도리에 글이 묻히지 않는다
            const float PageTop = 107f;
            const float PageBottom = -280f;
            PoolUi.AddPlate(box, "ShelfPage", PoolUi.Middle, new Vector2(0f, (PageTop + PageBottom) * 0.5f), new Vector2(312f, PageTop - PageBottom), out _);
            var cells = new Object[OneShot.BookCount];
            var locks = new Object[OneShot.BookCount / OneShot.PerKind];
            var kinds = new Object[locks.Length];
            for (int kind = 0; kind < locks.Length; kind++)
            {
                float top = RowsTop - RowStep * kind;
                TMP_Text name = PoolUi.AddLabel(box, "Kind" + kind, new Vector2(-77f, top - 9f), new Vector2(144f, 18f), GameText.KindOf((OneShotKind)kind), "넣기", 15f);
                name.alignment = TextAlignmentOptions.CaplineLeft;
                kinds[kind] = name;
                TMP_Text lockLine = PoolUi.AddLine(box, "Lock" + kind, new Vector2(74f, top - 9f), new Vector2(146f, 18f), 14f);
                lockLine.alignment = TextAlignmentOptions.CaplineRight;
                locks[kind] = lockLine;
                for (int i = 0; i < OneShot.PerKind; i++)
                {
                    var place = new Vector2((i - (OneShot.PerKind - 1) * 0.5f) * CellStep, top - 18f - CellSize * 0.5f);
                    int index = kind * OneShot.PerKind + i;
                    cells[index] = AddCell(box, index + 1, place, shapes);
                }
            }

            TMP_Text why = PoolUi.AddLine(box, "WhyLocked", Vector2.zero, new Vector2(298f, 18f), 15f);
            why.gameObject.SetActive(false);
            SceneFields.Fill(
                panel,
                ("_why", why),
                ("_todayTitle", todayTitle),
                ("_todayDate", todayDate),
                ("_todayPlay", todayButton.transform.GetChild(0).gameObject),
                ("_todayAgain", todayAgain.gameObject),
                ("_shelf", PoolArtBuilder.Load<OneShotShelfAsset>(PoolPaths.OneShotShelf)),
                ("_count", count),
                ("_calendar", calendar),
                ("_todayKind", todayKind),
                ("_todayButton", todayButton),
                ("_back", back));
            SceneFields.FillArray(panel, "_cells", cells);
            SceneFields.FillArray(panel, "_kinds", kinds);
            SceneFields.FillArray(panel, "_locks", locks);
            return panel;
        }

        private static ShelfCell AddCell(Transform box, int number, Vector2 place, PoolShapesAsset shapes)
        {
            RectTransform rect = PoolUi.AddPlate(box, "Problem" + number, PoolUi.Middle, place, Vector2.one * CellSize, out Image plate);
            Button button = UiSceneKit.AddButton(plate);

            // 흐린 정도는 ShelfCell 이 정한다. 단추의 색까지 겹치면 숫자와 어긋난다.
            button.transition = Selectable.Transition.None;
            Image print = PoolUi.AddImage(rect, "Solved", Vector2.zero, Vector2.one * 34f, shapes.PawPrint, Print);
            TextMeshProUGUI text = PoolUi.Labels.AddNumber(UiSceneKit.CreateRect(rect, "Number", PoolUi.Middle, Vector2.zero, new Vector2(38f, 30f)), PoolStrings.EnglishCode, 19f, PoolUi.Ink);
            text.text = number.ToString();
            var cell = rect.gameObject.AddComponent<ShelfCell>();
            SceneFields.Fill(cell, ("_button", button), ("_plate", plate), ("_print", print), ("_number", text));
            return cell;
        }

        private static Color Print => Color.Lerp(PoolPalette.Of(MatchPlay.Me), Color.white, 0.25f);

        private static DayCalendar AddCalendar(Transform plate, PoolShapesAsset shapes)
        {
            const float Step = 20f;
            const float LeftX = -132f;
            const float TopY = 21f;
            RectTransform rect = UiSceneKit.CreateRect(plate, nameof(DayCalendar), PoolUi.Middle, Vector2.zero, Vector2.zero);
            var calendar = rect.gameObject.AddComponent<DayCalendar>();
            var weekdays = new Object[OneShotDays.DaysPerWeek];
            for (int i = 0; i < weekdays.Length; i++) weekdays[i] = PoolUi.AddLine(rect, "Weekday" + i, new Vector2(LeftX + Step * i, TopY + 20f), new Vector2(Step, 18f), 13f);
            Image today = PoolUi.AddImage(rect, "Today", Vector2.zero, Vector2.one * 25f, shapes.RingInk, PoolUi.Ink);
            var dots = new Object[DayCalendar.Count];
            var prints = new Object[DayCalendar.Count];
            var numbers = new Object[DayCalendar.Count];
            for (int i = 0; i < dots.Length; i++)
            {
                var place = new Vector2(LeftX + Step * (i % OneShotDays.DaysPerWeek), TopY - Step * (i / OneShotDays.DaysPerWeek));
                dots[i] = PoolUi.AddImage(rect, "Day" + i, place, Vector2.one * 5f, shapes.Disc, Color.Lerp(PoolUi.Ink, Color.white, 0.5f));
                prints[i] = PoolUi.AddImage(rect, "DaySolved" + i, place, Vector2.one * 19f, shapes.PawPrint, Print);
                numbers[i] = PoolUi.AddLine(rect, "DayNumber" + i, place, new Vector2(Step, 18f), 13f);
            }

            SceneFields.Fill(calendar, ("_today", today.rectTransform));
            SceneFields.FillArray(calendar, "_weekdays", weekdays);
            SceneFields.FillArray(calendar, "_dots", dots);
            SceneFields.FillArray(calendar, "_prints", prints);
            SceneFields.FillArray(calendar, "_numbers", numbers);
            return calendar;
        }
    }
}
