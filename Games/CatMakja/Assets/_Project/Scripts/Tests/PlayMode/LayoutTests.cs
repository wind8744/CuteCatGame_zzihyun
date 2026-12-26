using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 타이틀, 카드, HUD(왼손도), 일시정지, 결과의 배치를 작은 폰, 긴 폰 둘, iPad 의 크기에서 두 언어로 본다: 세이프에어리어 안, 44 pt 이상의 누르는 자리, 넘치지 않는 글자.
    /// CATMAKJA_CAPTURE_DIR 을 주면 같은 화면을 그림으로 남긴다.
    /// </summary>
    public sealed partial class LayoutTests : GameSceneTestBase
    {
        private const string DirVariable = "CATMAKJA_CAPTURE_DIR";
        private const float MinTouchPoints = 44f;

        // 본문은 14 pt 상당이다. 750×1334 에서 캔버스의 40 이 13.9 pt 라 그만큼은 봐준다.
        private const float MinTextPoints = 13.8f;
        private const float MinTagPoints = 11f;

        // 기기가 알려 주는 DPI: 조작의 크기를 엄지에 맞추는 데 쓴다 (ControlSizer)
        private const float PhoneDpi = 326f;
        private const float RetinaDpi = 460f;
        private const float PadDpi = 264f;
        private const float CanvasDistance = 1f;
        private const float EdgeTolerance = 0.5f;
        private const int DepthBits = 24;
        private const int FrontOrder = 20000;
        private const float Blink = 0.0001f;
        private const int SettleFrames = 30;
        private const float SettleSeconds = 0.5f;
        private const float PictureY = 9f;
        private const float BlockSeconds = 2.5f;
        private const string ReadyScreen = "ready";
        private const string BlockReadyScreen = "block_ready";
        private const string ReadyEndScreen = "ready_end";
        private const float ReadyEndSeconds = 1.4f;

        // 타이틀의 메뉴에서 단추가 가리면 안 되는 것: 로고 둘 (지금 언어의 것만 켜져 있다) 과 저장 알림 줄
        private const string MenuName = "Menu";
        private static readonly string[] MenuSigns = { "Logo_Ko", "Logo_En", "SaveNotice" };

        // 화면을 일부러 다 덮거나 세이프에어리어 밖까지 쓰는 것: 어두운 바탕과 누르는 구역
        private static readonly string[] FullScreen = { "Dim", "Backdrop", "SkipArea", "StickZone", "ShoveZone", "Bar" };

        // 읽는 글이 아니라 알아보는 짧은 이름표. 달력의 날짜, 키 안내, 칩과 줄의 이름이다.
        private static readonly string[] Tags = { "Number", "Map", "Name", "Kind", "SkipKey" };

        private static readonly Device[] Devices =
        {
            // 4인치 (iPhone SE 1세대, iOS 15 의 가장 작은 화면). 같은 DPI 에 화면만 좁아 글자가 750 의 85 % 로 찍힌다: 글자의 하한을 그 비율로 본다.
            new Device("640x1136", 640, 1136, 2f, 20f, 0f, PhoneDpi, 640f / 750f),
            new Device("750x1334", 750, 1334, 2f, 20f, 0f, PhoneDpi),
            new Device("1170x2532", 1170, 2532, 3f, 47f, 34f, RetinaDpi),
            new Device("1290x2796", 1290, 2796, 3f, 59f, 34f, RetinaDpi),
            new Device("2048x2732", 2048, 2732, 2f, 24f, 20f, PadDpi),

            // iPad 에서 창을 거의 네모로 줄인 것 (3:4 보다 넓다)
            new Device("1640x1760", 1640, 1760, 2f, 24f, 20f, PadDpi),
        };

        protected override bool TakesPictures => true;

        [UnityTest]
        public IEnumerator Title_OnEveryDevice_FitsSafeAreaInBothLanguages()
        {
            yield return BootToTitle();
            foreach (string locale in new[] { Korean, English })
            {
                yield return ChangeLanguage(locale);
                Assert.AreEqual(locale, LocaleCode);
                yield return CheckAll("title", TitleCanvas);
            }
        }

        [UnityTest]
        public IEnumerator Match_OnEveryDevice_EveryScreenFitsInBothLanguages()
        {
            foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
            {
                yield return Relaunch(language);
                yield return BootToTitle();
                yield return TouchStart();
                Match.enabled = false;
                Match.Advance(Frame, default);
                yield return Settle();
                while (!Director.CanSkip) Match.Advance(Frame, default);
                Match.Advance(Frame, default);
                yield return CheckAll("lineup", CardsCanvas, HudCanvas);

                // 소품마다 이름과 풀이의 길이가 다르다
                for (ItemKind kind = ItemKind.Box; kind <= ItemKind.Vacuum; kind++)
                {
                    Match.ChooseItem(kind);
                    Match.Advance(Frame, default);
                    yield return CheckAll("lineup_" + kind, CardsCanvas, HudCanvas);
                }

                // 변형 규칙의 이름과 풀이도 길이가 다르다
                for (int i = 1; i <= Menu.MutatorCount; i++)
                {
                    Match.Play(MatchPlan.ForFree(Menu, new FreeChoice { Course = i * 2 - 1, Partner = i % Menu.CatCount, Level = Menu.NormalLevel, Mutator = i }));
                    while (!Director.CanSkip) Match.Advance(Frame, default);
                    yield return Settle();
                    yield return CheckAll("lineup_rule" + i, CardsCanvas, HudCanvas);
                }

                Match.Play(MatchPlan.ForFree(Menu, new FreeChoice { Level = Menu.NormalLevel }));

                AdvanceWhile(MatchStage.Lineup);
                for (int i = 0; i < SettleFrames; i++) Match.Advance(Frame, default);
                yield return CheckAll("banner", HudCanvas);
                AdvanceWhile(MatchStage.Sweep);
                for (int i = 0; i < SettleFrames; i++) Match.Advance(Frame, default);
                yield return CheckAll(ReadyScreen, HudCanvas);

                // 준비의 끝: 상대는 길목까지 물러섰다. 그때도 둘의 머리가 점수판 밑으로 보인다.
                while (Director.Stage == MatchStage.Prep && Director.StageTime < ReadyEndSeconds) Match.Advance(Frame, default);
                Assert.AreEqual(MatchStage.Prep, Director.Stage);
                yield return CheckAll(ReadyEndScreen, HudCanvas);

                while (Director.World.Runner.Y < PictureY && Director.Half == 0) Match.Advance(Frame, ScriptedPlayer.Think(Director));
                yield return CheckAll("hud", HudCanvas);
                Services.Get<DeviceSettings>().SetLeftHanded(true);
                Object.FindAnyObjectByType<GameSession>().PauseForLeaving();
                yield return Settle();
                yield return CheckAll("pause", PauseCanvas, HudCanvas);
                Match.Resume();
                Services.Get<EventBus>().Publish(new PauseChanged(false));
                yield return null;
                Match.Advance(Frame, default);
                yield return CheckAll("count", HudCanvas);
                while (Match.ResumeSecondsLeft > 0f) Match.Advance(Frame, default);
                for (int i = 0; i < SettleFrames; i++) Match.Advance(Frame, ScriptedPlayer.Think(Director));
                yield return CheckAll("left", HudCanvas);
                Services.Get<DeviceSettings>().SetLeftHanded(false);

                while (Director.Stage != MatchStage.Swap) Match.Advance(Frame, ScriptedPlayer.Think(Director));
                for (int i = 0; i < SettleFrames * 2; i++) Match.Advance(Frame, default);
                yield return Settle();
                yield return CheckAll("swap", CardsCanvas, HudCanvas);
                AdvanceWhile(MatchStage.Swap);
                AdvanceWhile(MatchStage.Sweep);

                // 막는 턴의 시작: 딱지가 길목 앞의 내 고양이를 덮지 않는다
                for (int i = 0; i < SettleFrames; i++) Match.Advance(Frame, default);
                Assert.AreEqual(MatchStage.Prep, Director.Stage);
                yield return CheckAll(BlockReadyScreen, HudCanvas);
                AdvanceWhile(MatchStage.Prep);
                while (Director.Stage == MatchStage.Run && Director.World.ClockSeconds < BlockSeconds) Match.Advance(Frame, ScriptedPlayer.Think(Director));
                yield return CheckAll("block", HudCanvas);

                // 깃발 고양이를 놓치고 아래에 남는다: 화살과 "쫓아가라"
                while (Director.Stage == MatchStage.Run && Match.ViewOf(World.RunnerIndex).y < 1f) Match.Advance(Frame, new SimInput { MoveY = -1f });
                Assert.AreEqual(MatchStage.Run, Director.Stage, "전제: 깃발 고양이가 화면 밖으로 나갔다");
                for (int i = 0; i < SettleFrames; i++) Match.Advance(Frame, new SimInput { MoveY = -1f });
                yield return CheckAll("chase", HudCanvas);
                while (Director.Stage == MatchStage.Run) Match.Advance(Frame, new SimInput { MoveY = -1f });
                for (int i = 0; i < SettleFrames; i++) Match.Advance(Frame, default);
                Assert.AreEqual(MatchStage.MatchEnd, Director.Stage);
                yield return CheckAll("verdict", HudCanvas);

                while (Director.Stage != MatchStage.Result) Match.Advance(Frame, default);

                // 소품을 바꾸는 칩은 결과의 프레임을 보고 선다
                Match.Advance(Frame, default);
                yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
                yield return Settle();
                Find(ResultButtons + "/ItemSwapButton");
                yield return CheckAll("result", ResultCanvas, HudCanvas);

                // 결과 카드의 다른 얼굴: 이김, 간발의 짐, 짐, 크게 짐
                yield return CheckResult("result_win", true, new TeamScore(true, 21.37f, 1f), new TeamScore(true, 24.02f, 1f));
                yield return CheckResult("result_close", false, new TeamScore(false, 45f, 0.5312f), new TeamScore(false, 45f, 0.5318f));
                yield return CheckResult("result_passed", false, new TeamScore(false, 45f, 0.395f), new TeamScore(false, 7.5f, 0.396f));
                yield return CheckResult("result_pass", true, new TeamScore(false, 32.5f, 0.396f), new TeamScore(false, 45f, 0.395f));
                yield return CheckResult("result_short", false, new TeamScore(false, 24.02f, 0.82f), new TeamScore(true, 24.02f, 1f));
                yield return CheckResult("result_lose", false, new TeamScore(true, 28.4f, 1f), new TeamScore(true, 24.02f, 1f));
                yield return CheckResult("result_far", false, new TeamScore(true, 41.2f, 1f), new TeamScore(true, 24.02f, 1f));
            }
        }

        private static IEnumerator CheckResult(string screen, bool won, TeamScore ours, TeamScore theirs)
        {
            Services.Get<EventBus>().Publish(new MatchEnded(won, false, ours, theirs));
            yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            yield return Settle();
            yield return CheckAll(screen, ResultCanvas, HudCanvas);
        }

        // 시작의 딱지 ('준비', '땅!') 는 서 있는 고양이를 덮지 않는다. 발밑에서 키만큼을 몸으로 본다 (CatPeek 과 같은 잣대).
        private static void CheckCalloutClearsCats(Camera camera, string where)
        {
            const float CatHalfWidth = 80f;
            const float CatHeight = 190f;
            Rect plate = PixelRect((RectTransform)Find(HudCanvas + "/Middle/Ready").transform, camera);
            float unit = Find(HudCanvas).GetComponent<Canvas>().scaleFactor;
            var screen = new Vector2(camera.pixelWidth, camera.pixelHeight);
            for (int i = 0; i < Director.World.CatCount; i++)
            {
                Vector2 feet = Match.ViewOf(i) * screen;
                var body = Rect.MinMaxRect(feet.x - CatHalfWidth * unit, feet.y, feet.x + CatHalfWidth * unit, feet.y + CatHeight * unit);
                Assert.IsFalse(plate.Overlaps(body), where + ": 시작의 딱지가 고양이 " + i + " 를 덮었다 (딱지 " + plate + ", 몸 " + body + ")");
            }
        }

        // 달리는 턴의 준비: 앞을 막아선 상대의 머리가 위쪽 점수판의 줄 밑으로 다 보인다
        private static void CheckRivalsShowBelowHud(Camera camera, string where)
        {
            const float HeadTop = 1.4f;
            Rect scores = PixelRect((RectTransform)Find(HudCanvas + "/Scores").transform, camera);
            float unit = camera.pixelHeight / (camera.orthographicSize * 2f);
            var screen = new Vector2(camera.pixelWidth, camera.pixelHeight);
            for (int i = 0; i < Director.World.CatCount; i++)
            {
                if (i == World.RunnerIndex) continue;
                Vector2 feet = Match.ViewOf(i) * screen;
                Assert.Less(feet.y + HeadTop * unit, scores.yMin, where + ": 준비 동안 상대 " + i + " 의 머리가 점수판 뒤에 숨었다 (발 " + feet.y + ", 내 발 " + (Match.ViewOf(World.RunnerIndex) * screen).y + ")");
            }
        }

        // 단추의 글은 어느 낱말이든 대문자의 가운데가 상자의 가운데에 선다: g, y 가 든 낱말만 위로 떠 옆 단추와 어긋나지 않는다
        private static void CheckButtonLabels(Canvas canvas, string where)
        {
            const float Tolerance = 1f;
            foreach (Button button in canvas.GetComponentsInChildren<Button>())
            {
                foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>())
                {
                    if (IsHidden(text) || text.text.Length == 0 || text.textInfo.lineCount != 1) continue;
                    float capHeight = text.font.faceInfo.capLine / text.font.faceInfo.pointSize * text.font.faceInfo.scale * text.fontSize;
                    float middle = text.textInfo.lineInfo[0].baseline + capHeight * 0.5f;
                    Assert.AreEqual(text.rectTransform.rect.center.y, middle, Tolerance, where + ": " + text.text + " 의 높이가 다른 단추와 다르다");
                }
            }
        }

        // 타이틀의 메뉴 (S6c): 단추가 로고와 알림 줄을 가리지 않고, 단추끼리 겹치지 않는다. 메뉴가 꺼져 있으면 (다른 화면이 떠 있다) 보지 않는다.
        private static void CheckMenuButtons(Canvas canvas, Camera camera, string where)
        {
            Transform menu = canvas.transform.Find(MenuName);
            if (menu == null || !menu.gameObject.activeInHierarchy) return;
            Button[] buttons = menu.GetComponentsInChildren<Button>();
            foreach (string name in MenuSigns)
            {
                Transform sign = menu.Find(name);
                if (sign == null || !sign.gameObject.activeInHierarchy) continue;
                Rect area = PixelRect((RectTransform)sign, camera);
                foreach (Button button in buttons)
                {
                    Assert.IsFalse(area.Overlaps(PixelRect((RectTransform)button.transform, camera)), where + ": " + button.name + " 이 " + name + " 을 가린다");
                }
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                Rect one = PixelRect((RectTransform)buttons[i].transform, camera);
                for (int k = i + 1; k < buttons.Length; k++)
                {
                    Assert.IsFalse(one.Overlaps(PixelRect((RectTransform)buttons[k].transform, camera)), where + ": " + buttons[i].name + " 과 " + buttons[k].name + " 이 겹친다");
                }
            }
        }

        // 터짐 딱지의 글은 크림색 안에 든다: 그림의 가시 사이가 안으로 들어와 있어 상자보다 빈 곳이 좁다
        private static void CheckBursts(Canvas canvas, string where)
        {
            const string BurstName = "SPR_WordSticker_Burst";
            const float CreamShare = 0.56f;
            foreach (Image plate in canvas.GetComponentsInChildren<Image>())
            {
                if (plate.sprite == null || plate.sprite.name != BurstName || IsHidden(plate)) continue;
                foreach (TMP_Text text in plate.GetComponentsInChildren<TMP_Text>())
                {
                    Assert.LessOrEqual(text.GetRenderedValues(true).x, plate.rectTransform.rect.width * CreamShare, where + ": " + text.text + " 이 딱지 끝에 닿는다");
                }
            }
        }

        private static void AdvanceWhile(MatchStage stage)
        {
            while (Director.Stage == stage) Match.Advance(Frame, default);
        }

        // 튀어 오르는 카드가 제 크기가 될 때까지
        private static IEnumerator Settle()
        {
            yield return CaptureClock.Wait(SettleSeconds);
        }

        // 방 화면의 시험 (RoomScreenTestBase) 도 같은 잣대로 본다
        internal static IEnumerator CheckAll(string screen, params string[] canvasNames)
        {
            // 튀어 오르는 도중의 크기를 재지 않는다
            foreach (PopIn pop in Find(canvasNames[0]).GetComponentsInChildren<PopIn>())
            {
                yield return WaitUntil(() => pop.transform.localScale == Vector3.one, pop.name + " 이 제자리에 서기");
            }

            foreach (Device device in Devices)
            {
                yield return Check(device, screen, LocaleCode, canvasNames);
            }
        }

        // 첫 캔버스의 배치를 본다. 나머지는 함께 그리고, 첫 캔버스의 단추가 그 위의 것과 겹치지 않는지만 본다.
        private static IEnumerator Check(Device device, string screen, string locale, params string[] canvasNames)
        {
            Camera camera = Camera.main;
            Canvas[] canvases = Array.ConvertAll(canvasNames, name => Find(name).GetComponent<Canvas>());
            Canvas canvas = canvases[0];
            var texture = new RenderTexture(device.Width, device.Height, DepthBits);
            camera.targetTexture = texture;

            // 화면비에 맞춰 판도 다시 잡는다. 캔버스가 카메라의 크기를 읽기 전이어야 한다.
            if (Object.FindAnyObjectByType<MatchRunner>() != null)
            {
                Match.Advance(Blink, default);
                if (Match.Online != null)
                {
                    // 온라인 경기는 제 감독이 돈다. 카메라는 경기가 둔 자리 그대로 본다.
                }
                else if (Director.Stage == MatchStage.Replay)
                {
                    // 다시 보기의 카메라는 제 장면을 비추고 있다
                }
                else if (Director.Half == 1 && Director.World.Phase == TurnPhase.Done)
                {
                    float runnerY = Director.DrawY(World.RunnerIndex);
                    camera.GetComponent<MatchCamera>().Snap(runnerY, runnerY, true);
                }
                else if (Director.Stage != MatchStage.Sweep && Director.Stage != MatchStage.Lineup)
                {
                    camera.GetComponent<MatchCamera>().Snap(Director.DrawY(Director.PlayerCat), Director.DrawY(World.RunnerIndex), Director.PlayerRuns);
                }
            }

            // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다. 카메라 공간으로 바꾸면 배율도 그 크기로 다시 잰다.
            foreach (Canvas each in canvases)
            {
                each.renderMode = RenderMode.ScreenSpaceCamera;
                each.worldCamera = camera;
                each.planeDistance = CanvasDistance;

                // 카메라 공간에서는 판의 그림과 순서를 다툰다. 실제 화면처럼 맨 앞에 둔다.
                each.sortingOrder += FrontOrder;
            }

            yield return null;

            // SafeAreaFitter 는 Screen 의 크기로 여백을 잰다. 그 기준으로 같은 여백(픽셀)이 나오게 넘긴다.
            float top = device.TopPoints * device.Scale;
            float bottom = device.BottomPoints * device.Scale;
            foreach (Canvas each in canvases)
            {
                each.GetComponent<SafeAreaFitter>().Apply(new Rect(0f, bottom, Screen.width, Screen.height - top - bottom));
            }

            // 조작의 크기는 기기의 DPI 를, 카드 밖의 장식은 남는 자리를 본다. 기기에서는 스스로 맞추는 것을 여기서는 불러 준다.
            foreach (Canvas each in canvases)
            {
                if (each.TryGetComponent(out ControlSizer sizer)) sizer.Apply(device.Dpi);
                foreach (SpareRoom room in each.GetComponentsInChildren<SpareRoom>()) room.Refresh();
            }

            Canvas.ForceUpdateCanvases();

            // 캔버스의 폭을 읽는 것(가장자리의 화살)이 이 화면의 크기로 다시 선다
            if (Object.FindAnyObjectByType<MatchRunner>() != null) Match.Advance(Blink, default);

            string where = device.Name + " " + locale + " ";
            var safe = new Rect(0f, bottom, device.Width, device.Height - top - bottom);
            foreach (Graphic graphic in canvas.GetComponentsInChildren<Graphic>())
            {
                if (Array.IndexOf(FullScreen, graphic.name) >= 0 || !graphic.gameObject.activeInHierarchy || IsHidden(graphic)) continue;

                // 밀어 보는 글은 창 밖으로 이어진다. 창이 자른다.
                RectMask2D mask = graphic.GetComponentInParent<RectMask2D>();
                if (mask != null && mask.gameObject != graphic.gameObject) continue;
                Rect rect = PixelRect(graphic.rectTransform, camera);
                Assert.GreaterOrEqual(rect.xMin, safe.xMin - EdgeTolerance, where + graphic.name + " 이 왼쪽으로 넘쳤다");
                Assert.LessOrEqual(rect.xMax, safe.xMax + EdgeTolerance, where + graphic.name + " 이 오른쪽으로 넘쳤다");
                Assert.GreaterOrEqual(rect.yMin, safe.yMin - EdgeTolerance, where + graphic.name + " 이 아래로 넘쳤다");
                Assert.LessOrEqual(rect.yMax, safe.yMax + EdgeTolerance, where + graphic.name + " 이 위로 넘쳤다");
            }

            foreach (Button button in canvas.GetComponentsInChildren<Button>())
            {
                Rect rect = PixelRect((RectTransform)button.transform, camera);
                Assert.GreaterOrEqual(Mathf.Min(rect.width, rect.height) / device.Scale, MinTouchPoints, where + button.name + " 이 누르기에 작다");
                if (canvases.Length == 1) continue;
                if (canvasNames[0] != ResultCanvas || button.name == "SkipArea") continue;
                foreach (string other in new[] { HudCanvas + "/ShoveArt", HudCanvas + "/StickHint", ItemButton })
                {
                    Assert.IsFalse(rect.Overlaps(PixelRect((RectTransform)Find(other).transform, camera)), where + button.name + " 이 겹쳤다: " + other);
                }
            }

            if (canvasNames[0] == CardsCanvas && IsShown(CardsCanvas + "/Lineup/Card/Mutator"))
            {
                Rect rule = PixelRect((RectTransform)Find(CardsCanvas + "/Lineup/Card/Mutator").transform, camera);
                Assert.IsFalse(rule.Overlaps(PixelRect((RectTransform)Find(PauseButton).transform, camera)), where + "변형 규칙이 멈춤 단추를 가렸다");
            }

            if (canvasNames[0] == CardsCanvas) CheckRunMarks(canvas, camera, where + screen);
            CheckFoldCard(canvas, camera, where + screen);

            if (canvasNames[0] == EndingCanvas)
            {
                // 벽의 깃발 줄은 건너뛰기 단추의 밑에 걸린다
                Rect bunting = PixelRect((RectTransform)Find(EndingCanvas + "/Backdrop/Bunting").transform, camera);
                Assert.IsFalse(bunting.Overlaps(PixelRect((RectTransform)Find(EndingCanvas + "/SkipButton").transform, camera)), where + "깃발 줄이 건너뛰기 단추에 걸렸다");
            }

            if (canvasNames[0] == HudCanvas)
            {
                Rect item = PixelRect((RectTransform)Find(ItemButton).transform, camera);
                Assert.GreaterOrEqual(Mathf.Min(item.width, item.height) / device.Scale, MinTouchPoints, where + "소품 단추가 누르기에 작다");
                foreach (string other in new[] { HudCanvas + "/ShoveArt", HudCanvas + "/StickHint" })
                {
                    // 둘 다 둥글다: 가운데 사이가 반지름의 합보다 멀어야 엄지가 섞이지 않는다
                    Rect circle = PixelRect((RectTransform)Find(other).transform, camera);
                    Assert.Greater(Vector2.Distance(item.center, circle.center), (item.width + circle.width) * 0.5f, where + "소품 단추가 겹쳤다: " + other);
                }
            }

            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>())
            {
                if (IsHidden(text)) continue;
                text.ForceMeshUpdate();
                float points = text.fontSize * text.transform.lossyScale.y * device.Height / (camera.orthographicSize * 2f) / device.Scale;
                bool isTag = Array.IndexOf(Tags, text.name) >= 0 || Array.IndexOf(Tags, text.transform.parent.name) >= 0;
                float least = (isTag ? MinTagPoints : MinTextPoints) * device.TextRatio;
                if (text.text.Length > 0) Assert.GreaterOrEqual(points, least, where + screen + " 의 글자가 작다: " + text.name + " " + text.text);

                Vector2 size = text.GetRenderedValues(true);
                Assert.LessOrEqual(size.x, text.rectTransform.rect.width + EdgeTolerance, where + text.text + " 이 상자보다 넓다");

                // 밀어 보는 글은 창보다 길다
                if (text.GetComponentInParent<RectMask2D>() != null) continue;
                Assert.LessOrEqual(size.y, text.rectTransform.rect.height + EdgeTolerance, where + text.text + " 이 상자보다 높다");
            }

            if (screen == ReadyScreen || screen == ReadyEndScreen || screen == BlockReadyScreen) CheckCalloutClearsCats(camera, where + screen);
            if (screen == ReadyScreen || screen == ReadyEndScreen) CheckRivalsShowBelowHud(camera, where + screen);
            CheckBursts(canvas, where + screen);
            CheckButtonLabels(canvas, where + screen);
            CheckMenuButtons(canvas, camera, where + screen);

            string dir = Environment.GetEnvironmentVariable(DirVariable);
            if (!string.IsNullOrEmpty(dir)) Save(camera, texture, dir, screen + "_" + device.Name + "_" + locale + ".png");

            foreach (Canvas each in canvases)
            {
                each.renderMode = RenderMode.ScreenSpaceOverlay;
                each.sortingOrder -= FrontOrder;
            }

            camera.targetTexture = null;
            texture.Release();
            Object.Destroy(texture);
            yield return null;
            foreach (Canvas each in canvases) each.GetComponent<SafeAreaFitter>().Apply(new Rect(0f, 0f, Screen.width, Screen.height));
            Canvas.ForceUpdateCanvases();
        }

        // 대진 카드에서 이 판에 달리는 사람의 깃발이 설 네 자리 (지금 꺼져 있는 것까지) 는 팀의 이름, 고양이의 이름, 가운데의 "대" 를 가리지 않는다 (M2 S7c)
        private static void CheckRunMarks(Canvas canvas, Camera camera, string where)
        {
            const string MarkPrefix = "Run_";
            Transform card = canvas.transform.Find("Lineup/Card");
            if (card == null || !card.gameObject.activeInHierarchy) return;
            Rect versus = PixelRect((RectTransform)card.Find("Versus"), camera);
            int marks = 0;
            foreach (Image mark in card.GetComponentsInChildren<Image>(true))
            {
                if (!mark.name.StartsWith(MarkPrefix, StringComparison.Ordinal)) continue;
                marks++;
                Rect flag = PixelRect(mark.rectTransform, camera);
                Assert.IsFalse(flag.Overlaps(versus), where + " 의 깃발 " + mark.name + " 이 가운데의 딱지를 가렸다");
                foreach (TMP_Text text in mark.transform.parent.GetComponentsInChildren<TMP_Text>())
                {
                    text.ForceMeshUpdate();
                    if (text.text.Length == 0) continue;
                    Assert.IsFalse(flag.Overlaps(TextRect(text, camera)), where + " 의 깃발 " + mark.name + " 이 글을 가렸다: " + text.text);
                }
            }

            Assert.AreEqual(4, marks, where + " 의 대진 카드에 깃발의 자리가 넷이 아니다");
        }

        // 접힘 창의 제목과 까닭은 단추에 덮이지 않는다: "다시 하기" 가 서면 카드가 커야 한다 (M2 S7c. 화면이 바뀌어도)
        private static void CheckFoldCard(Canvas canvas, Camera camera, string where)
        {
            Transform card = canvas.transform.Find("Fold/Card");
            if (card == null || !card.gameObject.activeInHierarchy) return;
            foreach (Button button in card.GetComponentsInChildren<Button>())
            {
                Rect pad = PixelRect((RectTransform)button.transform, camera);
                foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>())
                {
                    if (text.GetComponentInParent<Button>() != null) continue;
                    text.ForceMeshUpdate();
                    if (text.text.Length == 0) continue;
                    Assert.IsFalse(pad.Overlaps(TextRect(text, camera)), where + " 의 접힘 창에서 단추 " + button.name + " 이 글을 덮었다: " + text.text);
                }
            }
        }

        // 글자가 실제로 차지하는 자리 (상자가 아니다)
        private static Rect TextRect(TMP_Text text, Camera camera)
        {
            Bounds bounds = text.textBounds;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, text.transform.TransformPoint(bounds.min));
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, text.transform.TransformPoint(bounds.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static bool IsHidden(Graphic graphic)
        {
            foreach (CanvasGroup group in graphic.GetComponentsInParent<CanvasGroup>())
            {
                if (group.alpha <= 0f) return true;
            }

            return false;
        }

        private static Rect PixelRect(RectTransform rect, Camera camera)
        {
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.min));
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void Save(Camera camera, RenderTexture texture, string dir, string file)
        {
            Directory.CreateDirectory(dir);
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var picture = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            picture.Apply();
            File.WriteAllBytes(Path.Combine(dir, file), picture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.Destroy(picture);
        }

        /// <summary>흉내 내는 기기: 픽셀 크기, pt 당 픽셀, 위아래의 세이프에어리어 여백 (pt), DPI.</summary>
        private readonly struct Device
        {
            public Device(string name, int width, int height, float scale, float topPoints, float bottomPoints, float dpi, float textRatio = 1f)
            {
                Dpi = dpi;
                TextRatio = textRatio;
                Name = name;
                Width = width;
                Height = height;
                Scale = scale;
                TopPoints = topPoints;
                BottomPoints = bottomPoints;
            }

            public string Name { get; }
            public int Width { get; }
            public int Height { get; }
            public float Scale { get; }
            public float TopPoints { get; }
            public float BottomPoints { get; }
            public float Dpi { get; }

            /// <summary>글자 크기의 하한에 곱하는 값. 4인치만 1 보다 작다.</summary>
            public float TextRatio { get; }
        }
    }
}
