using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 진짜 그림의 판을 남긴다: 네 화면비와 에디터의 가로 창, 폰 세로의 여섯 순간. 사람이 눈으로 볼 때만 쓴다.
    /// 환경 변수 CATMAKJA_CAPTURE_DIR 이 없으면 건너뛴다. 화면을 그리므로 -nographics 없이 돌린다.
    /// </summary>
    public sealed class GameCaptureTests : GameSceneTestBase
    {
        private const string DirVariable = "CATMAKJA_CAPTURE_DIR";
        private const int DepthBits = 24;
        private const float CanvasDistance = 1f;
        private const string BoxMoment = "x_collapse";
        private const int MaxMatches = 12;
        private const int MaxFrames = 20000;
        private const int PhoneWidth = 1170;
        private const int PhoneHeight = 2532;
        private const int FrontOrder = 20000;

        // 움직임을 보는 연속 그림: 초당 15장, 1초
        private const int SequenceStride = 4;
        private const int SequenceFrames = 15;
        private const int BeforeHit = 16;
        private const int TurnFrames = 20;
        private const int GoFrames = 70;
        private const uint SequenceSeed = 7u;

        private readonly List<string> _left = new List<string>();
        private string _dir;
        private MatchRunner _match;
        private Camera _camera;
        private RenderTexture _texture;
        private bool _hit;
        private readonly HashSet<SimEventType> _seen = new HashSet<SimEventType>();

        protected override bool TakesPictures => true;

        [UnityTest]
        public IEnumerator Capture_Game_ScreensAndMoments()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();

            var sizes = new[] { new Vector2Int(750, 1334), new Vector2Int(PhoneWidth, PhoneHeight), new Vector2Int(1290, 2796), new Vector2Int(2048, 2732), new Vector2Int(1920, 1080) };
            SetScreen(PhoneWidth, PhoneHeight);
            _match.Restart();
            while (Director.Stage != MatchStage.Run) _match.Advance(Frame, default);
            while (Director.World.Runner.Y < 8f && Director.Stage != MatchStage.Swap) _match.Advance(Frame, ScriptedPlayer.Think(Director));
            foreach (Vector2Int size in sizes)
            {
                SetScreen(size.x, size.y);
                SnapCamera();
                Save("screen_" + size.x + "x" + size.y);
            }

            // 막는 턴의 처음: 카메라가 코스의 가장 아래를 본다
            SetScreen(PhoneWidth, PhoneHeight);
            _left.AddRange(new[] { "m1_start", "m2_choke", "m3_shove", "m4_air", "m5_stun", "m6_goal", "x_blockturn", BoxMoment, "x_side", "x_after" });
            Director.SimEventRaised += OnEvent;
            for (int match = 0; match < MaxMatches && _left.Count > 0; match++)
            {
                _match.Restart();
                for (int frame = 0; frame < MaxFrames && Director.Stage != MatchStage.Result; frame++)
                {
                    _hit = false;
                    bool boxOnly = _left.Count == 1 && _left[0] == BoxMoment;
                    _match.Advance(Frame, boxOnly ? ScriptedPlayer.BreakBox(Director) : ScriptedPlayer.Think(Director));
                    Look();
                }

                yield return null;
            }

            Director.SimEventRaised -= OnEvent;
            Assert.IsEmpty(_left, "나오지 않은 순간: " + string.Join(", ", _left));
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        /// <summary>달리기와 부딪침을 초당 15장씩 1초 동안 남긴다. 부딪침은 먼저 한 번 돌려 시각을 안 뒤, 같은 씨앗의 경기에서 그 조금 앞부터 찍는다.</summary>
        [UnityTest]
        public IEnumerator Capture_Game_Sequences()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);

            // 같은 입력이면 같은 경기다. 씨앗은 다시 하기마다 바뀌므로 director 에 직접 준다.
            var starts = new Dictionary<string, int> { { "run", -1 }, { "turn", -1 }, { "shove", -1 }, { "charge", -1 }, { "grit", -1 } };
            int frame = 0;
            void Find(SimEvent e)
            {
                if (!Director.PlayerRuns || Director.Stage != MatchStage.Run) return;
                bool charged = (e.Flags & SimEvent.FlagCharged) != 0;
                if (e.Type == SimEventType.Hit && !charged && starts["shove"] == -1) starts["shove"] = frame - BeforeHit;
                if (e.Type == SimEventType.Hit && charged && starts["charge"] == -1) starts["charge"] = frame - BeforeHit * 2;
                if (e.Type == SimEventType.ArmorOn && starts["grit"] == -1) starts["grit"] = frame - BeforeHit;
            }

            Director.SimEventRaised += Find;
            foreach (bool isBox in new[] { false, true })
            {
                Director.Begin(SequenceSeed, true, false);
                int began = -1;
                for (frame = 0; frame < MaxFrames && Director.Half == 0; frame++)
                {
                    _match.Advance(Frame, Think(isBox));
                    if (began < 0 && Director.Stage == MatchStage.Run) began = frame;
                }

                if (starts["run"] == -1)
                {
                    starts["run"] = began + 12;
                    starts["turn"] = began + 70;
                }

                Director.SimEventRaised -= Find;
                foreach (string name in new List<string>(starts.Keys))
                {
                    if (starts[name] < 0) continue;
                    Director.Begin(SequenceSeed, true, false);
                    for (int i = 0; i < starts[name] + SequenceFrames * SequenceStride; i++)
                    {
                        // 방향 바꾸기는 좌우로 번갈아 민다
                        bool isTurning = name == "turn" && i >= starts[name];
                        var zigzag = new SimInput { MoveX = (i - starts[name]) / TurnFrames % 2 == 0 ? 1f : -1f, MoveY = 0.3f };
                        _match.Advance(Frame, isTurning ? zigzag : Think(isBox));
                        int shot = i - starts[name];
                        if (shot >= 0 && shot % SequenceStride == 0) Save("seq_" + name + (isBox ? "B" : "A") + "_" + (shot / SequenceStride).ToString("00"));
                    }

                    starts[name] = int.MinValue;
                    yield return null;
                }

                Director.SimEventRaised += Find;
            }

            Director.SimEventRaised -= Find;
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        /// <summary>상대가 우리 기록의 선을 넘는 순간을 초당 15장씩 2초 남긴다. 한 번 돌려 시각을 안 뒤 같은 씨앗으로 다시 돌려 찍는다.</summary>
        [UnityTest]
        public IEnumerator Capture_Game_RecordCrossing()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);
            const float RunSeconds = 14f;
            const int Before = 30;
            int crossed = -1;
            foreach (bool isShooting in new[] { false, true })
            {
                Director.Begin(SequenceSeed, true, false);

                // director 를 직접 다시 시작하면 첫 번의 결과 카드가 남는다
                Services.Get<EventBus>().Publish(new MatchBegan());
                for (int i = 0; i < MaxFrames && Director.Stage != MatchStage.Result; i++)
                {
                    bool isResting = Director.Half == 0 && Director.World.ClockSeconds > RunSeconds;
                    _match.Advance(Frame, isResting ? default : ScriptedPlayer.Think(Director));
                    if (!isShooting && crossed < 0 && Director.Stage == MatchStage.MatchEnd) crossed = i;
                    int shot = i - (crossed - Before);
                    if (isShooting && shot >= 0 && shot % SequenceStride == 0) Save("cross_" + (shot / SequenceStride).ToString("00"));
                }

                yield return null;
            }

            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        /// <summary>한국어 경기에서 중계가 종류마다 처음 뜬 순간, 슬로모션, 다시 보기의 앞·가운데·끝, 달리는 결과 카드를 남긴다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Capture_Game_Show()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return Relaunch(SystemLanguage.Korean);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);
            const int AfterLine = 18;
            const int ShowMatches = 24;
            const int ReplayShots = 8;
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            var told = new HashSet<string>();
            string line = null;
            int sinceLine = 0;
            int slowShots = 0;
            int replays = 0;
            Services.Get<EventBus>().Subscribe<CommentaryShown>(shown =>
            {
                line = KindOf(set, shown.Text.Replace('\n', ' '));
                sinceLine = 0;
            });
            for (int match = 0; match < ShowMatches; match++)
            {
                if (match % 2 == 0) ChooseCourse(new[] { "AlleyA", "RooftopA", "MarketA", "LivingA" }[match / 2 % 4]);
                else _match.Restart();
                bool wasSlow = false;
                float replayShot = 0f;
                for (int frame = 0; frame < MaxFrames && Director.Stage != MatchStage.Result; frame++)
                {
                    _match.Advance(Frame, ScriptedPlayer.Think(Director));
                    sinceLine++;

                    // 자막은 화면의 시간으로 들어온다
                    if (sinceLine == AfterLine && line != null && !told.Contains(line))
                    {
                        yield return CaptureClock.Wait(0.4f);
                        told.Add(line);
                        Save("say_" + line);
                    }

                    if (Director.IsSlow && !wasSlow && slowShots < 6) Save("slow_" + slowShots++);
                    wasSlow = Director.IsSlow;
                    if (Director.Stage != MatchStage.Replay)
                    {
                        if (replayShot > 0f) replays++;
                        replayShot = 0f;
                    }
                    else if (replays < ReplayShots && Director.StageTime >= replayShot)
                    {
                        if (replayShot == 0f)
                        {
                            Highlight best = Director.BestMoment;
                            TestContext.WriteLine("다시 보기 " + replays + ": " + best.Kind + " " + best.Score.ToString("0.0") + " 비춘 고양이 " + Director.Replay.Star + " 틱 " + best.FirstTick + "–" + best.LastTick + " 장면 " + Director.Replay.StartTick + "–" + Director.Replay.EndTick);
                        }

                        Save("replay_" + replays + "_" + Mathf.RoundToInt(replayShot * 10f).ToString("00"));
                        replayShot += 0.7f;
                    }
                }

                yield return null;
            }

            for (int i = 0; i < 6; i++)
            {
                yield return CaptureClock.Wait(0.45f);
                Save("race_" + i);
            }

            TestContext.WriteLine("본 중계: " + string.Join(", ", told));
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        /// <summary>막는 연습에서 나비가 나를 밀치고 지나가는 동안을 남긴다. 짚어 주는 말이 언제 사라지는지 본다.</summary>
        [UnityTest]
        public IEnumerator Capture_Game_PracticeSlipPast()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            const int BlockScene = 4;
            const int StrideFrames = 8;
            const float ComingFrom = 2.6f;
            yield return Relaunch(SystemLanguage.Korean);
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return WaitForScene(SceneNames.Game);
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);
            PracticeHelp help = PracticeHelp.None;
            Services.Get<EventBus>().Subscribe<PracticeStep>(step => help = step.Help);
            Object.FindAnyObjectByType<PracticeSession>().Open(BlockScene);
            while (help == PracticeHelp.None) _match.Advance(Frame, new SimInput { MoveX = 1f });

            // 가만히 선 사람은 나비에게 밀려 나가떨어지고, 나비는 그 옆을 지나간다
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            while (Director.World.Runner.Y < me.Y - ComingFrom) _match.Advance(Frame, default);
            Save("slip_coming");
            while (me.State != CatState.Air) _match.Advance(Frame, default);
            for (int shot = 0; shot < 4; shot++)
            {
                for (int i = 0; i < StrideFrames; i++) _match.Advance(Frame, default);
                Save("slip_" + shot);
            }

            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        // 글에서 사건을 되찾는다: 이름과 숫자가 들어가는 자리 앞까지 같은 줄이다
        private static string KindOf(CommentarySetAsset set, string text)
        {
            foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
            {
                for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                {
                    string line = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, CommentarySetAsset.KeyOf(kind, i, CommentaryTone.Solemn));
                    string longest = "";
                    foreach (string piece in line.Split(new[] { "{0}", "{1}" }, StringSplitOptions.None))
                    {
                        if (piece.Length > longest.Length) longest = piece;
                    }

                    if (text.Contains(longest)) return kind.ToString();
                }
            }

            return null;
        }

        /// <summary>소품 다섯의 쓰는 순간, 깔린 모습, 당하는 순간. 고양이를 그 자리에 세워 만든다.</summary>
        [UnityTest]
        public IEnumerator Capture_Game_ItemMoments()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);
            const int Me = World.RunnerIndex;
            const int Nabi = 1;
            const int Mochi = 2;
            Director.SimEventRaised += OnItemEvent;

            StartItem(ItemKind.Yarn, 0f, 16f);
            PlaceCat(Nabi, 1.6f, 20.2f);
            PlaceCat(Mochi, -2f, 24f);
            yield return Shoot("item_yarn_1use", 12, new SimInput { MoveX = 0.45f, MoveY = 1f });
            yield return Shoot("item_yarn_2path", 12, default);
            FieldItem yarn = MyItem();
            PlaceCat(Nabi, yarn.X + yarn.DirX * 1.3f, yarn.Y + yarn.DirY * 1.3f);
            yield return ShootAfter("item_yarn_3hit", SimEventType.YarnHit, 5, default);

            StartItem(ItemKind.Box, 0f, 16f);
            PlaceCat(Nabi, 0.2f, 19.5f);
            PlaceCat(Mochi, -2.4f, 24f);
            yield return Shoot("item_box_1use", 8, new SimInput { MoveY = 1f });
            yield return Shoot("item_box_2worn", 30, new SimInput { MoveY = 0.3f });
            StartItem(ItemKind.Box, 0f, 16f, false);
            PlaceCat(Nabi, 0f, 17.4f);
            PlaceCat(Mochi, -2.4f, 24f);
            CatBody boxed = Director.World.GetCat(Nabi);
            boxed.BoxTicks = 200;
            boxed.FaceX = 0f;
            boxed.FaceY = -1f;
            Director.QueuePress();
            yield return ShootAfter("item_box_3blocked", SimEventType.ItemBlocked, 5, new SimInput { MoveY = 1f });

            StartItem(ItemKind.Spring, 0f, 16f);
            PlaceCat(Nabi, 2.6f, 23f);
            PlaceCat(Mochi, -2.4f, 24f);
            yield return Shoot("item_spring_1use", 10, new SimInput { MoveX = 0.4f, MoveY = 1f });
            yield return Shoot("item_spring_2pad", 24, default);
            yield return ShootAfter("item_spring_3launch", SimEventType.SpringLaunch, 16, new SimInput { MoveX = 0.4f, MoveY = 1f });
            yield return ShootAfter("item_spring_4land", SimEventType.SpringLand, 4, default);

            StartItem(ItemKind.Cucumber, 0f, 16f);
            PlaceCat(Nabi, 2.6f, 23f);
            PlaceCat(Mochi, -2.6f, 24f);
            yield return Shoot("item_cucumber_1place", 14, new SimInput { MoveY = 1f });
            for (int i = 0; i < 20; i++) _match.Advance(Frame, new SimInput { MoveY = 1f });
            for (int i = 0; i < 25; i++) _match.Advance(Frame, default);
            yield return Shoot("item_cucumber_2armed", 10, default);
            FieldItem cucumber = MyItem();
            PlaceCat(Nabi, cucumber.X + 0.8f, cucumber.Y + 0.6f);
            yield return ShootAfter("item_cucumber_3scare", SimEventType.CucumberScare, 8, default);

            StartItem(ItemKind.Vacuum, 0f, 16f);
            PlaceCat(Nabi, 2.8f, 24f);
            PlaceCat(Mochi, -2.8f, 24f);
            yield return Shoot("item_vacuum_1mount", 40, new SimInput { MoveY = 1f });
            while (Director.World.GetCat(Me).State != CatState.Ride) _match.Advance(Frame, new SimInput { MoveY = 1f });
            yield return Shoot("item_vacuum_2ride", 10, new SimInput { MoveX = 0.5f, MoveY = 1f });
            PlaceCat(Nabi, Director.World.GetCat(Me).X + 0.5f, Director.World.GetCat(Me).Y + 1.1f);
            yield return ShootAfter("item_vacuum_3bump", SimEventType.VacuumBump, 5, new SimInput { MoveX = 0.3f, MoveY = 1f });
            yield return ShootAfter("item_vacuum_4crash", SimEventType.VacuumCrash, 12, new SimInput { MoveX = 1f });

            Director.SimEventRaised -= OnItemEvent;
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        /// <summary>맵 셋(과 뒷골목)의 출발, 길목, 장치의 예고, 장치에 당함, 골, 막는 턴. 장치의 순간은 고양이를 그 자리에 세워 만든다.</summary>
        [UnityTest]
        public IEnumerator Capture_Game_MapMoments()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);
            foreach (string course in new[] { "AlleyB", "RooftopA", "RooftopB", "MarketA", "MarketB", "LivingA", "LivingB" })
            {
                while (Director.Stage != MatchStage.Lineup) _match.Advance(Frame, default);
                ChooseCourse(course);
                Director.SimEventRaised += OnItemEvent;
                for (int i = 0; i < GoFrames; i++) _match.Advance(Frame, default);
                yield return Shoot("map_" + course + "_0card", 1, default);
                yield return ShootPlayed(course);
                if (course == "RooftopA")
                {
                    yield return StageHazard(course, SimEventType.WindWarn, SimEventType.WindBlow, 0f, 29f, 45);
                    StandAt(0f, 20.5f);
                    PlaceCat(World.RunnerIndex, 2.7f, 20.5f);
                    CatBody me = Director.World.Runner;
                    me.State = CatState.Air;
                    me.StateTicks = 60;
                    me.Vx = 8f;
                    yield return ShootAfter("map_" + course + "_5fall", SimEventType.Fall, 7, default);
                    yield return ShootAfter("map_" + course + "_6return", SimEventType.FallReturn, 12, default);
                }

                if (course == "MarketA") yield return StageHazard(course, SimEventType.BootWarn, SimEventType.HazardBump, 0.4f, 46.3f, 5);
                if (course == "LivingA") yield return StageHazard(course, SimEventType.PatrolTurn, SimEventType.HazardBump, 1.35f, 43f, 5);
                Director.SimEventRaised -= OnItemEvent;

                // 다음 코스는 대진 카드에서 고른다
                Director.Begin(SequenceSeed, true);
                Services.Get<EventBus>().Publish(new MatchBegan());
                yield return null;
            }

            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        // 손으로 하듯 한 경기를 돌리며 남긴다
        private IEnumerator ShootPlayed(string course)
        {
            Director.Begin(SequenceSeed, true, false);
            Services.Get<EventBus>().Publish(new MatchBegan());
            var left = new HashSet<string> { "1start", "2choke", "7goal", "8block", "9block" };
            for (int frame = 0; frame < MaxFrames && Director.Stage != MatchStage.Result; frame++)
            {
                _match.Advance(Frame, ScriptedPlayer.Think(Director));
                World world = Director.World;
                bool isRunning = Director.Stage == MatchStage.Run && world.Runner.State == CatState.Free;
                float y = world.Runner.Y;
                string moment = null;
                if (Director.PlayerRuns && Director.Stage == MatchStage.Run && world.ClockSeconds > 0.25f) moment = "1start";
                if (Director.PlayerRuns && isRunning && y > 33.2f && y < 35.4f) moment = "2choke";
                if (Director.PlayerRuns && isRunning && y > 69.3f) moment = "7goal";
                if (!Director.PlayerRuns && isRunning && y > 21.5f && y < 24f) moment = "8block";
                if (!Director.PlayerRuns && isRunning && y > 45.5f && y < 48f) moment = "9block";
                if (moment == null || !left.Remove(moment)) continue;
                Save("map_" + course + "_" + moment);
                if (moment != "2choke") continue;
                foreach (Vector2Int size in new[] { new Vector2Int(750, 1334), new Vector2Int(2048, 2732) })
                {
                    SetScreen(size.x, size.y);
                    SnapCamera();
                    Save("map_" + course + "_screen_" + size.x);
                }

                SetScreen(PhoneWidth, PhoneHeight);
                SnapCamera();
            }

            yield return null;
        }

        private IEnumerator StageHazard(string course, SimEventType warning, SimEventType hit, float x, float y, int after)
        {
            const int Warned = 40;
            foreach (float below in new[] { 5f, 0f })
            {
                // 예고가 올 때까지는 길에서 비켜서 있는다
                StandAt(-2.8f, y - below);
                Wait("map_" + course, warning);
                PlaceCat(Director.PlayerCat, x, y - below);
                _match.Advance(Frame, default);
                SnapCamera();
                yield return Shoot("map_" + course + (below > 0f ? "_3warn_far" : "_3warn"), Warned, default);
            }

            yield return ShootAfter("map_" + course + "_4hit", hit, after, default);
        }

        // 전반을 시작해 그 자리에 서고, 막는 고양이는 조금 앞의 양옆에 둔다
        private void StandAt(float x, float y)
        {
            Director.Begin(SequenceSeed, true, false);
            Services.Get<EventBus>().Publish(new MatchBegan());
            while (Director.Stage != MatchStage.Run) _match.Advance(Frame, default);
            for (int i = 0; i < GoFrames; i++) _match.Advance(Frame, default);
            PlaceCat(Director.PlayerCat, x, y);
            PlaceCat(1, 2.6f, y + 30f);
            PlaceCat(2, -2.6f, y + 30f);
            _match.Advance(Frame, default);
            SnapCamera();
        }

        private void OnItemEvent(SimEvent e)
        {
            _seen.Add(e.Type);
        }

        // 그 소품을 들고 전반을 시작해 그 자리에 선다. 쓰는 누름은 바로 들어간다.
        private void StartItem(ItemKind kind, float x, float y, bool isUsing = true)
        {
            Director.Begin(SequenceSeed, true);
            Director.ChooseItem(kind);
            Services.Get<EventBus>().Publish(new MatchBegan());
            while (Director.Stage != MatchStage.Run)
            {
                _match.Advance(Frame, default);
                if (Director.CanSkip) _match.Skip();
            }

            // 땅! 글자가 걷힌 뒤에, 길목 사이의 넓은 곳에서 찍는다
            PlaceCat(Director.PlayerCat, x, y);
            PlaceCat(1, 2.6f, y + 30f);
            PlaceCat(2, -2.6f, y + 30f);
            for (int i = 0; i < GoFrames; i++) _match.Advance(Frame, default);
            PlaceCat(Director.PlayerCat, x, y);
            PlaceCat(1, 2.6f, y + 30f);
            PlaceCat(2, -2.6f, y + 30f);
            SnapCamera();
            if (isUsing) Director.QueueItem();
        }

        private static void PlaceCat(int index, float x, float y)
        {
            CatBody cat = Director.World.GetCat(index);
            cat.X = x;
            cat.Y = y;
            cat.Vx = 0f;
            cat.Vy = 0f;
            cat.State = CatState.Free;
            cat.StateTicks = 0;
            cat.ImmuneTicks = 0;
        }

        private static FieldItem MyItem()
        {
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = Director.World.GetFieldItem(i);
                if (item.Active && item.Owner == Director.PlayerCat) return item;
            }

            throw new InvalidOperationException("내 소품이 없다");
        }

        private IEnumerator Shoot(string name, int frames, SimInput input)
        {
            for (int i = 0; i < frames; i++) _match.Advance(Frame, input);
            Save(name);
            yield return null;
        }

        private IEnumerator ShootAfter(string name, SimEventType type, int frames, SimInput input)
        {
            Wait(name, type, input);
            yield return Shoot(name, frames, default);
        }

        private void Wait(string name, SimEventType type, SimInput input = default)
        {
            const int Patience = 1200;
            _seen.Clear();
            int waited = 0;
            while (!_seen.Contains(type) && waited++ < Patience) _match.Advance(Frame, input);
            CollectionAssert.Contains(_seen, type, name + ": 사건이 나지 않았다");
        }

#if UNITY_EDITOR
        /// <summary>위로 달리는 뒷모습을 여섯 마리 다: 위로, 대각선, 방향 전환을 초당 15장씩. 고양이 둘레만 잘라 남긴다.</summary>
        [UnityTest]
        public IEnumerator Capture_Game_RunBackOfEveryCat()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);
            var view = Object.FindAnyObjectByType<PaintedMatchView>();

            // 위에서 잰 각도(도)를 시간(초)으로 준다
            var ways = new Dictionary<string, Func<float, float>>
            {
                { "up", _ => 0f },
                { "diagonal", _ => 40f },
                { "turns", seconds => seconds < 0.25f ? 0f : seconds < 0.5f ? 90f : seconds < 0.8f ? 0f : 180f },
            };
            (string Look, float Weight)[] cats = { ("HeroCheeseTabby", 1f), ("HeroGreyTabby", 1f), ("HeroTuxedo", 1f), ("Mochi", 1.35f), ("Nabi", 0.8f), ("Kkami", 1f) };
            foreach ((string name, float weight) in cats)
            {
                var look = UnityEditor.AssetDatabase.LoadAssetAtPath<CatLookAsset>("Assets/_Project/Data/SO_CatLook_" + name + ".asset");
                foreach (KeyValuePair<string, Func<float, float>> way in ways)
                {
                    Director.Begin(SequenceSeed, true, false);
                    while (Director.Stage != MatchStage.Run) _match.Advance(Frame, default);
                    CatView cat = view.GetCat(World.RunnerIndex);
                    cat.Show(look, weight, true, true, true);
                    int lead = SequenceFrames;
                    for (int i = -lead; i < SequenceFrames * SequenceStride; i++)
                    {
                        float angle = i < 0 ? way.Value(0f) : way.Value(i * Frame);
                        _match.Advance(Frame, new SimInput { MoveX = Mathf.Sin(angle * Mathf.Deg2Rad), MoveY = Mathf.Cos(angle * Mathf.Deg2Rad) });
                        if (i >= 0 && i % SequenceStride == 0) SaveAround(cat.transform.position, "back_" + way.Key + "_" + name + "_" + (i / SequenceStride).ToString("00"));
                    }
                }

                yield return null;
            }

            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        /// <summary>
        /// 옆 달리기·밀치기·모으기·눈물 고인 얼굴을 여섯 마리 다, 네 맵을 돌려 가며. 달리기는 초당 15장, 밀치는 순간은 프레임마다 남긴다 (고양이 둘레만 자른다).
        /// 주인공의 털 셋은 네 맵에 한 번씩 더 세워 흰 받침이 바닥에서 얼마나 서는지 본다.
        /// </summary>
        [UnityTest]
        public IEnumerator Capture_Game_ActionsOfEveryCat()
        {
            const int Lead = 8;
            const int RunShots = 10;
            const int ShoveShots = 16;
            const int HoldFrames = 36;
            const int ReleaseShots = 14;
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _match.enabled = false;
            _camera = Camera.main;
            UseCameraCanvases();
            SetScreen(PhoneWidth, PhoneHeight);
            var view = Object.FindAnyObjectByType<PaintedMatchView>();

            // 위에서 잰 각도(도)
            (string Name, float Angle)[] ways = { ("side", 90f), ("diagonal", 40f), ("up", 0f), ("down", 180f), ("left", -90f) };
            (string Look, float Weight, string Course)[] cats =
            {
                ("HeroCheeseTabby", 1f, "AlleyA"), ("HeroGreyTabby", 1f, "LivingB"), ("HeroTuxedo", 1f, "RooftopA"),
                ("Mochi", 1.35f, "MarketA"), ("Nabi", 0.8f, "LivingA"), ("Kkami", 1f, "AlleyB"),
            };
            foreach ((string name, float weight, string course) in cats)
            {
                var look = UnityEditor.AssetDatabase.LoadAssetAtPath<CatLookAsset>("Assets/_Project/Data/SO_CatLook_" + name + ".asset");
                ChooseCourse(course);
                foreach ((string way, float angle) in ways)
                {
                    var move = new SimInput { MoveX = Mathf.Sin(angle * Mathf.Deg2Rad), MoveY = Mathf.Cos(angle * Mathf.Deg2Rad) };
                    var hold = new SimInput { MoveX = move.MoveX, MoveY = move.MoveY, Shove = true };
                    CatView cat = Stage(view, look, weight, move);
                    for (int i = 0; i < Lead + RunShots * SequenceStride; i++)
                    {
                        _match.Advance(Frame, move);
                        int shot = i - Lead;
                        if (shot >= 0 && shot % SequenceStride == 0) SaveAround(cat.transform.position, "act_run_" + way + "_" + name + "_" + (shot / SequenceStride).ToString("00"));
                    }

                    // 가볍게 한 번: 시동, 돌진, 헛친 뒤의 빈틈까지 프레임마다
                    cat = Stage(view, look, weight, move);
                    for (int i = 0; i < Lead; i++) _match.Advance(Frame, move);
                    _match.Advance(Frame, hold);
                    for (int i = 0; i < ShoveShots; i++)
                    {
                        SaveAround(cat.transform.position, "act_shove_" + way + "_" + name + "_" + i.ToString("00"));
                        _match.Advance(Frame, move);
                    }

                    // 모아서: 모으는 동안은 드문드문, 놓은 뒤는 두 프레임마다
                    cat = Stage(view, look, weight, move);
                    for (int i = 0; i < Lead; i++) _match.Advance(Frame, move);
                    for (int i = 0; i < HoldFrames; i++)
                    {
                        _match.Advance(Frame, i < HoldFrames / 2 ? hold : new SimInput { Shove = true });
                        if (i % (SequenceStride * 3) == SequenceStride) SaveAround(cat.transform.position, "act_charge_" + way + "_" + name + "_" + (i / (SequenceStride * 3)).ToString("00"));
                    }

                    for (int i = 0; i < ReleaseShots * 2; i++)
                    {
                        _match.Advance(Frame, default);
                        if (i % 2 == 0) SaveAround(cat.transform.position, "act_charge_" + way + "_" + name + "_" + (HoldFrames / (SequenceStride * 3) + i / 2).ToString("00"));
                    }
                }

                yield return null;
            }

            // 내 고양이의 받침: 털 셋 × 맵의 바닥 여덟 장
            foreach (string course in new[] { "AlleyA", "AlleyB", "RooftopA", "RooftopB", "MarketA", "MarketB", "LivingA", "LivingB" })
            {
                ChooseCourse(course);
                foreach (string fur in new[] { "HeroCheeseTabby", "HeroGreyTabby", "HeroTuxedo" })
                {
                    var look = UnityEditor.AssetDatabase.LoadAssetAtPath<CatLookAsset>("Assets/_Project/Data/SO_CatLook_" + fur + ".asset");
                    CatView cat = Stage(view, look, 1f, default);
                    // 옮겨 세운 것이 걸음으로 보이지 않게 넉넉히 기다린다
                    for (int i = 0; i < Lead * 6; i++) _match.Advance(Frame, default);
                    SaveAround(cat.transform.position, "backing_" + course + "_" + fur + "_0stand");
                    for (int i = 0; i < Lead * 2; i++) _match.Advance(Frame, new SimInput { MoveX = 0.34f, MoveY = 0.94f });
                    SaveAround(cat.transform.position, "backing_" + course + "_" + fur + "_1up");
                    for (int i = 0; i < Lead * 2; i++) _match.Advance(Frame, new SimInput { MoveX = 1f });
                    SaveAround(cat.transform.position, "backing_" + course + "_" + fur + "_2side");
                }

                yield return null;
            }

            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        // 같은 판을 처음부터 다시 차리고 깃발 고양이를 그 고양이로 바꿔 세운다. 상대는 재워 두고, 갈 쪽의 반대편에서 출발시켜 담에 닿지 않게 한다.
        private CatView Stage(PaintedMatchView view, CatLookAsset look, float weight, SimInput move)
        {
            const float Aside = 2.4f;
            const float Ahead = 3f;
            Director.Begin(SequenceSeed, true, false);
            while (Director.Stage != MatchStage.Run) _match.Advance(Frame, default);
            World world = Director.World;
            for (int i = 0; i < world.CatCount; i++)
            {
                if (i == World.RunnerIndex) continue;
                world.GetCat(i).State = CatState.Dizzy;
                world.GetCat(i).StateTicks = int.MaxValue / 2;
            }

            world.Runner.X = -move.MoveX * Aside;
            world.Runner.Y += Ahead;
            CatView cat = view.GetCat(World.RunnerIndex);
            cat.Show(look, weight, true, true, true);
            return cat;
        }

        private void SaveAround(Vector3 feet, string name)
        {
            const int Width = 440;
            const int Height = 560;
            const int Below = 90;
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            Vector3 at = _camera.WorldToScreenPoint(feet);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            float x = Mathf.Clamp(at.x - Width / 2f, 0f, _texture.width - Width);
            float y = Mathf.Clamp(at.y - Below, 0f, _texture.height - Height);
            picture.ReadPixels(new Rect(x, y, Width, Height), 0, 0);
            picture.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), picture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.Destroy(picture);
        }
#endif

        private SimInput Think(bool isBox)
        {
            return isBox ? ScriptedPlayer.BreakBox(Director) : ScriptedPlayer.Think(Director);
        }

        private void OnEvent(SimEvent e)
        {
            _hit |= e.Type == SimEventType.Hit;
        }

        private void Look()
        {
            World world = Director.World;
            CatBody runner = world.Runner;
            CatBody me = world.GetCat(Director.PlayerCat);
            bool runs = Director.PlayerRuns;
            if (Director.Stage == MatchStage.Run && runs && world.ClockSeconds > 0.25f) Take("m1_start");
            if (runs && runner.State == CatState.Free && runner.Y > 20.5f && runner.Y < 23.2f && Distance(world, runner) < 2.4f) Take("m2_choke");
            if (runs && _hit && me.State == CatState.Lunge) Take("m3_shove");
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                if (runs && cat.State == CatState.Air && cat.StateTime < 0.2f) Take("m4_air");
                if (runs && cat.State == CatState.Roll && Mathf.Abs(cat.Vx) + Mathf.Abs(cat.Vy) < 1.4f) Take("m5_stun");
            }

            if (runs && runner.State == CatState.Free && runner.Y > 69.5f) Take("m6_goal");
            if (!runs && Director.Stage == MatchStage.Run && world.ClockSeconds > 3f) Take("x_blockturn");
            for (int b = 0; b < world.BoxCount; b++)
            {
                if (world.BoxCollapsed(b) && Mathf.Abs(runner.Y - world.ChokeY(world.BoxChoke(b))) < 3f) Take(BoxMoment);
            }

            if (runs && runner.State == CatState.Free && Mathf.Abs(world.Observe(World.RunnerIndex, 0).Vx) > 1.5f && runner.Y > 13f) Take("x_side");
            if (Director.Stage == MatchStage.Swap) Take("x_after");
        }

        private static float Distance(World world, CatBody cat)
        {
            float best = float.MaxValue;
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody other = world.GetCat(i);
                if (other.Team != cat.Team) best = Mathf.Min(best, Vector2.Distance(new Vector2(cat.X, cat.Y), new Vector2(other.X, other.Y)));
            }

            return best;
        }

        private void Take(string moment)
        {
            if (_left.Remove(moment)) Save(moment);
        }

        private void SetScreen(int width, int height)
        {
            RenderTexture old = _texture;
            _texture = new RenderTexture(width, height, DepthBits);
            _camera.targetTexture = _texture;
            if (old == null) return;
            old.Release();
            Object.Destroy(old);
        }

        private void SnapCamera()
        {
            _camera.GetComponent<MatchCamera>().Snap(Director.DrawY(Director.PlayerCat), Director.DrawY(World.RunnerIndex), Director.PlayerRuns);
        }

        private void UseCameraCanvases()
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

                // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다. 카메라 공간으로 바꿔 같은 그림에 담는다.
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = CanvasDistance;
                canvas.sortingOrder += FrontOrder;
            }
        }

        private void Save(string name)
        {
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            var picture = new Texture2D(_texture.width, _texture.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, _texture.width, _texture.height), 0, 0);
            picture.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), picture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.Destroy(picture);
        }
    }
}
