using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.UI;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatPool.Editor
{
    /// <summary>Carom 씬을 처음부터 만든다 (PoolSceneBuilder 의 BuildGame 과 같은 꼴). 두 번 돌려도 같다.</summary>
    internal static class CaromSceneBuilder
    {
        private const float ReferenceWidth = 390f;
        private const float ReferenceHeight = 844f;

        public static void Build()
        {
            StableScene.Rebuild(PoolPaths.CaromScene, BuildScene);
        }

        private static void BuildScene()
        {
            Scene scene = UiSceneKit.OpenEmptied(PoolPaths.CaromScene, PoolPaths.TemplateScene, PoolSceneBuilder.Background, out Camera camera);
            UiSceneKit.CreateEventSystem(PoolPaths.UiActions);
            RectTransform canvas = UiSceneKit.CreateCanvas("UI_Carom", 0, new Vector2(ReferenceWidth, ReferenceHeight));

            // 당구대와 띠의 크기가 pt 라서 이 화면도 pt 로 맞춘다 (배율은 CaromScene 이 준다)
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            RectTransform padRect = UiSceneKit.CreateFill(canvas, "TouchPad");
            padRect.gameObject.AddComponent<Image>().color = Color.clear;
            var pad = padRect.gameObject.AddComponent<TouchPad>();
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            UiSceneKit.FitSafeArea(canvas, content);

            var table = new GameObject(nameof(CaromScene)).AddComponent<CaromScene>();
            SceneFields.Fill(
                table,
                ("_camera", camera),
                ("_scaler", scaler),
                ("_fitter", canvas.GetComponent<SafeAreaFitter>()),
                ("_pad", pad),
                ("_hall", PoolArtBuilder.Load<CaromHallAsset>(CaromPaths.Hall)),
                ("_feel", PoolArtBuilder.Load<CaromFeelAsset>(CaromPaths.Feel)),
                ("_handFeel", PoolArtBuilder.Load<PoolFeelAsset>(PoolPaths.PoolFeel)),
                ("_shapes", PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes)),
                ("_art", PoolArtBuilder.Load<CaromArtAsset>(CaromPaths.Art)),
                ("_room", PoolArtBuilder.Load<TableArtAsset>(PoolPaths.TableArt)),
                ("_looks", PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks)));
            var sounds = PoolArtBuilder.Load<SoundSetAsset>(PoolPaths.SoundSet);
            SceneFields.Fill(table.gameObject.AddComponent<CaromAudio>(), ("_table", table), ("_set", sounds));
            SceneFields.Fill(table.gameObject.AddComponent<CaromMusic>(), ("_table", table), ("_set", sounds));
            SceneFields.Fill(table.gameObject.AddComponent<CaromHaptics>(), ("_table", table));
            table.gameObject.AddComponent<BackdropYield>();

            CaromLines lines = AddLines(content, table);
            Button menu = PoolSceneBuilder.AddMenuButton(content);
            Button skip = PoolSceneBuilder.AddLessonSkip(content);
            skip.gameObject.SetActive(false);
            ResultBar result = AddResult(content);
            WonBeads beads = CaromBoardBuilder.AddWonBeads(content, result);
            BeadBoard board = CaromBoardBuilder.BuildBeads(content);
            CaromDuoPanel duo = CaromBoardBuilder.BuildDuo(content);
            SceneFields.Fill(new GameObject(nameof(CaromScreen)).AddComponent<CaromScreen>(), ("_table", table), ("_lines", lines), ("_board", board), ("_duo", duo), ("_result", result), ("_beads", beads), ("_menu", menu), ("_skip", skip));
            PoolAudioBuilder.AddButtonCues(scene);
            UiSceneKit.Save(scene);
        }

        private static CaromLines AddLines(Transform content, CaromScene table)
        {
            var lines = new GameObject(nameof(CaromLines)).AddComponent<CaromLines>();
            SceneFields.Fill(
                lines,
                ("_table", table),
                ("_threeCushions", AddNews(content, "BoardThree", GameText.CaromThree, "여기서는 쿠션 셋이다.")),
                ("_solved", AddNews(content, "BoardSolved", GameText.LessonSolved, "됐다.")),
                ("_ready", AddNews(content, "BoardReady", GameText.CaromReady, "연습은 끝! 이제 모찌와 한 판이다.")),
                ("_soft", AddNews(content, "BoardSoft", GameText.CaromSoft, "조금 약했다.")),
                ("_pulled", AddNews(content, "BoardPulled", GameText.CaromPulled, "앞발이 닿는 공은 끌려온다.")),
                ("_seatPrompt", PoolSceneBuilder.AddBandPrompt(content, "SeatPrompt", GameText.CaromSeat)),
                ("_saveFailed", AddNews(content, "BoardSaveFailed", GameText.SaveFailed, "저장하지 못했다.")),
                ("_otherBall", AddNews(content, "BoardOtherBall", GameText.CaromOtherBall, "남의 공을 건드렸다. 점수가 아니다.")),
                ("_duoAfter", AddNews(content, "BoardDuoAfter", GameText.DuoAfter, "진 쪽이 다음 판을 먼저 친다.")));
            SceneFields.FillArray(lines, "_duoSeats", PoolSceneBuilder.AddBandPrompt(content, "DuoSeat0", GameText.CaromSeatOf(0)), PoolSceneBuilder.AddBandPrompt(content, "DuoSeat1", GameText.CaromSeatOf(1)));
            SceneFields.FillArray(lines, "_passes", PoolSceneBuilder.AddPassBar(content, 0), PoolSceneBuilder.AddPassBar(content, 1));
            TMP_Text mochi = AddNews(content, "BoardMochi", GameText.CaromMochi, "모찌는 자리를 안 옮긴다.");
            TMP_Text nabi = AddNews(content, "BoardNabi", GameText.CaromNabi, "나비는 시계 방향으로 한 칸씩 옮긴다.");
            SceneFields.FillArray(
                lines,
                "_habits",
                mochi,
                mochi,
                nabi,
                nabi,
                AddNews(content, "BoardKkamiFour", GameText.CaromKkamiFour, "까미는 내가 둘째로 맞힐 공을 잡는다."),
                AddNews(content, "BoardKkamiThree", GameText.CaromKkamiThree, "까미는 늘 저에게 좋은 자리로 간다."));
            SceneFields.FillArray(
                lines,
                "_lessons",
                AddNews(content, "LessonFour1", GameText.CaromFour1, "빨간 공 둘을 다 맞히자."),
                AddNews(content, "LessonFour2", GameText.CaromFour2, "공 아래를 치면 돌아온다."),
                AddNews(content, "LessonFour3", GameText.CaromFour3, "저쪽이 잡은 공은 먼저 맞힌다."),
                AddNews(content, "LessonThree1", GameText.CaromThree1, "쿠션 둘을 거쳐 둘째 공에."),
                AddNews(content, "LessonThree2", GameText.CaromThree2, "공 옆을 치면 쿠션에서 꺾인다."),
                AddNews(content, "LessonThree3", GameText.CaromThree3, "고양이 앞 쿠션은 둘로 센다."));
            AddRow(lines, content, "_points", "BoardPoint", (GameText.CaromPoint, "둘 다 맞혔다! 이어 친다."), (GameText.CaromRivalPoint, "저쪽이 둘 다 맞혔다. 이어 친다."));
            AddRow(lines, content, "_noBalls", "BoardNoBall", (GameText.CaromNoBall, "아무 공도 못 맞혔다."), (GameText.CaromRivalNoBall, "저쪽은 아무 공도 못 맞혔다."));
            AddRow(lines, content, "_oneBalls", "BoardOneBall", (GameText.CaromOneBall, "하나만 맞혔다."), (GameText.CaromRivalOneBall, "저쪽은 하나만 맞혔다."));
            AddRow(lines, content, "_rivalBalls", "BoardRivalBall", (GameText.CaromRivalBall, "저쪽 공을 건드렸다. 점수가 아니다."), (GameText.CaromRivalMyBall, "저쪽이 내 공을 건드렸다. 점수가 아니다."));
            AddRow(lines, content, "_heldBalls", "BoardHeldBall", (GameText.CaromHeldBall, "잡힌 공을 나중에 맞혔다. 점수가 아니다."), (GameText.CaromRivalHeldBall, "저쪽이 잡힌 공을 나중에 맞혔다."));
            AddRow(lines, content, "_short", "BoardShort", (GameText.CaromShort1, "쿠션이 하나 모자랐다."), (GameText.CaromShort2, "쿠션이 둘 모자랐다."), (GameText.CaromShort3, "쿠션이 셋 모자랐다."));
            AddRow(lines, content, "_rivalShort", "BoardRivalShort", (GameText.CaromRivalShort1, "저쪽은 쿠션이 하나 모자랐다."), (GameText.CaromRivalShort2, "저쪽은 쿠션이 둘 모자랐다."), (GameText.CaromRivalShort3, "저쪽은 쿠션이 셋 모자랐다."));
            SceneFields.FillArray(
                lines,
                "_words",
                AddWord(content, "TipCentre", GameText.TipCentre, "가운데"),
                AddWord(content, "TipFollow", GameText.TipFollow, "밀기"),
                AddWord(content, "TipDraw", GameText.TipDraw, "끌기"),
                AddWord(content, "TipLeft", GameText.TipLeft, "왼쪽"),
                AddWord(content, "TipRight", GameText.TipRight, "오른쪽"));
            return lines;
        }

        private static TMP_Text AddNews(Transform content, string name, string key, string preview) => PoolSceneBuilder.AddBoardNews(content, name, key, preview);

        // 한 필드에 드는 줄 여럿
        private static void AddRow(CaromLines lines, Transform content, string field, string name, params (string Key, string Preview)[] texts)
        {
            SceneFields.FillArray(lines, field, texts.Select((text, i) => (Object)AddNews(content, name + i, text.Key, text.Preview)).ToArray());
        }

        // 큰 공 옆의 낱말. 자리는 띠가 정하므로 왼아래에서 잰다 (CaromLines 가 놓는다).
        private static TMP_Text AddWord(Transform parent, string name, string key, string preview)
        {
            const float Size = 18f;
            RectTransform rect = UiSceneKit.CreateRect(parent, name, Vector2.zero, new Vector2(60f, TableLayout.BandHeight * 0.5f), new Vector2(70f, 26f));
            return PoolUi.Labels.AddLabel(rect, key, preview, Size, PoolUi.LeastTextSize, PoolUi.Ink);
        }

        // 포켓볼의 결과 띠와 같은 자리와 크기다. 시각 대신 구슬이라 다음으로 가는 단추와 고르러 가는 단추의 글이 다르다.
        private static ResultBar AddResult(Transform content)
        {
            ResultBar bar = PoolSceneBuilder.AddResultBar(content);
            Transform row = bar.transform.Find("ResultActions");
            foreach (string name in new[] { "NextButton", "ClockButton" }) Object.DestroyImmediate(row.Find(name).gameObject);
            Button next = PoolUi.Stress(PoolUi.AddButton(row, "NextBeadButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.CaromNext, "다음 구슬", 21f));
            next.transform.SetAsFirstSibling();
            Button beads = PoolUi.AddButton(row, "BeadsButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.CaromBeads, "구슬판", 21f);
            SceneFields.Fill(bar, ("_next", next), ("_clock", beads));
            return bar;
        }
    }
}
