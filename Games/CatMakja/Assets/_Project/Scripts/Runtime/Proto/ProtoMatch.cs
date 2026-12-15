using System;
using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.View;

namespace CatGames.CatMakja.Proto
{
    /// <summary>
    /// 경기 하나를 돌린다: 입력 → 시뮬레이션 → 카메라와 그림과 HUD. ProtoMatch 씬(도형 그림, 재미 관문)과 Game 씬(진짜 그림)이 함께 쓴다.
    /// 무엇으로 그릴지는 씬이 꽂은 MatchView 가 정한다. 이름과 HUD 는 S3b 까지 임시다.
    /// 서비스를 모른다: Game 씬에서는 GameSession 이 아래의 이벤트를 듣고 EventBus 로 옮긴다.
    /// 키: WASD·화살표 이동, Space·J 밀치기(누르고 있으면 모아 치기), R 다시 하기, Tab 달리는 순서 바꾸기, 1·2·3 난이도.
    /// </summary>
    public sealed class ProtoMatch : MonoBehaviour
    {
        private const uint SeedStep = 7919u;

        [SerializeField] private SimTuningAsset _tuning;
        [SerializeField] private AiTuningAsset _ai;
        [SerializeField] private CourseAsset _course;
        [SerializeField] private FeelSettingsAsset _feel;
        [SerializeField] private PersonaAsset _player;
        [SerializeField] private PersonaAsset _partner;
        [SerializeField] private PersonaAsset _enemyRunner;
        [SerializeField] private PersonaAsset _enemyMate;
        [SerializeField] private AiLevelAsset[] _levels;
        [SerializeField] private int _startLevel = 1;
        [SerializeField] private uint _seed = 1u;
        [SerializeField] private MatchCamera _camera;
        [SerializeField] private MatchView _view;
        [SerializeField] private ProtoHud _hud;

        private PlayerControls _controls;
        private ProtoShapes _shapes;
        private SimConfig _config;
        private MatchDirector[] _directors;
        private MatchDirector _director;
        private bool _playerRunsFirst = true;
        private uint _nextSeed;
        private bool _built;

        /// <summary>새 경기가 시작했다 (첫 경기, 다시 하기, 난이도와 순서 바꾸기).</summary>
        public event Action MatchBegan;

        /// <summary>승패가 났다.</summary>
        public event Action MatchEnded;

        /// <summary>지금 도는 경기 (테스트와 캡처가 본다).</summary>
        public MatchDirector Director => _director;

        private void Awake()
        {
            _controls = new PlayerControls();
            _shapes = new ProtoShapes();
        }

        private void Start()
        {
            PersonaAsset[] personas = { _player, _partner, _enemyRunner, _enemyMate };
            _config = SimConfigFactory.Build(_tuning, _ai, _course, personas, _levels);

            // 난이도마다 경기 하나를 미리 만들어 둔다: 다시 하기가 할당 없이 Begin 만 부른다
            _directors = new MatchDirector[_config.Levels.Length];
            for (int i = 0; i < _directors.Length; i++)
            {
                var lineup = new MatchLineup(
                    _config.Personas[0], _config.Personas[1], _config.Personas[2], _config.Personas[3], _config.Levels[i]);
                _directors[i] = new MatchDirector(_config, lineup, _feel);
            }

            _nextSeed = _seed;
            Use(Mathf.Clamp(_startLevel, 0, _directors.Length - 1));
            _view.Build(_director, new MatchCast(_player.Look, _partner.Look, _enemyRunner.Look, _enemyMate.Look));
            _hud.Build(_director.World, _shapes);
            _camera.Init(_feel, _config.Course.Length);
            _built = true;
            Restart();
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
            _shapes.Dispose();
        }

        private void Update()
        {
            if (!_built) return;
            // 배속(timeScale)을 따른다: 테스트가 빨리 돌리고, 히트스톱은 MatchDirector 가 시뮬레이션 시계만 멈춘다
            float deltaTime = Time.deltaTime;

            int level = _controls.LevelPressedThisFrame;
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
            else if (_controls.RestartPressedThisFrame)
            {
                Restart();
            }

            Vector2 move = _controls.Move;
            var input = new SimInput { MoveX = move.x, MoveY = move.y, Shove = _controls.ShoveHeld, AimAssist = true };
            if (_controls.ShovePressedThisFrame) _director.QueuePress();
            Advance(deltaTime, input);
        }

        /// <summary>한 프레임을 나아가고 그린다. Update 가 부르는 것과 같은 길이고, 테스트와 캡처는 이 컴포넌트를 끄고 정해진 입력으로 직접 부른다. 할당이 없다.</summary>
        public void Advance(float deltaTime, SimInput input)
        {
            _director.Tick(deltaTime, input);
            _camera.Follow(_director.DrawY(_director.PlayerCat), _director.DrawY(World.RunnerIndex), _director.PlayerRuns, deltaTime);
            _view.Render(_director, deltaTime);
            _hud.Render(_director);
        }

        /// <summary>같은 줄세우기로 새 경기를 시작한다 (R 키와 같다).</summary>
        public void Restart()
        {
            _director.Begin(_nextSeed, _playerRunsFirst);
            _nextSeed += SeedStep;
            MatchBegan?.Invoke();
        }

        private void Use(int level)
        {
            if (_director != null) Unsubscribe(_director);
            _director = _directors[level];
            _director.SimEventRaised += OnSimEventRaised;
            _director.TurnStarted += OnTurnStarted;
            _director.MatchEnded += OnMatchEnded;
        }

        private void Unsubscribe(MatchDirector director)
        {
            director.SimEventRaised -= OnSimEventRaised;
            director.TurnStarted -= OnTurnStarted;
            director.MatchEnded -= OnMatchEnded;
        }

        private void OnTurnStarted()
        {
            if (!_built) return;
            World world = _director.World;
            _camera.Snap(world.GetCat(_director.PlayerCat).Y, world.Runner.Y, _director.PlayerRuns);
            _view.BeginTurn(_director);
        }

        private void OnMatchEnded()
        {
            MatchEnded?.Invoke();
        }

        private void OnSimEventRaised(SimEvent e)
        {
            _view.OnSimEvent(e);
            switch (e.Type)
            {
                case SimEventType.Hit:
                    _camera.AddShake((e.Flags & SimEvent.FlagCharged) != 0 ? _feel.ShakeCharge : _feel.ShakeShove);
                    break;
                case SimEventType.Clash:
                    _camera.AddShake(_feel.ShakeShove);
                    break;
                case SimEventType.WallBounce:
                case SimEventType.ArmorBounce:
                case SimEventType.BoxCollapse:
                    _camera.AddShake(_feel.ShakeWall);
                    break;
            }
        }
    }
}
