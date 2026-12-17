using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.View;
using CatGames.Core;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기 하나를 돌린다: 입력 → 시뮬레이션 → 카메라와 그림. Game 씬(진짜 그림)과 ProtoMatch 씬(도형 그림, 재미 관문)이 함께 쓴다.
    /// 무엇으로 그릴지는 씬이 꽂은 MatchView 가 정한다. 서비스를 모른다: Game 씬에서는 GameSession 이 아래의 이벤트를 듣고 EventBus 로 옮긴다.
    /// 키: Esc·P 일시정지, WASD·화살표 이동, Space·J 밀치기(누르고 있으면 모아 치기), K·E 소품, 대진 카드에서 1–5 소품 고르기, R 다시 하기. ProtoMatch 씬에서만 Tab 달리는 순서 바꾸기, 1·2·3 난이도.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class MatchRunner : MonoBehaviour
    {
        // EventSystem(순서 0)이 이 프레임의 손가락을 넘긴 뒤에 돈다: 누른 프레임에 시동이 걸린다
        private const int ExecutionOrder = 10;

        private const uint SeedStep = 7919u;

        // 손가락이 닿은 프레임에 TouchShove 가 먼저 오고, 같은 누름이 가상 게임패드를 거쳐 이 안에 한 번 더 온다
        private const int TouchEchoFrames = 3;

        [SerializeField] private SimTuningAsset _tuning;
        [SerializeField] private ItemTuningAsset _items;
        [SerializeField] private HazardTuningAsset _hazards;
        [SerializeField] private AiTuningAsset _ai;

        // 임시 판의 코스와 상대. Game 씬의 경기는 언제나 Play 로 조건을 받는다.
        [SerializeField] private CourseAsset _protoCourse;
        [SerializeField] private MatchRivals _protoRivals;
        [SerializeField] private FeelSettingsAsset _feel;
        [SerializeField] private PersonaAsset _player;
        [SerializeField] private AiLevelAsset[] _levels;
        [SerializeField] private int _startLevel = 1;

        // 임시 판의 씨앗. 정해진 판은 MatchPlan 이나 MatchSeeds 에서 받는다.
        [SerializeField] private uint _seed = 1u;
        [SerializeField] private MatchCamera _camera;
        [SerializeField] private MatchView _view;

        // 임시 판에만 있다
        [SerializeField] private ProtoHud _protoHud;

        // 카드와 카메라 훑기가 있는 경기인가 (Game 씬)
        [SerializeField] private bool _isStaged;

        private PlayerControls _controls;
        private ProtoShapes _shapes;
        private SimConfig _config;
        private MatchDirector[] _directors;
        private MatchDirector _director;

        // Play 로 받은 조건. 없으면 임시 판이다.
        private MatchPlan _plan;
        private CourseAsset _playedCourse;
        private PersonaAsset _partner;
        private PersonaAsset _enemyRunner;
        private PersonaAsset _enemyMate;
        private bool _isPractice;
        private bool _playerRunsFirst = true;
        private uint _nextSeed;
        private bool _built;
        private bool _isPaused;
        private float _resumeLeft;
        private bool _wasSwept;
        private bool _isReplaying;
        private int _touchedFrame = -TouchEchoFrames;
        private int _itemTouchedFrame = -TouchEchoFrames;

        // 카드나 훑기에서부터 쥐고 있는 밀치기 (그것을 넘긴 누름도 든다). 땅! 할 때까지 쥐고 있으면 그때부터 먹고, 그 전에 떼면 없던 일이다.
        private bool _isShoveHeldOver;

        // 달리기 전이나 이어 하기를 세는 동안 누른 소품. 스틱과 밀치기처럼 시작하거나 이어질 때까지 쥐고 있으면 그때 쓰고, 그 전에 떼면 없던 일이다.
        private bool _isItemHeldOver;

        /// <summary>맵의 그림을 읽지 못해 판을 차리지 못했다. 아무것도 돌지 않는다.</summary>
        public event Action MapMissing;

        /// <summary>새 경기가 시작했다 (첫 경기, 다시 하기, 난이도와 순서 바꾸기).</summary>
        public event Action MatchBegan;

        /// <summary>승패가 났다.</summary>
        public event Action MatchEnded;

        /// <summary>구간이 바뀌었다.</summary>
        public event Action StageChanged;

        /// <summary>시뮬레이션의 사건 하나 (소리와 진동이 듣는다).</summary>
        public event Action<SimEvent> SimEventRaised;

        /// <summary>한 프레임을 나아가고 그렸다. 멈춰 있는 동안에는 오지 않는다.</summary>
        public event Action Advanced;

        /// <summary>일시정지 키가 눌렸다.</summary>
        public event Action PausePressed;

        /// <summary>다시 하기 키가 눌렸다 (카드가 있는 경기만. 대회에서 무엇을 다시 할지는 GameSession 이 정한다).</summary>
        public event Action RestartPressed;

        /// <summary>대진 카드에서 소품을 골랐다.</summary>
        public event Action<ItemKind> ItemChosen;

        /// <summary>달리는 중에 소품 단추를 눌렀는데 쓸 것이 없다.</summary>
        public event Action ItemRefused;

        /// <summary>지금 도는 경기 (테스트와 캡처가 본다).</summary>
        public MatchDirector Director => _director;

        public FeelSettingsAsset Feel => _feel;

        /// <summary>이 경기의 조건. 임시 판이면 null.</summary>
        public MatchPlan Plan => _plan;

        /// <summary>이 경기의 코스.</summary>
        public CourseAsset Course => _playedCourse;

        /// <summary>이 경기의 넷: 나, 짝꿍, 상대 둘.</summary>
        public PersonaAsset Player => _player;
        public PersonaAsset Partner => _partner;
        public PersonaAsset EnemyRunner => _enemyRunner;
        public PersonaAsset EnemyMate => _enemyMate;

        /// <summary>내 고양이의 그림. 정하지 않으면 주인공의 기본 털이다. 판을 차리기 전에 정한다.</summary>
        public CatLookAsset PlayerLook { get; set; }

        /// <summary>아직 못 얻은 소품들 (ItemKind 의 번호가 비트의 자리). 골라도 듣지 않는다.</summary>
        public int LockedItems { get; set; }

        /// <summary>경기에 가져가는 소품. 판을 차리기 전에 정하고, 카드에서 고르면 따라 바뀐다.</summary>
        public ItemKind Item { get; set; } = ItemKind.Yarn;

        /// <summary>연습인가.</summary>
        public bool IsPractice => _isPractice;

        /// <summary>조준 보정을 쓰는가 (기기 설정).</summary>
        public bool IsAimAssistOn { get; set; } = true;

        public bool IsPaused => _isPaused;

        /// <summary>지금까지 흐른 화면의 시간 (초). 멈춰 있거나 이어 하기를 세는 동안에는 가지 않는다.</summary>
        public float Elapsed { get; private set; }

        /// <summary>계속을 누른 뒤 이어지기까지 남은 시간.</summary>
        public float ResumeSecondsLeft => _resumeLeft;

        private bool IsFrozen => !_built || _isPaused || _resumeLeft > 0f;

        private void Awake()
        {
            _controls = new PlayerControls();
            if (_protoHud != null) _shapes = new ProtoShapes();
        }

        private void Start()
        {
            // 연습은 PracticeSession 이 첫 장면을 연다
            if (EnsureBuilt() && !_isPractice) Begin(true);
        }

        private void OnEnable()
        {
            _controls.Enable();
        }

        private void OnDisable()
        {
            _controls.Disable();
        }

        private void OnDestroy()
        {
            if (_director != null) Unsubscribe(_director);
            _controls.Dispose();
            _shapes?.Dispose();
        }

        private void Update()
        {
            if (!_built) return;
            ReadKeys();
            Vector2 move = _controls.Move;
            var input = new SimInput { MoveX = move.x, MoveY = move.y, Shove = ReadShove(), AimAssist = IsAimAssistOn };
            if (_controls.ShovePressedThisFrame && Time.frameCount - _touchedFrame >= TouchEchoFrames) PressShove();
            if (_controls.ItemPressedThisFrame && Time.frameCount - _itemTouchedFrame >= TouchEchoFrames) PressItem();
            ReadHeldItem();

            // 배속(timeScale)을 따른다: 테스트가 빨리 돌리고, 히트스톱은 MatchDirector 가 시뮬레이션 시계만 멈춘다
            Advance(Time.deltaTime, input);
        }

        /// <summary>한 프레임을 나아가고 그린다. Update 가 부르는 것과 같은 길이고, 테스트와 캡처는 이 컴포넌트를 끄고 정해진 입력으로 직접 부른다. 할당이 없다.</summary>
        public void Advance(float deltaTime, SimInput input)
        {
            if (_isPaused) return;
            if (_resumeLeft > 0f)
            {
                _resumeLeft = Mathf.Max(0f, _resumeLeft - deltaTime);
                Advanced?.Invoke();
                return;
            }

            Elapsed += deltaTime;
            _director.Tick(deltaTime, input);
            MoveCamera(deltaTime);
            _view.Render(_isReplaying ? _director.Replay : _director, deltaTime);
            if (_protoHud != null) _protoHud.Render(_director);
            Advanced?.Invoke();
        }

        /// <summary>그 고양이가 선 자리가 화면의 어디인가 (왼쪽 아래가 0, 오른쪽 위가 1).</summary>
        public Vector2 ViewOf(int cat)
        {
            return ToView(new Vector2(_director.DrawX(cat), _director.DrawY(cat)));
        }

        /// <summary>판의 그 자리가 화면의 어디인가 (왼쪽 아래가 0, 오른쪽 위가 1).</summary>
        public Vector2 ToView(Vector2 point)
        {
            return _camera.ToView(point);
        }

        /// <summary>손가락이 밀치기 단추에 닿았다. 가상 게임패드의 값을 기다리지 않고 이 프레임에 시동을 건다.</summary>
        public void TouchShove()
        {
            _touchedFrame = Time.frameCount;
            PressShove();
        }

        /// <summary>밀치기가 막 눌렸다. 달리는 중이면 다음 Advance 에서 시동을 걸고, 카드나 훑기가 떠 있으면 넘긴다.</summary>
        public void PressShove()
        {
            if (IsFrozen) return;
            if (_director.CanSkip)
            {
                _isShoveHeldOver = true;
                _director.Skip();
                return;
            }

            _director.QueuePress();
        }

        /// <summary>손가락이 소품 단추에 닿았다.</summary>
        public void TouchItem()
        {
            _itemTouchedFrame = Time.frameCount;
            PressItem();
        }

        /// <summary>소품 단추가 막 눌렸다. 달리는 중이면 소품을 쓰고, 카드나 훑기가 떠 있으면 화면의 다른 곳처럼 넘긴다. 쥐고 있으면 달리기 시작할 때 쓴다.</summary>
        public void PressItem()
        {
            if (IsFrozen)
            {
                _isItemHeldOver = _built && !_isPaused;
                return;
            }

            if (_director.Stage != MatchStage.Run)
            {
                _isItemHeldOver = true;
                _director.Skip();
                return;
            }

            _director.QueueItem();
            if (_director.World.GetCat(_director.PlayerCat).ItemUses <= 0) ItemRefused?.Invoke();
        }

        /// <summary>가져갈 소품을 고른다. 대진 카드와, 끝난 뒤의 결과 카드에서만 듣는다 (MatchDirector.CanChooseItem).</summary>
        public void ChooseItem(ItemKind kind)
        {
            if (IsFrozen || !_director.CanChooseItem || kind == ItemKind.None || IsLocked(kind)) return;
            Item = kind;
            _director.ChooseItem(kind);
            ItemChosen?.Invoke(kind);
        }

        /// <summary>정해진 조건의 경기를 차린다. 씬이 열리는 동안(Start 전)에 부르면 그 경기로 시작하고, 그 뒤에 부르면 곧바로 대진 카드부터 새로 시작한다.</summary>
        public void Play(MatchPlan plan, bool isPractice = false)
        {
            _plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _isPractice = isPractice;
            if (!_built) return;
            if (Prepare() && !isPractice) Begin(true);
        }

        /// <summary>연습 장면 하나를 차리고 시작한다 (PracticeSession).</summary>
        public void PlayScene(in PracticeScene scene, uint seed)
        {
            // 씬이 열리며 켜진 오브젝트의 Start 는 이쪽보다 먼저 올 수 있다
            if (!EnsureBuilt()) return;
            PersonaAsset other = scene.Other != null ? scene.Other : _enemyRunner;
            _isPaused = false;
            _resumeLeft = 0f;
            _isItemHeldOver = false;
            _enemyRunner = other;
            _view.Cast = new MatchCast(Look, _partner.Look, other.Look, _enemyMate.Look);
            _director.BeginPractice(new PracticeSetup
            {
                PlayerRuns = scene.PlayerRuns,
                PlayerX = scene.Player.x,
                PlayerY = scene.Player.y,
                Other = scene.Other != null ? scene.Other.ToSim().Spec : null,
                OtherX = scene.OtherAt.x,
                OtherY = scene.OtherAt.y,
                IsOtherAsleep = scene.IsOtherAsleep,
                OtherWaits = scene.OtherWaits,
                Seed = seed,
            });
            _view.MarkGoal(scene.Goal == PracticeGoal.Move, new Vector2(0f, scene.GoalY));
            MatchBegan?.Invoke();
        }

        /// <summary>카드나 카메라 훑기를 넘긴다.</summary>
        public void Skip()
        {
            if (!IsFrozen) _director.Skip();
        }

        /// <summary>경기를 멈춘다. 이미 멈췄거나 결과가 난 뒤면 false.</summary>
        public bool Pause()
        {
            if (_isPaused || _director == null || _director.Stage == MatchStage.Result) return false;
            _isPaused = true;
            _resumeLeft = 0f;
            return true;
        }

        /// <summary>멈춤을 푼다. 달리던 중이면 조금 세고 이어진다.</summary>
        public void Resume()
        {
            if (!_isPaused) return;
            _isPaused = false;
            bool isRunning = _director.Stage == MatchStage.Prep || _director.Stage == MatchStage.Run;
            _resumeLeft = isRunning ? _feel.ResumeSeconds : 0f;
        }

        /// <summary>같은 줄세우기로 새 경기를 시작한다 (R 키와 같다). 방금 본 상대라 대진 카드는 건너뛴다.</summary>
        public void Restart()
        {
            Begin(false);
        }

        /// <summary>흔들림 줄이기를 쓰는가 (기기 설정).</summary>
        public void SetShakeReduced(bool isReduced)
        {
            _camera.IsShakeReduced = isReduced;
            _view.IsCalm = isReduced;
        }

        /// <summary>이번 턴에 세계의 그 번호를 맡은 고양이.</summary>
        public PersonaAsset GetPersona(int cat)
        {
            bool playerRuns = _director.PlayerRuns;
            switch (cat)
            {
                case World.RunnerIndex:
                    return playerRuns ? _player : _enemyRunner;
                case 1:
                    return playerRuns ? _enemyRunner : _player;
                default:
                    return playerRuns ? _enemyMate : _partner;
            }
        }

        private CatLookAsset Look => PlayerLook != null ? PlayerLook : _player.Look;

        private bool IsLocked(ItemKind kind)
        {
            return (LockedItems & (1 << (int)kind)) != 0;
        }

        // 정해진 조건으로 판을 차린다. 다시 하기는 할당 없이 Begin 만 부른다.
        private bool EnsureBuilt()
        {
            if (_built) return true;
            _nextSeed = _seed;
            if (!Prepare()) return false;
            if (_protoHud != null) _protoHud.Build(_director.World, _shapes);
            _built = true;
            return true;
        }

        private bool Prepare()
        {
            if (_plan == null) TakeProto();
            else TakePlan();

            // 앞 판의 그림은 이미 치워졌다. 그릴 수 없으면 앞 판도 이어 가지 않는다.
            if (!_view.Prepare(Course.Map))
            {
                _built = false;
                MapMissing?.Invoke();
                return false;
            }

            PersonaAsset[] personas = { _player, _partner, _enemyRunner, _enemyMate };

            MutatorAsset[] mutators = _plan == null || _plan.Mutator == null ? Array.Empty<MutatorAsset>() : new[] { _plan.Mutator };

            // 임시 판은 난이도마다 경기 하나를 미리 만들어 두고 (1·2·3 키), 정해진 판은 하나뿐이다
            AiLevelAsset[] levels = _plan == null ? _levels : new[] { _plan.EnemyLevel, _plan.PartnerLevel };
            _config = SimConfigFactory.Build(_tuning, _items, _hazards, _ai, new[] { Course }, mutators, personas, levels);

            // 개발 빌드의 견줄 값 (타이틀의 "헛치기 짧게"). 이 경기의 복사본만 고친다: 에셋은 그대로고, 본 경기와 다시 보기가 같은 값을 쓴다.
            if (BuildFeatures.HasDevOptions && Services.TryGet(out DevOptions dev) && dev.IsWhiffShort)
            {
                _config.Tuning.ShoveRecover = _config.Tuning.ShoveRecoverShort;
            }
            if (mutators.Length > 0) _config.Mutator = _config.Mutators[0];
            _directors = new MatchDirector[_plan == null ? levels.Length : 1];
            for (int i = 0; i < _directors.Length; i++)
            {
                var lineup = new MatchLineup(
                    _config.Personas[0], _config.Personas[1], _config.Personas[2], _config.Personas[3], _config.Levels[i], _plan == null ? _isStaged : _plan.HasItems);
                lineup.PlayerItem = Item;
                if (_plan != null)
                {
                    lineup.PartnerLevel = _config.Levels[1];
                    lineup.EnemiesBringItems = _plan.EnemiesBringItems;
                    lineup.EnemyItemUses = _plan.EnemyItemUses;
                }

                _directors[i] = new MatchDirector(_config, lineup, _feel, _isStaged);
            }

            Use(_plan == null ? Mathf.Clamp(_startLevel, 0, _directors.Length - 1) : 0);
            _view.Build(_director, new MatchCast(Look, _partner.Look, _enemyRunner.Look, _enemyMate.Look));
            _camera.Init(_feel, _config.Course.Length);
            return true;
        }

        private void TakeProto()
        {
            _playedCourse = _protoCourse;
            _partner = _protoRivals.Partner;
            _enemyRunner = _protoRivals.EnemyRunner;
            _enemyMate = _protoRivals.EnemyMate;
        }

        private void TakePlan()
        {
            _playedCourse = _plan.Course;
            _partner = _plan.Partner;
            _enemyRunner = _plan.EnemyRunner;
            _enemyMate = _plan.EnemyMate;
            _playerRunsFirst = _plan.PlayerRunsFirst;
        }

        private bool ReadShove()
        {
            bool isHeld = _controls.ShoveHeld;

            // 손가락이 닿은 프레임의 값은 가상 게임패드를 거쳐 조금 뒤에 온다. 그 사이를 뗀 것으로 보지 않는다.
            bool isArriving = Time.frameCount - _touchedFrame < TouchEchoFrames;
            switch (_director.Stage)
            {
                case MatchStage.Run:
                    _isShoveHeldOver = false;
                    break;
                case MatchStage.Prep:
                    _isShoveHeldOver &= isHeld || isArriving;
                    break;
                default:
                    _isShoveHeldOver = isHeld;
                    break;
            }

            return isHeld && !_isShoveHeldOver;
        }

        private void ReadHeldItem()
        {
            if (!_isItemHeldOver) return;

            // 손가락이 닿은 프레임의 값은 조금 뒤에 온다 (ReadShove 와 같다)
            bool isHeld = _controls.ItemHeld || Time.frameCount - _itemTouchedFrame < TouchEchoFrames;
            if (_isPaused || !isHeld)
            {
                _isItemHeldOver = false;
            }
            else if (_resumeLeft <= 0f && _director.Stage == MatchStage.Run)
            {
                _isItemHeldOver = false;
                PressItem();
            }
        }

        private void ReadKeys()
        {
            if (_controls.PausePressedThisFrame) PausePressed?.Invoke();
            if (_controls.RestartPressedThisFrame)
            {
                if (_isStaged) RestartPressed?.Invoke();
                else Restart();
                return;
            }

            int number = _controls.NumberPressedThisFrame;
            if (_isStaged)
            {
                if (number > 0) ChooseItem((ItemKind)number);
                return;
            }

            // 순서와 난이도 바꾸기는 재미를 보는 임시 판의 시험용 키다
            int level = number;
            if (level > 0 && level <= _directors.Length)
            {
                Use(level - 1);
                Restart();
            }
            else if (_controls.SwapPressedThisFrame)
            {
                _playerRunsFirst = !_playerRunsFirst;
                Restart();
            }
        }

        private void Begin(bool showLineup)
        {
            _isPaused = false;
            _resumeLeft = 0f;
            _isItemHeldOver = false;
            _director.Begin(NextSeed(), _playerRunsFirst, showLineup);
            MatchBegan?.Invoke();
        }

        // 조건이 정한 씨앗(오늘의 골목)이 먼저다. 그 밖의 정해진 판은 앱이 켜진 동안 이어지는 흐름에서 꺼내고,
        // 조건이 없는 임시 판만 씬에 적힌 값에서 시작한다 (늘 같은 판).
        private uint NextSeed()
        {
            if (_plan != null) return _plan.Seed != 0u ? _plan.Seed : Services.Get<MatchSeeds>().Next();
            uint seed = _nextSeed;
            _nextSeed += SeedStep;
            return seed;
        }

        private void MoveCamera(float deltaTime)
        {
            if (_isReplaying)
            {
                ReplayScene replay = _director.Replay;
                _camera.Frame(new Vector2(replay.DrawX(replay.Star), replay.DrawY(replay.Star)), false, deltaTime);
                return;
            }

            _camera.Approach(_director.IsSlow ? _feel.SlowZoom : 1f, deltaTime);
            float ownerY = _director.DrawY(_director.PlayerCat);
            float runnerY = _director.DrawY(World.RunnerIndex);
            bool isSweeping = _director.Stage == MatchStage.Lineup || _director.Stage == MatchStage.Sweep;
            LookAhead(isSweeping || _director.Stage == MatchStage.Prep);
            if (isSweeping)
            {
                // 결승선에서 출발선으로 훑어 어디까지 가야 하는지 먼저 보인다 (허브 §4.2)
                float k = _director.Stage == MatchStage.Sweep ? _director.StageTime / _feel.SweepSeconds : 0f;
                _camera.Sweep(k, ownerY, runnerY, _director.PlayerRuns);
            }
            else if (_director.Half == 1 && _director.World.Phase == TurnPhase.Done)
            {
                // 승패가 갈린 자리는 깃발 고양이다: 멀리서 막고 있었어도 기록 앞(또는 위)에 선 모습을 보여 준다
                _camera.FollowDecided(runnerY, deltaTime);
            }
            else
            {
                // 훑기를 눌러 넘겼으면 남은 길을 건너뛴다
                if (_wasSwept) _camera.Snap(ownerY, runnerY, _director.PlayerRuns);
                _camera.Follow(ownerY, runnerY, _director.PlayerRuns, deltaTime);
            }

            _wasSwept = isSweeping;
        }

        // 달리는 턴이 시작되기 전에는 첫 길목을 막아선 상대가 점수판 뒤에 숨지 않게 카메라가 조금 올려다본다
        private void LookAhead(bool isBeforeRun)
        {
            // 둘 다 보여야 하니 더 멀리 물러선 쪽을 잰다
            float rivalY = float.NegativeInfinity;
            if (isBeforeRun && _director.PlayerRuns)
            {
                World world = _director.World;
                float ownerY = _director.DrawY(_director.PlayerCat);
                for (int i = 0; i < world.CatCount; i++)
                {
                    float y = _director.DrawY(i);
                    if (world.GetCat(i).Team != world.Runner.Team && y > ownerY && y > rivalY) rivalY = y;
                }
            }

            _camera.LookAhead(!float.IsNegativeInfinity(rivalY), rivalY);
        }

        private void Use(int level)
        {
            if (_director != null) Unsubscribe(_director);
            _director = _directors[level];
            _director.SimEventRaised += OnSimEventRaised;
            if (_director.Replay != null) _director.Replay.EventRaised += OnReplayEventRaised;
            _director.TurnStarted += OnTurnStarted;
            _director.StageChanged += OnStageChanged;
            _director.MatchEnded += OnMatchEnded;
        }

        private void Unsubscribe(MatchDirector director)
        {
            director.SimEventRaised -= OnSimEventRaised;
            if (director.Replay != null) director.Replay.EventRaised -= OnReplayEventRaised;
            director.TurnStarted -= OnTurnStarted;
            director.StageChanged -= OnStageChanged;
            director.MatchEnded -= OnMatchEnded;
        }

        private void OnTurnStarted()
        {
            _isReplaying = false;
            if (!_built) return;
            World world = _director.World;
            LookAhead(_director.Stage != MatchStage.Run);
            _camera.Snap(world.GetCat(_director.PlayerCat).Y, world.Runner.Y, _director.PlayerRuns);
            _view.BeginTurn(_director);
        }

        private void OnStageChanged()
        {
            bool isReplay = _director.Stage == MatchStage.Replay;
            if (isReplay != _isReplaying) SwitchScene(isReplay);
            StageChanged?.Invoke();
        }

        private void SwitchScene(bool isReplay)
        {
            _isReplaying = isReplay;
            if (isReplay)
            {
                ReplayScene replay = _director.Replay;
                _view.SwitchScene(replay);
                _camera.Frame(new Vector2(replay.DrawX(replay.Star), replay.DrawY(replay.Star)), true, 0f);
                return;
            }

            // 끝난 순간의 자리로 돌아온다: 전반은 내 고양이, 후반은 승패가 갈린 깃발 고양이다
            _view.SwitchScene(_director);
            float runnerY = _director.DrawY(World.RunnerIndex);
            bool isDecided = _director.Half == 1;
            _camera.Snap(isDecided ? runnerY : _director.DrawY(_director.PlayerCat), runnerY, isDecided || _director.PlayerRuns);
        }

        // 다시 보는 장면의 사건은 그림에만 간다: 소리와 진동과 중계는 한 번만 울린다
        private void OnReplayEventRaised(SimEvent e)
        {
            _view.OnSimEvent(e);
        }

        private void OnMatchEnded()
        {
            MatchEnded?.Invoke();
        }

        private void OnSimEventRaised(SimEvent e)
        {
            _view.OnSimEvent(e);
            Shake(e);
            SimEventRaised?.Invoke(e);
        }

        private void Shake(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Hit:
                    bool isCharged = (e.Flags & SimEvent.FlagCharged) != 0;
                    _camera.AddShake(isCharged ? _feel.ShakeCharge : _feel.ShakeShove);

                    // 맞은 쪽으로 화면을 툭 민다: 세게 맞을수록 멀리
                    CatBody target = _director.World.GetCat(e.Target);
                    _camera.Push(new Vector2(target.Vx, target.Vy).normalized * (e.Value * _feel.ShakePushPerPower));
                    break;
                case SimEventType.Clash:
                case SimEventType.YarnHit:
                case SimEventType.VacuumBump:
                case SimEventType.SpringBump:
                    _camera.AddShake(_feel.ShakeShove);
                    break;
                case SimEventType.ArmorOn:
                    _camera.AddShake(_feel.ShakeGrit);
                    break;
                case SimEventType.WallBounce:
                case SimEventType.ArmorBounce:
                case SimEventType.BoxCollapse:
                case SimEventType.ItemBlocked:
                case SimEventType.VacuumCrash:
                case SimEventType.HazardBump:
                    _camera.AddShake(_feel.ShakeWall);
                    break;
            }
        }
    }
}
