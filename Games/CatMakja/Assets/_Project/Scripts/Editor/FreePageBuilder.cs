using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using TMPro;

namespace CatGames.CatMakja.Editor
{
    /// <summary>자유 대전의 고르는 화면(`UI_Free`)을 만든다. 칸 하나가 단추 하나다: 누르면 다음 것으로 바뀐다.</summary>
    internal static class FreePageBuilder
    {
        internal const string CanvasName = "UI_Free";

        private const float SideX = 229f;
        private const float CaptionY = 46f;
        private const float ValueY = -22f;

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Vector2 HalfSize = new Vector2(440f, 160f);

        public static FreePage Build(int order)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, order, true);
            Image card = CardBuilder.Card(canvas, Vector2.zero, new Vector2(1000f, 1510f));
            Transform root = card.transform;
            CardBuilder.Label(root, "Title", MakjaStrings.FreeTitle, new Vector2(0f, 672f), new Vector2(820f, 104f), CardBuilder.TitleFont * 0.8f, UiPalette.Ink);

            Button map = Choice(root, "Map", MakjaStrings.FreeMap, new Vector2(-SideX, 538f), HalfSize);
            TextMeshProUGUI mapName = Value(map, MakjaStrings.MapPrefix + "Alley", 0f, 284f);
            Button course = Choice(root, "Course", MakjaStrings.FreeCourse, new Vector2(SideX, 538f), HalfSize);
            TextMeshProUGUI number = SceneKit.AddNumber(SceneKit.CreateRect(course.transform, "Value", Middle, new Vector2(0f, ValueY), new Vector2(200f, 80f)), 60f, UiPalette.Ink);

            Button partner = Choice(root, "Partner", MakjaStrings.FreePartner, new Vector2(-SideX, 366f), HalfSize);
            Image partnerFace = Face(partner, "Face", BalanceReport.Mochi, -90f);
            TextMeshProUGUI partnerName = Value(partner, MakjaStrings.CatPrefix + BalanceReport.Mochi, 62f, 180f);
            Button enemy = Choice(root, "Enemy", MakjaStrings.FreeEnemy, new Vector2(SideX, 366f), HalfSize);
            Image runner = Face(enemy, "Runner", BalanceReport.Nabi, -62f);
            Image mate = Face(enemy, "Mate", BalanceReport.Kkami, 62f);

            // 앞의 고양이가 깃발을 든다
            Image flag = SceneKit.CreateImage(enemy.transform, "Flag", MakjaViewBuilder.LoadSprite("Props", "SPR_FishFlag_A"), Middle, new Vector2(-128f, -10f), new Vector2(64f, 80f));
            flag.preserveAspect = true;

            Button level = Choice(root, "Level", MakjaStrings.FreeLevel, new Vector2(-SideX, 194f), HalfSize);
            TextMeshProUGUI levelName = Value(level, MakjaStrings.LevelPrefix + BalanceReport.Normal, 0f, 284f);
            Button turn = Choice(root, "Order", MakjaStrings.FreeOrder, new Vector2(SideX, 194f), HalfSize);
            TextMeshProUGUI turnName = Value(turn, MakjaStrings.FreeRunFirst, 0f, 284f);

            Button mutator = Choice(root, "Mutator", null, new Vector2(0f, 18f), new Vector2(898f, 168f));
            TextMeshProUGUI mutatorName = CardBuilder.Label(mutator.transform, "Value", MakjaStrings.NoMutator, new Vector2(0f, 34f), new Vector2(740f, 74f), 56f, UiPalette.Ink);
            TextMeshProUGUI mutatorNote = CardBuilder.Label(
                mutator.transform, "Note", MakjaStrings.NoMutatorNote, new Vector2(0f, -34f), new Vector2(760f, 54f), CardBuilder.SmallFont, UiPalette.SoftInk);

            // 누르지 않는 판이라 색이 다르다
            Image records = SceneKit.CreateImage(root, "Records", CardBuilder.InnerPanel, Middle, new Vector2(0f, -170f), new Vector2(898f, 168f));
            records.color = UiPalette.Tray;
            TextMeshProUGUI run = Record(records.transform, "Run", MakjaStrings.FreeBestRun, -SideX + 4f);
            TextMeshProUGUI hold = Record(records.transform, "Hold", MakjaStrings.FreeBestHold, SideX - 4f);
            TextMeshProUGUI note = CardBuilder.Label(root, "NoRecordNote", MakjaStrings.FreeNotCounted, new Vector2(0f, -286f), new Vector2(880f, 52f), CardBuilder.SmallFont, UiPalette.SoftInk);

            Button start = SceneKit.CreateButton(
                root, "StartButton", MakjaStrings.CupStart, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, -414f), new Vector2(640f, 176f), 76f, UiPalette.Ink);
            Button back = SceneKit.CreateButton(
                root, "BackButton", MakjaStrings.CupBack, CardBuilder.Secondary, SoundId.UiBack, Middle, new Vector2(0f, -600f), new Vector2(360f, CardBuilder.MinTouch), CardBuilder.BodyFont, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<FreePage>();
            var page = new SerializedObject(component);
            SceneKit.SetObject(page, "_menu", MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu));
            SceneKit.SetObject(page, "_mapButton", map);
            SceneKit.SetObject(page, "_courseButton", course);
            SceneKit.SetObject(page, "_partnerButton", partner);
            SceneKit.SetObject(page, "_enemyButton", enemy);
            SceneKit.SetObject(page, "_levelButton", level);
            SceneKit.SetObject(page, "_orderButton", turn);
            SceneKit.SetObject(page, "_mutatorButton", mutator);
            SceneKit.SetObject(page, "_map", Text(mapName));
            SceneKit.SetObject(page, "_courseNumber", number);
            SceneKit.SetObject(page, "_partnerName", Text(partnerName));
            SceneKit.SetObject(page, "_partner", partnerFace);
            SceneKit.SetObject(page, "_enemyRunner", runner);
            SceneKit.SetObject(page, "_enemyMate", mate);
            SceneKit.SetObject(page, "_level", Text(levelName));
            SceneKit.SetObject(page, "_order", Text(turnName));
            SceneKit.SetObject(page, "_mutator", Text(mutatorName));
            SceneKit.SetObject(page, "_mutatorNote", Text(mutatorNote));
            SceneKit.SetObject(page, "_run", Text(run));
            SceneKit.SetObject(page, "_hold", Text(hold));
            SceneKit.SetObject(page, "_noRecordNote", HudBuilder.Group(note, 0f));
            SceneKit.SetObject(page, "_startButton", start);
            SceneKit.SetObject(page, "_backButton", back);
            SceneKit.SetKeys(
                page, ("_mapPrefix", MakjaStrings.MapPrefix), ("_catPrefix", MakjaStrings.CatPrefix), ("_levelPrefix", MakjaStrings.LevelPrefix),
                ("_mutatorPrefix", MakjaStrings.MutatorPrefix), ("_mutatorNotePrefix", MakjaStrings.MutatorNotePrefix), ("_noMutator", MakjaStrings.NoMutator),
                ("_noMutatorNote", MakjaStrings.NoMutatorNote), ("_runFirst", MakjaStrings.FreeRunFirst), ("_blockFirst", MakjaStrings.FreeBlockFirst),
                ("_noRecord", MakjaStrings.FreeNoRecord), ("_seconds", MakjaStrings.RecordSeconds), ("_stopped", MakjaStrings.RecordStopped));
            page.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(canvas, start, back, map, course, partner, enemy, level, turn, mutator, start, back);

            // 마음대로 고르는 판은 옥상의 빨랫줄 아래다
            RectTransform topper = CardBuilder.Topper(canvas, card, 176f);
            CardBuilder.Decor(topper, "Rooftop", "SPR_Rooftop_Laundry_Still", 0f, 4f, 1.1f);
            CardBuilder.Sparrows(CardBuilder.Footer(canvas, card, 130f), -340f, -26f);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        // 고르는 칸: 위에 무엇인지, 오른쪽에 다음으로 가는 화살
        private static Button Choice(Transform root, string name, string captionKey, Vector2 position, Vector2 size)
        {
            Image plate = SceneKit.CreateImage(root, name, CardBuilder.InnerPanel, Middle, position, size);
            Button button = SceneKit.AddPlainButton(plate, SoundId.UiTap);
            if (captionKey != null)
            {
                CardBuilder.Label(plate.transform, "Caption", captionKey, new Vector2(0f, CaptionY), new Vector2(size.x - 120f, 50f), 40f, UiPalette.SoftInk);
            }

            Image arrow = SceneKit.CreateImage(
                plate.transform, "Arrow", MakjaViewBuilder.LoadSprite("Fx", "SPR_PlayerArrow_Idle"), Middle, new Vector2(size.x * 0.5f - 42f, 0f), new Vector2(46f, 40f));
            arrow.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return button;
        }

        private static TextMeshProUGUI Value(Button choice, string key, float x, float width)
        {
            return CardBuilder.Label(choice.transform, "Value", key, new Vector2(x, ValueY), new Vector2(width, 80f), 56f, UiPalette.Ink);
        }

        private static TextMeshProUGUI Record(Transform parent, string name, string captionKey, float x)
        {
            CardBuilder.Label(parent, name + "Caption", captionKey, new Vector2(x, 40f), new Vector2(410f, 50f), 40f, UiPalette.SoftInk);
            return CardBuilder.Label(parent, name, MakjaStrings.FreeNoRecord, new Vector2(x, -28f), new Vector2(410f, 76f), 56f, UiPalette.Ink);
        }

        private static Image Face(Button choice, string name, string cat, float x)
        {
            Image face = CardBuilder.Portrait(choice.transform, cat, CatPose.Stand, new Vector2(x, -20f), 112f, 0f);
            face.name = name;
            return face;
        }

        private static LocalizeStringEvent Text(TextMeshProUGUI label)
        {
            return label.GetComponent<LocalizeStringEvent>();
        }
    }
}
