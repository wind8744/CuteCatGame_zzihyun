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
            SceneFields.Fill(table.gameObject.AddComponent<CaromHaptics>(), ("_table", table));
            table.gameObject.AddComponent<BackdropYield>();

            CaromLines lines = AddLines(content, table);
            Button menu = PoolSceneBuilder.AddMenuButton(content);
            SceneFields.Fill(new GameObject(nameof(CaromScreen)).AddComponent<CaromScreen>(), ("_table", table), ("_lines", lines), ("_result", AddResult(content)), ("_menu", menu));
            PoolAudioBuilder.AddButtonCues(scene);
            UiSceneKit.Save(scene);
        }

        private static CaromLines AddLines(Transform content, CaromScene table)
        {
            var lines = new GameObject(nameof(CaromLines)).AddComponent<CaromLines>();
            SceneFields.Fill(
                lines,
                ("_table", table),
                ("_habit", PoolSceneBuilder.AddBoardNews(content, "BoardHabit", GameText.CaromMochi, "모찌는 자리를 안 옮긴다.")),
                ("_point", PoolSceneBuilder.AddBoardNews(content, "BoardPoint", GameText.CaromPoint, "둘 다 맞혔다! 이어 친다.")),
                ("_noBall", PoolSceneBuilder.AddBoardNews(content, "BoardNoBall", GameText.CaromNoBall, "아무 공도 못 맞혔다.")),
                ("_oneBall", PoolSceneBuilder.AddBoardNews(content, "BoardOneBall", GameText.CaromOneBall, "하나만 맞혔다.")),
                ("_rivalBall", PoolSceneBuilder.AddBoardNews(content, "BoardRivalBall", GameText.CaromRivalBall, "저쪽 공을 건드렸다. 점수가 아니다.")),
                ("_heldBall", PoolSceneBuilder.AddBoardNews(content, "BoardHeldBall", GameText.CaromHeldBall, "잡힌 공을 나중에 맞혔다. 점수가 아니다.")),
                ("_seatPrompt", PoolSceneBuilder.AddBandPrompt(content, "SeatPrompt", GameText.CaromSeat)));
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

        // 큰 공 옆의 낱말. 자리는 띠가 정하므로 왼아래에서 잰다 (CaromLines 가 놓는다).
        private static TMP_Text AddWord(Transform parent, string name, string key, string preview)
        {
            const float Size = 18f;
            RectTransform rect = UiSceneKit.CreateRect(parent, name, Vector2.zero, new Vector2(60f, TableLayout.BandHeight * 0.5f), new Vector2(70f, 26f));
            return PoolUi.Labels.AddLabel(rect, key, preview, Size, PoolUi.LeastTextSize, PoolUi.Ink);
        }

        // 포켓볼의 결과 띠와 같은 자리와 크기다. 시계가 없으므로 그 단추가 나가기다 (S4 에서 구슬판이 된다).
        private static ResultBar AddResult(Transform content)
        {
            ResultBar bar = PoolSceneBuilder.AddResultBar(content);
            Transform row = bar.transform.Find("ResultActions");
            Object.DestroyImmediate(row.Find("ClockButton").gameObject);
            Button leave = PoolUi.AddButton(row, "LeaveButton", PoolUi.Middle, Vector2.zero, Vector2.zero, GameText.CaromLeave, "나가기", 21f);
            SceneFields.Fill(bar, ("_clock", leave));
            return bar;
        }
    }
}
