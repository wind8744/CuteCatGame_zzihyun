using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>오늘의 골목(`UI_Daily`)을 만든다: 그날의 판, 그날의 가장 좋은 결과, 28일의 달력. 위에서 아래로 놓는다.</summary>
    internal static class DailyPageBuilder
    {
        internal const string CanvasName = "UI_Daily";

        private const int Columns = 7;
        private const float ColumnGap = 128f;
        private const float RowGap = 124f;
        private const float FirstRowY = 118f;

        // 카드 위의 전구 줄: 그림(240×84) 셋을 이어 건다
        private const float BulbScale = 1.3f;
        private const float BulbStep = 312f;
        private const float BulbLift = 30f;

        private static readonly Vector2 Middle = CardBuilder.Middle;

        public static DailyPage Build(int order)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, order, true);
            Image card = CardBuilder.Card(canvas, Vector2.zero, new Vector2(1000f, 1660f));
            Transform root = card.transform;
            CardBuilder.Label(root, "Title", MakjaStrings.DailyTitle, new Vector2(0f, 745f), new Vector2(820f, 110f), CardBuilder.TitleFont * 0.85f, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<DailyPage>();
            var page = new SerializedObject(component);
            BuildMatch(root, page);

            TextMeshProUGUI none = CardBuilder.Label(root, "NoResult", MakjaStrings.DailyNoResult, new Vector2(0f, 222f), new Vector2(880f, 62f), CardBuilder.SmallFont, UiPalette.SoftInk);
            TextMeshProUGUI result = CardBuilder.Label(root, "Result", MakjaStrings.DailyWonSeconds, new Vector2(0f, 222f), new Vector2(880f, 62f), 50f, UiPalette.Ink);
            var cells = new Object[DailyDiary.CalendarDays];
            for (int i = 0; i < cells.Length; i++) cells[i] = Cell(root, i);

            Button start = SceneKit.CreateButton(
                root, "StartButton", MakjaStrings.CupStart, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, -470f), new Vector2(640f, 176f), 76f, UiPalette.Ink);
            Button back = SceneKit.CreateButton(
                root, "BackButton", MakjaStrings.CupBack, CardBuilder.Secondary, SoundId.UiBack, Middle, new Vector2(0f, -668f), new Vector2(360f, CardBuilder.MinTouch), CardBuilder.BodyFont, UiPalette.Ink);

            SceneKit.SetObject(page, "_menu", MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu));
            SceneKit.SetObject(page, "_noResult", none.gameObject);
            SceneKit.SetObject(page, "_result", result.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObjects(page, "_cells", cells);
            SceneKit.SetObject(page, "_startButton", start);
            SceneKit.SetObject(page, "_backButton", back);
            SceneKit.SetKeys(
                page, ("_mapPrefix", MakjaStrings.MapPrefix), ("_mutatorPrefix", MakjaStrings.MutatorPrefix), ("_mutatorNotePrefix", MakjaStrings.MutatorNotePrefix),
                ("_noMutator", MakjaStrings.NoMutator), ("_wonSeconds", MakjaStrings.DailyWonSeconds), ("_wonPercent", MakjaStrings.DailyWonPercent),
                ("_lostSeconds", MakjaStrings.DailyLostSeconds), ("_lostPercent", MakjaStrings.DailyLostPercent));
            page.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(canvas, start, back, start, back);

            // 오늘의 골목은 시장의 전구 줄 아래다. 발치에는 참새.
            RectTransform topper = CardBuilder.Topper(canvas, card, 150f);
            for (int i = -1; i <= 1; i++) CardBuilder.Decor(topper, "Market", "SPR_Market_Bulbs", i * BulbStep, BulbLift, BulbScale);
            CardBuilder.Sparrows(CardBuilder.Footer(canvas, card, 130f), 240f, -26f);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        private static void BuildMatch(Transform root, SerializedObject page)
        {
            Image panel = SceneKit.CreateImage(root, "Match", CardBuilder.InnerPanel, Middle, new Vector2(0f, 474f), new Vector2(900f, 412f));
            panel.color = UiPalette.AllyFill;
            Transform at = panel.transform;
            TextMeshProUGUI map = CardBuilder.Label(at, "Map", MakjaStrings.MapPrefix + "Alley", new Vector2(-125f, 152f), new Vector2(430f, 78f), 62f, UiPalette.Ink);
            map.alignment = TextAlignmentOptions.CaplineRight;
            TextMeshProUGUI number = SceneKit.AddNumber(
                SceneKit.CreateRect(at, "Number", Middle, new Vector2(136f, 152f), new Vector2(60f, 78f)), 62f, UiPalette.Ink, TextAlignmentOptions.CaplineLeft);
            TextMeshProUGUI rule = CardBuilder.Label(at, "Mutator", MakjaStrings.NoMutator, new Vector2(0f, 84f), new Vector2(840f, 64f), 50f, UiPalette.Rush);
            TextMeshProUGUI note = CardBuilder.Label(
                at, "MutatorNote", MakjaStrings.MutatorNotePrefix + "Balloon", new Vector2(0f, 32f), new Vector2(840f, 54f), CardBuilder.SmallFont, UiPalette.SoftInk);

            Image hero = CardBuilder.Portrait(at, BalanceReport.Hero, CatPose.Stand, new Vector2(-320f, -66f), 150f, 0f);
            TitleBuilder.AddHeroFace(hero, CatPose.Stand);
            Image partner = Face(at, "Partner", BalanceReport.Mochi, -195f, 0.3f);
            CardBuilder.Label(at, "Versus", MakjaStrings.CardVersus, new Vector2(0f, -66f), new Vector2(120f, 70f), 54f, UiPalette.SoftInk);
            Image runner = Face(at, "EnemyRunner", BalanceReport.Nabi, 195f, 0.5f);
            Image mate = Face(at, "EnemyMate", BalanceReport.Kkami, 320f, 0.8f);
            TextMeshProUGUI first = CardBuilder.Label(at, "RunFirst", MakjaStrings.CardWeFirst, new Vector2(0f, -166f), new Vector2(840f, 56f), CardBuilder.SmallFont, UiPalette.Ink);
            TextMeshProUGUI second = CardBuilder.Label(at, "BlockFirst", MakjaStrings.CardWeBlock, new Vector2(0f, -166f), new Vector2(840f, 56f), CardBuilder.SmallFont, UiPalette.Ink);

            SceneKit.SetObject(page, "_map", map.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(page, "_courseNumber", number);
            SceneKit.SetObject(page, "_mutator", rule.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(page, "_mutatorNote", note.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(page, "_partner", partner);
            SceneKit.SetObject(page, "_enemyRunner", runner);
            SceneKit.SetObject(page, "_enemyMate", mate);
            SceneKit.SetObject(page, "_runFirst", first.gameObject);
            SceneKit.SetObject(page, "_blockFirst", second.gameObject);
        }

        private static Image Face(Transform parent, string name, string cat, float x, float phase)
        {
            Image face = CardBuilder.Portrait(parent, cat, CatPose.Stand, new Vector2(x, -70f), 140f, phase);
            face.name = name;
            return face;
        }

        private static CalendarCell Cell(Transform root, int index)
        {
            var position = new Vector2((index % Columns - (Columns - 1) * 0.5f) * ColumnGap, FirstRowY - index / Columns * RowGap);
            Image plate = SceneKit.CreateImage(root, "Day" + index, CardBuilder.InnerPanel, Middle, position, new Vector2(120f, 116f));
            Image won = SceneKit.CreateImage(plate.transform, "Won", "SPR_Stamp_Won", Middle, new Vector2(8f, -8f), new Vector2(90f, 90f));
            Image tried = SceneKit.CreateImage(plate.transform, "Tried", "SPR_Stamp_Tried", Middle, new Vector2(8f, -10f), new Vector2(76f, 76f));
            RectTransform rect = SceneKit.CreateRect(plate.transform, "Number", Middle, new Vector2(-26f, 32f), new Vector2(56f, 42f));
            TextMeshProUGUI number = SceneKit.AddNumber(rect, 34f, UiPalette.SoftInk);
            var component = plate.gameObject.AddComponent<CalendarCell>();
            var cell = new SerializedObject(component);
            SceneKit.SetObject(cell, "_plate", plate);
            SceneKit.SetObject(cell, "_number", number);
            SceneKit.SetObject(cell, "_won", won.gameObject);
            SceneKit.SetObject(cell, "_tried", tried.gameObject);
            SceneKit.Find(cell, "_todayColor").colorValue = UiPalette.Gold;
            cell.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }
    }
}
