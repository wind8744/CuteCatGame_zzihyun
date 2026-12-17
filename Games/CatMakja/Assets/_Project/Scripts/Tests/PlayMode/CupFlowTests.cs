using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 실제 씬의 긴 길: 처음 켠 앱 → 털 → 연습 → 대회 네 판 → 시상식 → 크레딧 → 타이틀 (M1 S5). 손가락으로 한 번, 키보드로 한 번 끝까지 간다.
    /// 화면은 전부 기기의 입력으로 누른다. 경기의 조작만 ScriptedPlayer 가 만든 입력을 고정 프레임으로 넣는다 (화면의 조작이 경기에 닿는 것은 GameFlowTests 와 연습이 본다).
    /// </summary>
    public sealed class CupFlowTests : GameSceneTestBase
    {
        private const int MaxMatches = 40;
        private const int BlockScene = 4;

        // 막는 장면의 끝 (39 m) 바로 앞. 넘어가면 놓친 횟수가 늘어 다음 장면이 달라진다.
        private const float LastY = 38.8f;
        private const float PracticeTimeScale = 3f;
        private const string KeyboardName = "MakjaTestKeyboard";
        private const string FurCard = FurCanvas + "/Card";
        private const string BracketCard = BracketCanvas + "/Card";
        private const string RewardButton = RewardCanvas + "/Content/Card/TakeButton";
        private const string GentleButton = ResultButtons + "/GentleButton";

        private Keyboard _keyboard;
        private PracticeHelp _help;

        [TearDown]
        public void RemoveKeyboard()
        {
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            _keyboard = null;
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator FirstRun_ByTouch_GoesFromFurToCredits()
        {
            yield return BootToTitle();
            Assert.AreEqual("Start", Find(StartButton).GetComponentInChildren<TMP_Text>().text);
            yield return Tap(StartButton);

            // 털
            yield return Tap(FurCard + "/Fur_GreyTabby");
            yield return Tap(FurCard + "/ConfirmButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.AreEqual("GreyTabby", Services.Get<PlayerProfile>().Fur);

            // 연습 다섯 장면을 화면의 스틱과 단추로 한다
            yield return PlayPracticeByTouch();
            yield return WaitForScene(SceneNames.Title);
            Assert.IsTrue(Services.Get<PlayerProfile>().IsPracticeDone);

            yield return PlayCup(path => Tap(path));

            yield return WalkCuts(EndingCanvas, () => Tap(EndingCanvas + "/SkipArea"), 5);
            Assert.IsTrue(Services.Get<CampaignProgress>().IsEndingSeen);
            yield return WalkCuts(CreditsCanvas, () => Tap(CreditsCanvas + "/SkipArea"), 3);

            Find(StartButton);
            Assert.AreEqual("Continue", Find(StartButton).GetComponentInChildren<TMP_Text>().text);
            AssertChampionOnDisk();
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator FirstRun_ByKeyboardOnly_GoesFromFurToCredits()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
            yield return BootToTitle();
            yield return Press(Key.Enter);

            // 첫 방향키는 큰 단추를 짚고, 위로 가면 가운데 고양이다
            Find(FurCard);
            yield return Press(Key.UpArrow);
            yield return Press(Key.UpArrow);
            yield return Press(Key.D);
            yield return Press(Key.Enter);
            yield return Press(Key.S);
            yield return Press(Key.Enter);
            yield return WaitForScene(SceneNames.Game);
            Assert.AreEqual("GreyTabby", Services.Get<PlayerProfile>().Fur);

            // 연습은 Enter 로 건너뛴다. 고양이를 움직이는 키는 건너뛰지 않는다.
            yield return WaitUntil(() => IsShown(PracticeCanvas + "/Content"), "연습의 안내");
            yield return Press(Key.W);
            yield return Press(Key.Space);
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);
            yield return Press(Key.Enter);
            yield return WaitForScene(SceneNames.Title);

            // 이 길의 단추들은 큰 단추라 Enter 하나로 간다. 순한 맛만 한 칸 옮긴다.
            yield return PlayCup(PressFor);

            yield return WalkCuts(EndingCanvas, () => Press(Key.Enter), 5);
            yield return Press(Key.Escape);
            Assert.IsFalse(IsShown(CreditsCanvas), "크레딧은 Esc 로 건너뛴다");
            Find(StartButton);
            AssertChampionOnDisk();
        }

        [UnityTest]
        public IEnumerator Relaunched_AfterARoundIsDecided_KeepsTheWinEvenBeforeTheResultCard()
        {
            SeedProfile();
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Match.enabled = false;
            bool hasWon = false;
            for (int i = 0; i < 60 * 400 && Director.Stage != MatchStage.MatchEnd; i++) Step();
            Assert.AreEqual(MatchStage.MatchEnd, Director.Stage, "전제: 승패가 갈렸고 결과 카드는 아직이다");
            hasWon = Director.PlayerWon;

            yield return Relaunch(SystemLanguage.English);

            var campaign = Services.Get<CampaignProgress>();
            Assert.AreEqual(hasWon, campaign.IsWon("Qualifier"));
            Assert.AreEqual(hasWon ? 0 : 1, campaign.LossesIn("Qualifier"));
        }

        [UnityTest]
        public IEnumerator Restarted_InTheMiddleOfACupMatch_CountsTowardHelpNotAsALoss()
        {
            SeedProfile();
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            yield return Tap(PauseButton);
            yield return Tap(RestartButton);
            yield return Tap(ConfirmRestartButton);

            var campaign = Services.Get<CampaignProgress>();
            Assert.AreEqual(0, campaign.LossesIn("Qualifier"), "하던 경기를 다시 한 것은 패배가 아니다");
            Assert.AreEqual(1, campaign.StumblesIn("Qualifier"), "순한 맛을 권할 셈에는 든다");
        }

        [UnityTest]
        public IEnumerator Relaunched_InTheMiddleOfAMatch_IsAsIfItNeverHappened()
        {
            SeedProfile();
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            string before = File.ReadAllText(Services.Get<SaveSystem>().FilePath);
            Match.enabled = false;
            for (int i = 0; i < 60 * 20; i++) Step();
            Object.FindAnyObjectByType<GameSession>().PauseForLeaving();

            Assert.AreEqual(Sections(before), Sections(File.ReadAllText(Services.Get<SaveSystem>().FilePath)));
            yield return Relaunch(SystemLanguage.English);
            Assert.AreEqual(0, Services.Get<CampaignProgress>().LossesIn("Qualifier"));
            yield return BootToTitle();
            Find(StartButton);
        }

        [UnityTest]
        public IEnumerator Lineup_LockedItemTapped_StaysLockedAndSaysHowToGetIt()
        {
            SeedProfile();
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.IsFalse(IsShown(CardsCanvas + "/Lineup/Card/NextCourse"), "대회에서는 맵을 바꾸지 않는다");
            yield return Tap(PickButtonPrefix + ItemKind.Box);
            Assert.AreEqual(ItemKind.Yarn, Director.PlayerItem);
            Assert.AreEqual(1f, Find(CardsCanvas + "/Lineup/Card/LockedNote").GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(MatchStage.Lineup, Director.Stage, "잠긴 것을 눌러도 카드가 넘어가지 않는다");
            Find(PickButtonPrefix + ItemKind.Box + "/Lock");

            yield return Tap(PickButtonPrefix + ItemKind.Yarn);
            Assert.AreEqual(0f, Find(CardsCanvas + "/Lineup/Card/LockedNote").GetComponent<CanvasGroup>().alpha);
        }

        [UnityTest]
        public IEnumerator Practice_PausedAndLeft_GoesToTheMenuAndAsksAgain()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return WaitForScene(SceneNames.Game);
            yield return Tap(PauseButton);
            Assert.IsFalse(IsShown(PracticeCanvas + "/Content"), "멈춘 동안 안내가 창과 겹치지 않는다");
            yield return Tap(ResumeButton);
            Find(PracticeCanvas + "/Content");
            yield return Tap(PauseButton);
            yield return Tap(RestartButton);
            yield return Tap(ConfirmRestartButton);
            Assert.IsFalse(Match.IsPaused);
            Find(PracticeCanvas + "/Content");

            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);
            Assert.IsFalse(Services.Get<PlayerProfile>().IsPracticeDone);
            Find(StartButton);
        }

        [UnityTest]
        public IEnumerator Practice_PlayerDoesNothing_EverySceneWaits()
        {
            yield return OpenPractice();
            var practice = Object.FindAnyObjectByType<PracticeSession>();
            for (int scene = 0; scene < 4; scene++)
            {
                practice.Open(scene);
                for (int i = 0; i < 60 * 90; i++) Match.Advance(Frame, default);
                Assert.AreEqual(scene, practice.Index, "읽고 있는 사람을 쫓지 않는다");
                Assert.AreEqual(MatchStage.Run, Director.Stage);
            }
        }

        /// <summary>막지 못해도 갇히지 않고 넘어가지만, 해낸 것처럼 칭찬하지 않는다. 한 번 놓치면 언제 누를지를 짚어 준다.</summary>
        [UnityTest]
        public IEnumerator PracticeBlock_NeverBlocked_PassesWithoutPraise_AndTheHelpSaysWhen()
        {
            yield return OpenPractice();
            var practice = Object.FindAnyObjectByType<PracticeSession>();
            var steps = new List<PracticeStep>();
            Action<PracticeStep> onStep = step => steps.Add(step);
            Services.Get<EventBus>().Subscribe(onStep);
            practice.Open(BlockScene);
            for (int i = 0; i < 60 * 60 && !steps.Exists(step => step.IsPassed); i++)
            {
                // 틈에서 비켜서 있는 사람
                Match.Advance(Frame, new SimInput { MoveX = 1f, MoveY = 0.2f });
                Assert.AreEqual(BlockScene, practice.Index);
            }

            Services.Get<EventBus>().Unsubscribe(onStep);
            PracticeStep last = steps[steps.Count - 1];
            Assert.IsTrue(last.IsPassed, "갇히지 않는다");
            Assert.IsFalse(steps.Exists(step => step.IsDone), "못 했는데 해냈다고 한다");
            Assert.AreEqual(0f, Find(PracticeCanvas + "/Content/PraiseSpot/Praise").GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(1f, Find(PracticeCanvas + "/Content/Caption/Passed").GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(PracticeHelp.None, steps[0].Help, "처음에는 짧은 말 하나다");
            Assert.IsTrue(steps.Exists(step => step.Help == PracticeHelp.Wait) && steps.Exists(step => step.Help == PracticeHelp.Now), "놓친 뒤에는 때를 짚어 준다");
        }

        /// <summary>막는 장면은 열리자마자 코앞이 아니고, "지금" 을 보고 손이 따라가도 막는다.</summary>
        [UnityTest]
        public IEnumerator PracticeBlock_LeavesTimeToRead_AndPressingOnTheCueBlocks([Values] bool isSteering)
        {
            const float ReadSeconds = 2.5f;
            const float HandSeconds = 0.25f;
            const float HitRange = 3.6f;
            yield return OpenPractice();
            var practice = Object.FindAnyObjectByType<PracticeSession>();
            practice.Open(BlockScene);
            float seconds = 0f;
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            while (Vector2.Distance(new Vector2(me.X, me.Y), new Vector2(Director.World.Runner.X, Director.World.Runner.Y)) > HitRange)
            {
                Match.Advance(Frame, default);
                seconds += Frame;
                Assert.Less(seconds, 20f, "나비가 오지 않는다");
            }

            Assert.Greater(seconds, ReadSeconds, "글을 읽기도 전에 닿는다");

            bool isDone = false;
            int hits = 0;
            PracticeHelp help = PracticeHelp.None;
            float sinceCue = -1f;
            Action<PracticeStep> onStep = step =>
            {
                isDone |= step.IsDone;
                if (step.Help == PracticeHelp.Now && help != PracticeHelp.Now) sinceCue = 0f;
                help = step.Help;
            };
            Services.Get<EventBus>().Subscribe(onStep);
            Match.SimEventRaised += e => hits += e.Type == SimEventType.Hit && e.Actor == Director.PlayerCat ? 1 : 0;

            // 첫 번은 놓치고, 그 뒤로는 "지금" 이 보이면 손이 따라온다
            while (help == PracticeHelp.None) Match.Advance(Frame, new SimInput { MoveX = 1f });
            for (int i = 0; i < 60 * 40 && !isDone; i++)
            {
                float before = sinceCue;
                if (sinceCue >= 0f) sinceCue += Frame;
                bool isPressing = before >= 0f && before < HandSeconds && sinceCue >= HandSeconds;
                if (isPressing) Match.PressShove();
                var input = new SimInput { AimAssist = true };
                if (isSteering && help == PracticeHelp.Now)
                {
                    // 스틱을 나비 쪽으로 미는 사람
                    Vector2 to = new Vector2(Director.World.Runner.X - me.X, Director.World.Runner.Y - me.Y).normalized;
                    input.MoveX = to.x;
                    input.MoveY = to.y;
                }

                Match.Advance(Frame, input);
            }

            Services.Get<EventBus>().Unsubscribe(onStep);
            Assert.Greater(hits, 0, "짚어 준 때에 눌렀는데 닿지 않는다");
            Assert.IsTrue(isDone, "짚어 준 대로 했는데 막지 못했다. 맞힌 수 " + hits);
        }

        /// <summary>
        /// "지금" 은 눌러서 막을 수 있는 동안에만 보인다. 같은 장면을 되풀이하며 한 프레임씩 늦춰 눌러 보고, 말이 사라지는 때와 밀치기가 소용없어지는 때를 견준다.
        /// 가만히 선 사람은 나비에게 밀려 나가떨어지며 놓친다.
        /// </summary>
        [UnityTest]
        public IEnumerator PracticeBlock_PlayerWaitsTooLong_TheCueGoesAsShovingStopsHelping([Values] bool isSteering)
        {
            const int Before = 30;
            const int After = 20;

            // 앞발이 나가는 데 드는 틱만큼은 눈으로 가를 수 없다 (0.13 초)
            const int Tolerance = 8;
            yield return OpenBlockWithHelp();
            var practice = Object.FindAnyObjectByType<PracticeSession>();
            int from = -1;
            int until = -1;
            for (int i = 1; Director.World.Runner.Y < LastY; i++)
            {
                Assert.Less(i, 60 * 20, "나비가 지나가지 않는다");
                Match.Advance(Frame, Hands(isSteering));
                if (_help != PracticeHelp.Now) continue;
                if (from < 0) from = i;
                until = i + 1;
            }

            int lastUseful = -1;
            string presses = "";
            for (int press = until - Before; press <= until + After; press++)
            {
                practice.Open(BlockScene);
                bool isBlocked = Blocks(press, isSteering);
                if (isBlocked) lastUseful = press;
                presses += isBlocked ? "o" : ".";
            }

            string seen = "보인 프레임 " + from + "–" + until + ", 막을 수 있는 마지막 " + lastUseful + " (" + (until - Before) + " 부터 " + presses + ")";
            TestContext.WriteLine(seen);
            Assert.Greater(until - from, 20, "읽고 누를 틈이 없다: " + seen);
            Assert.That(lastUseful, Is.InRange(until - Tolerance, until + Tolerance), "말과 밀치기가 어긋난다: " + seen);
        }

        /// <summary>어떻게 놓치든, 나가떨어졌거나 나비가 지나간 뒤에는 "지금" 이 보이지 않는다.</summary>
        [UnityTest]
        public IEnumerator PracticeBlock_AnyMiss_NoCueWhileDownOrPassed()
        {
            yield return OpenBlockWithHelp();
            var practice = Object.FindAnyObjectByType<PracticeSession>();
            int down = 0;
            int passed = 0;
            for (int way = 0; way < 4; way++)
            {
                practice.Open(BlockScene);
                for (int i = 0; i < 60 * 20 && Director.World.Runner.Y < LastY; i++)
                {
                    // 가만히, 나비 쪽으로, 비켜서서, 마구 두드리며
                    SimInput input = way == 2 ? new SimInput { MoveX = i < 25 ? 1f : 0f } : Hands(way != 0);
                    if (way == 3 && _help == PracticeHelp.Now && i % 20 == 0) Match.PressShove();
                    Match.Advance(Frame, input);
                    CatBody me = Director.World.GetCat(Director.PlayerCat);
                    CatBody runner = Director.World.Runner;
                    bool isDown = me.State == CatState.Air || me.State == CatState.Roll || me.State == CatState.GetUp;
                    bool isPassed = runner.Y > me.Y;
                    down += isDown ? 1 : 0;
                    passed += isPassed && !isDown ? 1 : 0;
                    if (isDown || isPassed) Assert.AreNotEqual(PracticeHelp.Now, _help, "놓치는 법 " + way + ", 프레임 " + i + ": 나 " + me.State + " " + me.Y + ", 나비 " + runner.Y);
                }
            }

            Assert.Greater(down, 30, "전제: 나가떨어진 적이 있다");
            Assert.Greater(passed, 5, "전제: 선 채로 지나쳐 보낸 적이 있다");
        }

        // 막는 장면을 한 번 놓친 뒤의 처음. 여기서 다시 열면 언제나 같은 장면이다.
        private IEnumerator OpenBlockWithHelp()
        {
            yield return OpenPractice();
            _help = PracticeHelp.None;
            Services.Get<EventBus>().Subscribe<PracticeStep>(step => _help = step.Help);
            Object.FindAnyObjectByType<PracticeSession>().Open(BlockScene);
            while (_help == PracticeHelp.None) Match.Advance(Frame, new SimInput { MoveX = 1f });
        }

        // 그 프레임에 눌렀을 때 나비를 물러나게 하는가 (맞부딪쳐 둘 다 튕긴 것도 든다). 뒤에서 밀친 것은 막은 것이 아니다: 골 쪽으로 보내 준다.
        private bool Blocks(int press, bool isSteering)
        {
            const int HitFrames = 20;
            bool isBlocked = false;
            Action<SimEvent> onEvent = e =>
            {
                bool isHit = e.Type == SimEventType.Hit && e.Actor == Director.PlayerCat && (e.Flags & SimEvent.FlagOwnGoal) == 0;
                isBlocked |= isHit || e.Type == SimEventType.Clash;
            };
            MatchRunner match = Match;
            match.SimEventRaised += onEvent;
            for (int i = 0; i < press + HitFrames && !isBlocked && Director.World.Runner.Y < LastY; i++)
            {
                if (i == press) match.PressShove();
                match.Advance(Frame, Hands(isSteering));
            }

            match.SimEventRaised -= onEvent;
            return isBlocked;
        }

        // "지금" 이 보이면 스틱을 나비 쪽으로 미는 사람, 아니면 스틱을 놓고 선 사람
        private SimInput Hands(bool isSteering)
        {
            var input = new SimInput { AimAssist = true };
            if (!isSteering || _help != PracticeHelp.Now) return input;
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            Vector2 to = new Vector2(Director.World.Runner.X - me.X, Director.World.Runner.Y - me.Y).normalized;
            input.MoveX = to.x;
            input.MoveY = to.y;
            return input;
        }

        [UnityTest]
        public IEnumerator Frames_OfPracticeAndCup_AllocateNothing()
        {
            yield return OpenPractice();
            Object.FindAnyObjectByType<PracticeSession>().Open(0);
            MeasureFrames("연습", default, 8);
            Services.Get<PlayerProfile>().FinishPractice();
            Services.Get<GameFlow>().Page = TitlePage.Menu;
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Match.enabled = false;
            while (Director.Stage != MatchStage.Result) Step();
            Match.Restart();
            while (Director.Stage != MatchStage.Run) Step();
            MeasureFrames("대회", new SimInput { MoveY = 0.2f }, 8);
            Assert.AreEqual(MatchStage.Run, Director.Stage, "전제: 잰 동안 경기가 돌았다");
        }

        /// <summary>진동이 없는 기기 (iPad) 에서는 켜도 아무 일이 없는 그 줄을 보이지 않고, 카드가 그만큼 줄어 빈 줄이 남지 않는다.</summary>
        [UnityTest]
        public IEnumerator Settings_DeviceWithoutVibration_HidesThatRow_AndTheCardCloses()
        {
            SeedProfile();
            yield return BootToTitle();
            Assert.IsFalse(Services.Get<IHaptics>().IsSupported, "전제: 에디터의 진동은 울리지 못한다");
            yield return Tap(SettingsButton);
            Assert.IsFalse(IsShown(SettingsCard + "/Vibration"));
            float without = ((RectTransform)Find(SettingsCard).transform).rect.height;
            float gap = CenterOf(SettingsCard + "/LeftHanded").y - CenterOf(SettingsCard + "/ReduceShake").y;
            yield return Tap(SettingsCard + "/CloseButton");

            Services.Unregister<IHaptics>();
            Services.Register<IHaptics>(new RecordingHaptics());
            yield return Tap(SettingsButton);
            Find(SettingsCard + "/Vibration");
            float with = ((RectTransform)Find(SettingsCard).transform).rect.height;
            Assert.Greater(with, without, "줄이 하나 는 만큼 카드가 길다");
            float wide = CenterOf(SettingsCard + "/LeftHanded").y - CenterOf(SettingsCard + "/ReduceShake").y;
            Assert.AreEqual(gap * 2f, wide, gap * 0.05f, "진동의 줄이 둘 사이에 들어간다");
        }

        [UnityTest]
        public IEnumerator Settings_FromTitle_ChangeSaveAndReachEveryPage()
        {
            SeedProfile();
            yield return BootToTitle();

            // 에디터의 진동은 울리지 못하는 것이라 그 줄이 숨는다. 진동이 있는 기기로 본다.
            Services.Unregister<IHaptics>();
            Services.Register<IHaptics>(new RecordingHaptics());
            var settings = Services.Get<DeviceSettings>();
            yield return Tap(SettingsButton);
            yield return Tap(SettingsCard + "/Music/LessButton");
            yield return Tap(SettingsCard + "/Sfx/LessButton");
            yield return Tap(SettingsCard + "/Sfx/LessButton");
            yield return Tap(SettingsCard + "/Sfx/MoreButton");
            yield return Tap(SettingsCard + "/LeftHanded");
            yield return Tap(SettingsCard + "/Vibration");
            yield return Tap(SettingsCard + "/ReduceShake");
            yield return Tap(SettingsCard + "/AimAssist");
            Assert.AreEqual(0.8f, settings.MusicVolume, 0.001f);
            Assert.AreEqual(0.8f, settings.SfxVolume, 0.001f);
            Assert.IsTrue(settings.IsLeftHanded);
            Assert.IsFalse(settings.IsVibrationOn);
            Assert.IsTrue(settings.IsReduceShakeOn);
            Assert.IsFalse(settings.IsAimAssistOn);

            yield return Tap(SettingsCard + "/FurButton");
            yield return Tap(FurCard + "/Fur_CheeseTabby");
            yield return Tap(FurCard + "/ConfirmButton");
            Assert.AreEqual("CheeseTabby", Services.Get<PlayerProfile>().Fur);
            yield return Tap(SettingsCard + "/CreditsButton");
            yield return Tap(CreditsCanvas + "/SkipButton");
            yield return Tap(SettingsCard + "/PracticeButton");
            yield return WaitForScene(SceneNames.Game);
            yield return Tap(PracticeCanvas + "/Content/SkipButton");
            yield return WaitForScene(SceneNames.Title);
            Find(StartButton);

            yield return Relaunch(SystemLanguage.English);
            Assert.IsTrue(Services.Get<DeviceSettings>().IsLeftHanded);
            Assert.AreEqual(0.8f, Services.Get<DeviceSettings>().MusicVolume, 0.001f);
        }

        [UnityTest]
        public IEnumerator Settings_FromPause_ReachTheMatchAndReturnToThePause()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseCanvas + "/Content/Card/SettingsButton");
            Assert.IsFalse(IsShown(ResumeButton), "설정 뒤에 창이 남아 있다");
            Assert.IsFalse(IsShown(SettingsCard + "/FurButton"), "경기를 버리는 단추는 경기 중에 없다");
            yield return Tap(SettingsCard + "/ReduceShake");
            yield return Tap(SettingsCard + "/AimAssist");
            yield return Tap(SettingsCloseButton);
            yield return Tap(ResumeButton);
            yield return WaitUntil(() => Match.ResumeSecondsLeft <= 0f, "세기의 끝");
            yield return null;
            Assert.IsFalse(Match.IsAimAssistOn);
            Assert.IsFalse(IsShown(SettingsCard));
        }

        [UnityTest]
        public IEnumerator Title_DamagedSave_SaysSoOnceAndStillStarts()
        {
            string file = Services.Get<SaveSystem>().FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, "{\"_formatVersion\":1,");
            LogAssert.ignoreFailingMessages = true;
            yield return Relaunch(SystemLanguage.English);
            yield return BootToTitle();
            LogAssert.ignoreFailingMessages = false;
            Find(TitleMenu + "/SaveNotice");
            Assert.AreEqual(1, Find(TitleMenu + "/SaveNotice").GetComponentsInChildren<TMP_Text>().Length);

            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);
            Assert.IsFalse(IsShown(TitleMenu + "/SaveNotice"), "켤 때마다 한 번만 알린다");
        }

        [Test]
        public void MapPicker_InTheEditor_IsShown()
        {
            Assert.IsTrue(BuildFeatures.HasMapPicker);
        }

        private IEnumerator OpenPractice()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return WaitForScene(SceneNames.Game);
            Match.enabled = false;
        }

        private static void SeedProfile()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
        }

        private static string Sections(string save)
        {
            return save.Substring(save.IndexOf("_sections", StringComparison.Ordinal));
        }

        // 대진표에서 시작해 우승할 때까지. press 는 그 단추를 누르는 손이다.
        private static IEnumerator PlayCup(Func<string, IEnumerator> press)
        {
            var campaign = Services.Get<CampaignProgress>();
            int matches = 0;
            int rewards = 0;
            while (!IsShown(EndingCanvas))
            {
                Find(BracketCard);
                yield return press(IsShown(BracketCard + "/GentleButton") ? BracketCard + "/GentleButton" : BracketCard + "/StartButton");
                yield return WaitForScene(SceneNames.Game);
                while (Services.Get<ISceneFlow>().CurrentScene == SceneNames.Game)
                {
                    Assert.Less(++matches, MaxMatches, "대회가 끝나지 않는다");
                    yield return FinishMatch();
                    if (IsShown(GentleButton))
                    {
                        yield return press(GentleButton);
                        continue;
                    }

                    string label = Find(RematchButton).GetComponentInChildren<TMP_Text>().text;
                    yield return press(RematchButton);
                    if (label == "Continue")
                    {
                        Assert.IsFalse(IsShown(RematchButton), "소품 카드 뒤에 결과 카드가 남아 있다");
                        Find(RewardCanvas + "/Content");
                        rewards++;
                        yield return press(RewardButton);
                    }

                    if (label == "Continue" || label == "To the Podium") yield return WaitForScene(SceneNames.Title);
                }
            }

            Assert.AreEqual(3, rewards, "예선, 본선, 준결승에서 하나씩 얻는다");
            Assert.IsTrue(campaign.IsWon("Final"));
            Debug.Log("[CupFlowTests] 대회를 " + matches + "경기에 끝냈다");
        }

        // 고정 프레임으로 결과까지 돌린다
        private static IEnumerator WalkCuts(string canvas, Func<IEnumerator> next, int count)
        {
            var show = Find(canvas).GetComponent<CutShow>();
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(i, show.Index);
                yield return WaitUntil(() => Find(canvas + "/Hint").GetComponent<CanvasGroup>().alpha > 0f, "컷을 넘길 수 있게 되기");
                yield return next();
            }

            Assert.IsFalse(IsShown(canvas), canvas + " 이 끝나지 않았다");
        }

        private static void AssertChampionOnDisk()
        {
            var reopened = new CampaignProgress(new SaveSystem(Path.GetDirectoryName(Services.Get<SaveSystem>().FilePath)));
            foreach (string round in new[] { "Qualifier", "Main", "Semifinal", "Final" }) Assert.IsTrue(reopened.IsWon(round), round);
            Assert.IsTrue(reopened.IsEndingSeen);
        }

        // 스틱은 밀고 있고 밀치기는 장면에 맞게 누른다
        private IEnumerator PlayPracticeByTouch()
        {
            yield return WaitUntil(() => IsShown(PracticeCanvas + "/Content"), "연습의 안내");
            var practice = Object.FindAnyObjectByType<PracticeSession>();
            PracticeStep step = default;
            Action<PracticeStep> onStep = s => step = s;
            Services.Get<EventBus>().Subscribe(onStep);
            Time.timeScale = PracticeTimeScale;
            Vector2 stick = CenterOf(StickZone);
            Vector2 shove = CenterOf(ShoveButton);
            float reach = Screen.height * 0.1f;
            Touch(1, TouchPhase.Began, stick);
            yield return null;
            int seen = 0;
            bool isShoving = false;
            bool isSteering = true;
            float held = 0f;
            float sinceCue = 0f;
            float deadline = Time.realtimeSinceStartup + 120f;
            while (Object.FindAnyObjectByType<PracticeSession>() != null && Services.Get<ISceneFlow>().CurrentScene == SceneNames.Game)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "연습이 끝나지 않는다. 장면 " + practice.Index + " " + Director.Stage + " " + Director.World.Runner.X + "," + Director.World.Runner.Y + " " + Director.World.Runner.State + " cd " + Director.World.Runner.Cooldown);
                seen |= 1 << practice.Index;
                bool isBlocking = !Director.PlayerRuns;
                World world = Director.World;
                CatBody me = world.GetCat(Director.PlayerCat);
                var move = new Vector2(Mathf.Clamp(-me.X, -1f, 1f), 1f);

                // 밀치는 장면에서는 짧게 두드리고, 모아 치는 두 장면(까미, 상자)에서는 쥐었다가 놓는다
                held += Time.deltaTime;

                // 막는 장면은 화면이 "지금" 이라고 짚어 줄 때 누른다 (첫 번은 놓친다)
                sinceCue = practice.Index == BlockScene && step.Help == PracticeHelp.Now ? sinceCue + Time.deltaTime : 0f;
                bool wantsShove = practice.Index switch
                {
                    0 => false,
                    2 => me.Y < world.GetCat(1).Y - 1.9f,
                    3 => Mathf.Repeat(held, 2.4f) < 0.8f,
                    BlockScene => sinceCue > 0f && Mathf.Repeat(sinceCue, 0.5f) < 0.2f,
                    _ => Mathf.Repeat(held, 0.5f) < 0.2f,
                };
                if (wantsShove != isShoving)
                {
                    isShoving = wantsShove;
                    Touch(2, isShoving ? TouchPhase.Began : TouchPhase.Ended, shove);
                }

                // 막는 장면은 나비의 길에 서서 시작한다: 스틱을 놓고 기다린다
                if (!isBlocking) Touch(1, TouchPhase.Moved, stick + move.normalized * reach);
                else if (isSteering) Touch(1, TouchPhase.Ended, stick);
                isSteering &= !isBlocking;
                yield return null;
            }

            if (isShoving) Touch(2, TouchPhase.Ended, shove);
            if (isSteering) Touch(1, TouchPhase.Ended, stick);
            Time.timeScale = 1f;
            if (Services.TryGet(out EventBus bus)) bus.Unsubscribe(onStep);
            Assert.AreEqual(0b11111, seen, "다섯 장면을 다 지난다");
            Assert.AreEqual(4, step.Index);
            Assert.IsTrue(step.IsDone);
        }

        private IEnumerator PressFor(string path)
        {
            // 순한 맛은 큰 단추의 아래(결과 카드)나 왼쪽(대진표)이다. 첫 방향키는 큰 단추를 짚기만 한다.
            if (path == GentleButton || path.EndsWith("/GentleButton"))
            {
                Key to = path == GentleButton ? Key.DownArrow : Key.LeftArrow;
                yield return Press(to);
                yield return Press(to);
                var menu = Object.FindAnyObjectByType<KeyMenu>();
                Assert.AreEqual("GentleButton", menu.Picked.name);
            }

            yield return Press(Key.Enter);
        }

        private IEnumerator Press(Key key)
        {
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }
    }
}
