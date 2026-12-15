using System;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기 하나의 진행 (허브 §4.2, §14.1): 전반 → 교대 → 후반 → 결과, 시뮬레이션 시계, 히트스톱.
    /// 세계는 고정 1/60 s 로만 나아가고, 히트스톱은 그 시계를 멈출 뿐이라 기록을 바꾸지 않는다.
    /// 매 프레임 Tick 을 부른다. 틱 안에서는 할당하지 않는다.
    /// </summary>
    public sealed class MatchDirector
    {
        /// <summary>우리 편의 팀 번호. 뷰가 색과 모양을 가른다.</summary>
        public const int PlayerTeam = 0;

        private const int MaxStepsPerFrame = 4;
        private const int GhostStride = 6;
        private const int NoCat = -1;

        private readonly World _world;
        private readonly TeamBoard _board;
        private readonly FeelSettingsAsset _feel;
        private readonly MatchLineup _lineup;
        private readonly RunnerBrain _enemyRunner;
        private readonly BlockerBrain _enemyBlockerA;
        private readonly BlockerBrain _enemyBlockerB;
        private readonly BlockerBrain _partner;
        private readonly IBrain[] _brains = new IBrain[World.MaxCats];
        private readonly SimInput[] _inputs = new SimInput[World.MaxCats];
        private readonly CatSpec[] _blockerSpecs = new CatSpec[World.MaxBlockers];
        private readonly float[] _ghost;

        private MatchStage _stage;
        private int _half;
        private bool _playerRunsFirst;
        private uint _seed;
        private float _stageTime;
        private float _accumulator;
        private float _hitStop;
        private float _sinceHitStop;
        private bool _pressQueued;
        private int _ghostCount;
        private TurnRecord _first;
        private TurnRecord _second;
        private bool _playerWon;

        public MatchDirector(SimConfig config, MatchLineup lineup, FeelSettingsAsset feel)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            _lineup = lineup ?? throw new ArgumentNullException(nameof(lineup));
            _feel = feel != null ? feel : throw new ArgumentNullException(nameof(feel));
            _world = new World(config.Tuning, config.Course);
            _board = new TeamBoard(config.Ai);
            _enemyRunner = new RunnerBrain(config.Ai, new AiProfile(lineup.EnemyRunner, lineup.Level));
            _enemyBlockerA = new BlockerBrain(config.Ai, new AiProfile(lineup.EnemyRunner, lineup.Level), _board);
            _enemyBlockerB = new BlockerBrain(config.Ai, new AiProfile(lineup.EnemyMate, lineup.Level), _board);
            _partner = new BlockerBrain(config.Ai, new AiProfile(lineup.Partner, lineup.Level), _board);
            _ghost = new float[_world.LimitTicks / GhostStride + 2];
        }

        /// <summary>뷰와 HUD 가 듣는다. 시뮬레이션 틱마다 그 틱의 사건이 차례로 온다.</summary>
        public event Action<SimEvent> SimEventRaised;

        /// <summary>새 턴이 차려졌다 (전반과 후반의 시작).</summary>
        public event Action TurnStarted;

        /// <summary>승패가 났다. 부를 때 Stage 는 이미 Result 이고 PlayerWon 이 정해져 있다.</summary>
        public event Action MatchEnded;

        public World World => _world;
        public MatchStage Stage => _stage;

        /// <summary>0 = 전반, 1 = 후반.</summary>
        public int Half => _half;

        /// <summary>전반에 우리가 달렸는가.</summary>
        public bool PlayerRunsFirst => _playerRunsFirst;

        /// <summary>이번 턴에 우리가 달리는가.</summary>
        public bool PlayerRuns => (_half == 0) == _playerRunsFirst;

        /// <summary>세계 안에서 내 고양이의 번호.</summary>
        public int PlayerCat => PlayerRuns ? World.RunnerIndex : 1;

        /// <summary>함께 막는 짝꿍의 번호. 우리가 달릴 때는 −1 (짝꿍은 결승선에서 응원한다).</summary>
        public int PartnerCat => PlayerRuns ? NoCat : 2;

        /// <summary>짝꿍이 지키러 가는 자리 (표식).</summary>
        public float PartnerPostX => _partner.PostX;
        public float PartnerPostY => _partner.PostY;

        /// <summary>지금 구간에 들어선 뒤의 시간 (실시간 초).</summary>
        public float StageTime => _stageTime;

        public bool HitStopActive => _hitStop > 0f;
        public bool HasFirstRecord => _half > 0 || _stage == MatchStage.HalfEnd || _stage == MatchStage.Swap || _stage == MatchStage.Result;
        public TurnRecord FirstRecord => _first;
        public TurnRecord SecondRecord => _second;

        /// <summary>결과 구간에서만 뜻이 있다.</summary>
        public bool PlayerWon => _playerWon;

        /// <summary>후반에, 전반 기록이 같은 시각에 있던 자리 (0..1). 진행 막대의 유령 표식이다 (허브 §4.3).</summary>
        public float GhostProgress
        {
            get
            {
                if (_half == 0 || _ghostCount == 0) return 0f;
                int i = _world.ClockTicks / GhostStride;
                return _ghost[i < _ghostCount ? i : _ghostCount - 1];
            }
        }

        /// <summary>새 경기를 전반의 준비부터 시작한다.</summary>
        public void Begin(uint seed, bool playerRunsFirst)
        {
            _seed = seed;
            _playerRunsFirst = playerRunsFirst;
            _half = 0;
            _ghostCount = 0;
            _first = default;
            _second = default;
            _playerWon = false;
            BeginTurn();
        }

        /// <summary>이번 프레임에 밀치기 단추가 눌렸다. 프레임이 틱보다 짧아도 놓치지 않게 다음 틱까지 들고 있는다.</summary>
        public void QueuePress()
        {
            _pressQueued = true;
        }

        /// <summary>한 프레임. deltaTime 은 실시간, player 는 내 고양이의 입력이다.</summary>
        public void Tick(float deltaTime, SimInput player)
        {
            _stageTime += deltaTime;
            _sinceHitStop += deltaTime;
            switch (_stage)
            {
                case MatchStage.Prep:
                case MatchStage.Run:
                    TickWorld(deltaTime, player);
                    break;
                case MatchStage.HalfEnd:
                    if (_stageTime >= _feel.HalfEndSeconds) Enter(MatchStage.Swap);
                    break;
                case MatchStage.Swap:
                    if (_stageTime >= _feel.SwapSeconds)
                    {
                        _half = 1;
                        BeginTurn();
                    }

                    break;
            }
        }

        private void TickWorld(float deltaTime, SimInput player)
        {
            if (_hitStop > 0f)
            {
                _hitStop -= deltaTime;
                return;
            }

            _accumulator += deltaTime;
            int steps = 0;
            while (_accumulator >= SimTuning.Dt && steps < MaxStepsPerFrame)
            {
                _accumulator -= SimTuning.Dt;
                steps++;
                Step(player);
                if (_world.Phase == TurnPhase.Done)
                {
                    EndTurn();
                    return;
                }

                // 맞는 순간 판 전체가 멈춘다: 같은 프레임의 남은 틱은 히트스톱 뒤로 미룬다
                if (_hitStop > 0f) break;
            }

            // 프레임이 길게 끊겨도 밀린 시간을 한꺼번에 따라잡지 않는다
            if (_accumulator > SimTuning.Dt * MaxStepsPerFrame) _accumulator = 0f;
            _stage = _world.Phase == TurnPhase.Prep ? MatchStage.Prep : MatchStage.Run;
        }

        private void Step(SimInput player)
        {
            int cats = _world.CatCount;
            int me = PlayerCat;
            for (int i = 0; i < cats; i++)
            {
                _inputs[i] = i == me ? player : _brains[i].Think(_world);
            }

            if (_pressQueued)
            {
                SimInput input = _inputs[me];
                input.Shove = true;
                _inputs[me] = input;
                _pressQueued = false;
            }

            _world.Step(_inputs);
            if (_half == 0 && _world.Phase != TurnPhase.Prep)
            {
                int slot = _world.ClockTicks / GhostStride;
                if (slot < _ghost.Length)
                {
                    _ghost[slot] = _world.Progress;
                    if (slot >= _ghostCount) _ghostCount = slot + 1;
                }
            }

            SimEventBuffer events = _world.Events;
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                AddHitStop(e);
                SimEventRaised?.Invoke(e);
            }
        }

        private void AddHitStop(SimEvent e)
        {
            float seconds;
            if (e.Type == SimEventType.Hit)
            {
                if ((e.Flags & SimEvent.FlagCharged) != 0)
                {
                    SimTuning t = _world.Tuning;
                    float span = t.ChargePowerMax - t.ChargePowerMin;
                    float k = span > 0f ? (e.Value - t.ChargePowerMin) / span : 1f;
                    k = k < 0f ? 0f : (k > 1f ? 1f : k);
                    seconds = _feel.HitStopChargeMin + (_feel.HitStopChargeMax - _feel.HitStopChargeMin) * k;
                }
                else
                {
                    seconds = _feel.HitStopShove;
                }
            }
            else if (e.Type == SimEventType.Clash || e.Type == SimEventType.ArmorBounce)
            {
                seconds = _feel.HitStopShove;
            }
            else
            {
                return;
            }

            if (_sinceHitStop < _feel.HitStopRepeatWindow) seconds *= _feel.HitStopRepeatScale;
            if (seconds > _feel.HitStopCap) seconds = _feel.HitStopCap;
            if (seconds > _hitStop) _hitStop = seconds;
            _sinceHitStop = 0f;
        }

        private void BeginTurn()
        {
            bool playerRuns = PlayerRuns;
            CatSpec runner;
            if (playerRuns)
            {
                runner = _lineup.Player.Spec;
                _blockerSpecs[0] = _lineup.EnemyRunner.Spec;
                _blockerSpecs[1] = _lineup.EnemyMate.Spec;
                _brains[World.RunnerIndex] = null;
                _brains[1] = _enemyBlockerA;
                _brains[2] = _enemyBlockerB;
            }
            else
            {
                runner = _lineup.EnemyRunner.Spec;
                _blockerSpecs[0] = _lineup.Player.Spec;
                _blockerSpecs[1] = _lineup.Partner.Spec;
                _brains[World.RunnerIndex] = _enemyRunner;
                _brains[1] = null;
                _brains[2] = _partner;
            }

            _world.Begin(runner, _blockerSpecs, 2, playerRuns ? PlayerTeam : 1 - PlayerTeam);
            if (_half == 1) _world.SetChallenge(_first);
            _board.Reset();
            uint seed = SimRandom.Mix(_seed, (uint)_half + 1u);
            for (int i = 0; i < _world.CatCount; i++)
            {
                _board.SetHuman(i, !playerRuns && i == 1);
                _brains[i]?.Reset(_world, i, seed);
                _inputs[i] = default;
            }

            _accumulator = 0f;
            _hitStop = 0f;
            _sinceHitStop = _feel.HitStopRepeatWindow;
            _pressQueued = false;
            Enter(MatchStage.Prep);
            TurnStarted?.Invoke();
        }

        private void EndTurn()
        {
            if (_half == 0)
            {
                _first = _world.Record;
                Enter(MatchStage.HalfEnd);
                return;
            }

            _second = _world.Record;
            bool firstWins = MatchRules.FirstTeamWins(_first, _second, _playerRunsFirst);
            _playerWon = firstWins == _playerRunsFirst;
            Enter(MatchStage.Result);
            MatchEnded?.Invoke();
        }

        private void Enter(MatchStage stage)
        {
            _stage = stage;
            _stageTime = 0f;
        }
    }
}
