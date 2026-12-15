using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기 하나의 진행 (허브 §4.2, §14.1): 전반 → 교대 → 후반 → 결과, 시뮬레이션 시계, 히트스톱.
    /// isStaged 이면 사이에 대진 카드, 카메라 훑기, 끝난 순간을 넣는다 (Game 씬). 넣어도 시뮬레이션은 같다.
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

        // 한 틱에 이보다 멀리 간 것은 걸은 것이 아니라 옮겨진 것이다 (집사의 손). 사이를 잇지 않고 바로 그 자리에 그린다.
        private const float JumpDistance = 1f;

        private readonly World _world;
        private readonly MutatorData _mutator;
        private readonly StickerWatch _stickers = new StickerWatch();
        private readonly TeamBoard _board;
        private readonly FeelSettingsAsset _feel;
        private readonly MatchLineup _lineup;
        private readonly bool _isStaged;
        private readonly RunnerBrain _enemyRunner;
        private readonly BlockerBrain _enemyBlockerA;
        private readonly BlockerBrain _enemyBlockerB;
        private readonly BlockerBrain _partner;
        private readonly IdleBrain _idle = new IdleBrain();
        private readonly IBrain[] _brains = new IBrain[World.MaxCats];
        private readonly SimInput[] _inputs = new SimInput[World.MaxCats];
        private readonly CatSpec[] _blockerSpecs = new CatSpec[World.MaxBlockers];
        private readonly float[] _ghost;
        private readonly float[] _fromX = new float[World.MaxCats];
        private readonly float[] _fromY = new float[World.MaxCats];

        private MatchStage _stage;
        private int _half;
        private bool _playerRunsFirst;
        private uint _seed;
        private float _stageTime;
        private float _accumulator;
        private float _hitStop;
        private float _sinceHitStop;
        private bool _pressQueued;
        private float _itemQueuedLeft;
        private ItemKind _playerItem;
        private int _ghostCount;
        private TurnRecord _first;
        private TurnRecord _second;
        private bool _playerWon;
        private bool _isPractice;
        private PracticeSetup _practice;

        public MatchDirector(SimConfig config, MatchLineup lineup, FeelSettingsAsset feel, bool isStaged = false)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            _lineup = lineup ?? throw new ArgumentNullException(nameof(lineup));
            _feel = feel != null ? feel : throw new ArgumentNullException(nameof(feel));
            _isStaged = isStaged;
            _playerItem = lineup.PlayerItem;
            _mutator = config.Mutator;
            _world = new World(config.Tuning, config.Course, config.Items, config.Hazards);
            _board = new TeamBoard(config.Ai);
            _enemyRunner = new RunnerBrain(config.Ai, new AiProfile(lineup.EnemyRunner, lineup.Level));
            _enemyBlockerA = new BlockerBrain(config.Ai, new AiProfile(lineup.EnemyRunner, lineup.Level), _board);
            _enemyBlockerB = new BlockerBrain(config.Ai, new AiProfile(lineup.EnemyMate, lineup.Level), _board);
            _partner = new BlockerBrain(config.Ai, new AiProfile(lineup.Partner, lineup.PartnerLevel), _board);
            _ghost = new float[_world.LimitTicks / GhostStride + 2];
        }

        /// <summary>뷰와 HUD 가 듣는다. 시뮬레이션 틱마다 그 틱의 사건이 차례로 온다.</summary>
        public event Action<SimEvent> SimEventRaised;

        /// <summary>새 턴이 차려졌다 (전반과 후반의 시작).</summary>
        public event Action TurnStarted;

        /// <summary>구간이 바뀌었다. 부를 때 Stage 는 이미 새 구간이다.</summary>
        public event Action StageChanged;

        /// <summary>승패가 났다. 부를 때 Stage 는 이미 Result 이고 PlayerWon 이 정해져 있다.</summary>
        public event Action MatchEnded;

        public World World => _world;
        public MatchStage Stage => _stage;

        /// <summary>지금 구간을 눌러 넘길 수 있는가 (카드는 조금 본 뒤에, 카메라 훑기는 언제나).</summary>
        public bool CanSkip
        {
            get
            {
                switch (_stage)
                {
                    case MatchStage.Lineup:
                    case MatchStage.Swap:
                        return _stageTime >= _feel.CardSkipAfter;
                    case MatchStage.Sweep:
                        return true;
                    default:
                        return false;
                }
            }
        }

        /// <summary>소품을 가져온 경기인가.</summary>
        public bool HasItems => _lineup.BringsItems;

        /// <summary>내가 고른 소품. 다시 하기에도 남는다.</summary>
        public ItemKind PlayerItem => _lineup.BringsItems ? _playerItem : ItemKind.None;

        /// <summary>지금 소품을 바꿔 고를 수 있는가 (대진 카드가 떠 있는 동안).</summary>
        public bool CanChooseItem => _lineup.BringsItems && _stage == MatchStage.Lineup;

        /// <summary>0 = 전반, 1 = 후반.</summary>
        public int Half => _half;

        /// <summary>전반에 우리가 달렸는가.</summary>
        public bool PlayerRunsFirst => _playerRunsFirst;

        /// <summary>이번 턴에 우리가 달리는가.</summary>
        public bool PlayerRuns => (_half == 0) == _playerRunsFirst;

        /// <summary>세계 안에서 내 고양이의 번호.</summary>
        public int PlayerCat => PlayerRuns ? World.RunnerIndex : 1;

        /// <summary>함께 막는 짝꿍의 번호. 우리가 달릴 때와 혼자 막는 연습에서는 −1 이다 (짝꿍은 결승선에서 응원한다).</summary>
        public int PartnerCat => PlayerRuns || _isPractice ? NoCat : 2;

        /// <summary>짝꿍이 지키러 가는 자리 (표식).</summary>
        public float PartnerPostX => _partner.PostX;
        public float PartnerPostY => _partner.PostY;

        /// <summary>그 고양이가 지키던 자리에서 졸고 있는가 (순한 맛의 두뇌만).</summary>
        public bool IsDozing(int cat)
        {
            if (_isPractice) return _practice.IsOtherAsleep && cat != PlayerCat;
            return _brains[cat] is BlockerBrain brain && brain.Dozing;
        }

        /// <summary>그 고양이가 생선 좌판 앞에서 한눈을 파는가.</summary>
        public bool IsGazing(int cat)
        {
            return _brains[cat] is BrainBase brain && brain.Gazing;
        }

        /// <summary>지금 구간에 들어선 뒤의 시간 (실시간 초).</summary>
        public float StageTime => _stageTime;

        /// <summary>시뮬레이션이 선 구간(카드, 훑기)이 저절로 넘어가기까지 남은 몫 (0..1).</summary>
        public float CardLeft => _stage == MatchStage.Lineup || _stage == MatchStage.Swap ? Math.Max(0f, 1f - _stageTime / StageSeconds()) : 0f;

        public bool HitStopActive => _hitStop > 0f;
        public bool HasFirstRecord => _half > 0 || _stage == MatchStage.HalfEnd || _stage == MatchStage.Swap || _stage == MatchStage.Result;
        public TurnRecord FirstRecord => _first;
        public TurnRecord SecondRecord => _second;

        /// <summary>우리가 달린 기록과 상대가 달린 기록. 후반이 끝난 뒤에만 뜻이 있다.</summary>
        public TurnRecord PlayerRecord => _playerRunsFirst ? _first : _second;
        public TurnRecord EnemyRecord => _playerRunsFirst ? _second : _first;

        /// <summary>이 경기에서 얻은 솜씨와 사고 스티커.</summary>
        public StickerSet Stickers => _stickers.Earned;

        /// <summary>후반이 끝난 뒤(MatchEnd, Result)에만 뜻이 있다.</summary>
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

        /// <summary>
        /// 그릴 자리가 마지막 틱보다 얼마나 뒤인가 (초, 0..1/60). 화면 프레임은 고정 틱과 어긋나므로 뷰는 앞 틱과 마지막 틱 사이를 그린다.
        /// </summary>
        public float DrawLag => (1f - Blend) * SimTuning.Dt;

        private float Blend
        {
            get
            {
                if (_stage != MatchStage.Prep && _stage != MatchStage.Run) return 1f;
                float k = _accumulator / SimTuning.Dt;
                return k < 0f ? 0f : (k > 1f ? 1f : k);
            }
        }

        /// <summary>그 고양이를 그릴 x (앞 틱과 마지막 틱 사이). 규칙은 이 값을 보지 않는다.</summary>
        public float DrawX(int cat)
        {
            return _fromX[cat] + (_world.GetCat(cat).X - _fromX[cat]) * Blend;
        }

        /// <summary>그 고양이를 그릴 y (앞 틱과 마지막 틱 사이).</summary>
        public float DrawY(int cat)
        {
            return _fromY[cat] + (_world.GetCat(cat).Y - _fromY[cat]) * Blend;
        }

        /// <summary>새 경기를 시작한다. showLineup 은 대진 카드부터 볼지다 (같은 상대와 다시 할 때는 건너뛴다).</summary>
        public void Begin(uint seed, bool playerRunsFirst, bool showLineup = true)
        {
            _seed = seed;
            _isPractice = false;
            _stickers.BeginMatch();
            _playerRunsFirst = playerRunsFirst;
            _half = 0;
            _ghostCount = 0;
            _first = default;
            _second = default;
            _playerWon = false;
            BeginTurn(_isStaged ? (showLineup ? MatchStage.Lineup : MatchStage.Sweep) : MatchStage.Prep);
        }

        /// <summary>연습 장면 하나를 차리고 바로 시작한다 (허브 §11.1). 끝나는 조건은 부르는 쪽(PracticeSession)이 본다.</summary>
        public void BeginPractice(in PracticeSetup setup)
        {
            _seed = setup.Seed;
            _isPractice = true;
            _practice = setup;
            _playerRunsFirst = setup.PlayerRuns;
            _half = 0;
            _ghostCount = 0;
            _first = default;
            _second = default;
            _playerWon = false;
            BeginTurn(MatchStage.Run);
        }

        /// <summary>이번 프레임에 밀치기 단추가 눌렸다. 이 프레임의 Tick 이 밀린 시간이 모자라도 한 틱을 돌아 바로 시동을 건다 (히트스톱 중이면 풀리는 대로).</summary>
        public void QueuePress()
        {
            if (_stage == MatchStage.Prep || _stage == MatchStage.Run) _pressQueued = true;
        }

        /// <summary>소품 단추가 눌렸다. 구르거나 날고 있으면 조금 기다렸다가 쓴다.</summary>
        public void QueueItem()
        {
            if (_stage == MatchStage.Run) _itemQueuedLeft = _feel.ItemPressBuffer;
        }

        /// <summary>이 경기에 가져갈 소품을 고른다. 대진 카드에서만 듣고, 고를 때마다 카드의 시간을 다시 잰다.</summary>
        public void ChooseItem(ItemKind kind)
        {
            if (!CanChooseItem || kind == ItemKind.None) return;
            _playerItem = kind;
            Give(PlayerCat, kind);
            _stageTime = Math.Min(_stageTime, _feel.CardSkipAfter);
        }

        /// <summary>카드나 카메라 훑기를 넘긴다. 넘길 수 없는 때면 아무 일도 없다.</summary>
        public void Skip()
        {
            if (CanSkip) LeaveStage();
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
                case MatchStage.Result:
                    break;
                default:
                    if (_stageTime >= StageSeconds()) LeaveStage();
                    break;
            }
        }

        // 시뮬레이션이 서 있는 구간의 길이
        private float StageSeconds()
        {
            switch (_stage)
            {
                case MatchStage.Lineup:
                    return _lineup.BringsItems ? _feel.ItemLineupSeconds : _feel.LineupSeconds;
                case MatchStage.Sweep:
                    return _feel.SweepSeconds;
                case MatchStage.HalfEnd:
                    return _feel.HalfEndSeconds;
                case MatchStage.Swap:
                    return _feel.SwapSeconds;
                default:
                    return _feel.MatchEndSeconds;
            }
        }

        private void LeaveStage()
        {
            switch (_stage)
            {
                case MatchStage.Lineup:
                    Enter(MatchStage.Sweep);
                    break;
                case MatchStage.Sweep:
                    Enter(MatchStage.Prep);
                    break;
                case MatchStage.HalfEnd:
                    Enter(MatchStage.Swap);
                    break;
                case MatchStage.Swap:
                    _half = 1;
                    BeginTurn(_isStaged ? MatchStage.Sweep : MatchStage.Prep);
                    break;
                case MatchStage.MatchEnd:
                    Enter(MatchStage.Result);
                    MatchEnded?.Invoke();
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
            _itemQueuedLeft -= deltaTime;
            int steps = 0;

            // 누른 프레임에는 다음 틱을 당겨 돈다. 당겨 쓴 시간은 빚(음수)으로 남아 다음 프레임들이 갚으므로 시계는 빨라지지 않는다.
            bool isEarly = _pressQueued && _accumulator < SimTuning.Dt;
            while ((_accumulator >= SimTuning.Dt || (isEarly && steps == 0)) && steps < MaxStepsPerFrame)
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
            if (_stage == MatchStage.Prep && _world.Phase != TurnPhase.Prep) Enter(MatchStage.Run);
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

            if (_itemQueuedLeft > 0f)
            {
                SimInput input = _inputs[me];
                input.Item = true;
                _inputs[me] = input;
            }

            KeepDrawOrigin();
            _world.Step(_inputs);
            if (!_isPractice) _stickers.Observe(_world);
            SkipJumps();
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
                if (e.Type == SimEventType.ItemUsed && e.Actor == me) _itemQueuedLeft = 0f;
                AddHitStop(e);
                SimEventRaised?.Invoke(e);
            }
        }

        private void KeepDrawOrigin()
        {
            for (int i = 0; i < _world.CatCount; i++)
            {
                CatBody cat = _world.GetCat(i);
                _fromX[i] = cat.X;
                _fromY[i] = cat.Y;
            }
        }

        private void SkipJumps()
        {
            for (int i = 0; i < _world.CatCount; i++)
            {
                CatBody cat = _world.GetCat(i);
                float dx = cat.X - _fromX[i];
                float dy = cat.Y - _fromY[i];
                if (dx * dx + dy * dy <= JumpDistance * JumpDistance) continue;
                _fromX[i] = cat.X;
                _fromY[i] = cat.Y;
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
            else if (IsShock(e.Type))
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

        // 모아 치기가 아니어도 판이 한 번 움찔하는 부딪침
        private static bool IsShock(SimEventType type)
        {
            switch (type)
            {
                case SimEventType.Clash:
                case SimEventType.ArmorBounce:
                case SimEventType.YarnHit:
                case SimEventType.YarnReturned:
                case SimEventType.ItemBlocked:
                case SimEventType.SpringBump:
                case SimEventType.CucumberScare:
                case SimEventType.VacuumBump:
                case SimEventType.VacuumCrash:
                case SimEventType.HazardBump:
                    return true;
                default:
                    return false;
            }
        }

        private void GiveItems(bool playerRuns)
        {
            if (!_lineup.BringsItems) return;
            Give(PlayerCat, _playerItem);
            if (playerRuns)
            {
                GiveEnemy(1, _lineup.EnemyRunner.Item);
                GiveEnemy(2, _lineup.EnemyMate.Item);
            }
            else
            {
                GiveEnemy(World.RunnerIndex, _lineup.EnemyRunner.Item);
                Give(2, _lineup.Partner.Item);
            }
        }

        private void GiveEnemy(int cat, ItemKind kind)
        {
            if (!_lineup.EnemiesBringItems) return;
            if (_lineup.EnemyItemUses > 0) _world.GiveItem(cat, kind, _lineup.EnemyItemUses);
            else Give(cat, kind);
        }

        private void Give(int cat, ItemKind kind)
        {
            _world.GiveItem(cat, kind, _world.Items.UsesOf(kind));
        }

        private void BeginTurn(MatchStage stage)
        {
            bool playerRuns = PlayerRuns;
            if (_isPractice)
            {
                ArrangePractice();
            }
            else
            {
                ArrangeMatch(playerRuns);
            }

            KeepDrawOrigin();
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
            _itemQueuedLeft = 0f;
            TurnStarted?.Invoke();
            Enter(stage);
        }

        private void ArrangePractice()
        {
            CatSpec player = _lineup.Player.Spec;
            bool runs = _practice.PlayerRuns;
            _blockerSpecs[0] = runs ? _practice.Other : player;
            _world.Begin(runs ? player : _practice.Other, _blockerSpecs, _practice.Other != null ? 1 : 0, runs ? PlayerTeam : 1 - PlayerTeam);
            _world.StartPractice(!runs);
            _world.Place(PlayerCat, _practice.PlayerX, _practice.PlayerY);
            if (_practice.Other != null) _world.Place(1 - PlayerCat, _practice.OtherX, _practice.OtherY);
            _brains[World.RunnerIndex] = runs ? null : _enemyRunner;
            _brains[1] = runs ? _idle : null;
        }

        private void ArrangeMatch(bool playerRuns)
        {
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
            if (_mutator != null) _world.SetMutator(_mutator);
            if (_half == 1) _world.SetChallenge(_first);
            GiveItems(playerRuns);
            _stickers.BeginTurn(_world, playerRuns);
        }

        private void EndTurn()
        {
            // 연습 장면은 지켜보는 쪽이 다음 것을 차린다
            if (_isPractice) return;
            if (_half == 0)
            {
                _first = _world.Record;
                Enter(MatchStage.HalfEnd);
                return;
            }

            _second = _world.Record;
            bool firstWins = MatchRules.FirstTeamWins(_first, _second, _playerRunsFirst);
            _playerWon = firstWins == _playerRunsFirst;
            _stickers.EndMatch(PlayerRecord, EnemyRecord, _playerRunsFirst, _playerWon, _world.Course.Length);
            if (_isStaged)
            {
                Enter(MatchStage.MatchEnd);
                return;
            }

            Enter(MatchStage.Result);
            MatchEnded?.Invoke();
        }

        private void Enter(MatchStage stage)
        {
            _stage = stage;
            _stageTime = 0f;
            StageChanged?.Invoke();
        }
    }
}
