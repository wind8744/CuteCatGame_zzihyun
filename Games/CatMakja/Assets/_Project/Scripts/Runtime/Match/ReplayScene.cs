using System;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 다시 보기 (허브 §12.3): 방금 끝난 턴을 같은 입력으로 다른 세계에서 다시 돌려, 가장 큰 장면만 절반 속도로 보인다.
    /// 장면 앞까지는 끝난 순간을 보는 동안 프레임마다 조금씩 돌려 둔다. 여기서 난 사건은 EventRaised 로만 나가므로
    /// 소리·중계·스티커·기록에는 닿지 않는다. 경기의 세계는 건드리지 않는다.
    /// </summary>
    public sealed class ReplayScene : IMatchScene
    {
        // 앞이 길어도 마지막 사건 뒤를 이만큼은 보인다 (화면의 시간에서 차지하는 몫)
        private const float TailShare = 1f / 3f;
        private const int MaxStepsPerFrame = 4;

        private readonly IMatchScene _live;
        private readonly ITurnReel _reel;
        private readonly FeelSettingsAsset _feel;
        private readonly DrawTrail _trail;
        private int _tick;
        private int _endTick;
        private int _momentTick;
        private float _accumulator;

        /// <summary>live 는 이 장면이 다시 보이는 경기다: 턴의 배역과 기록은 거기서 읽는다.</summary>
        internal ReplayScene(IMatchScene live, World world, TurnTape tape, FeelSettingsAsset feel)
            : this(live, new TapeReel(world, tape), feel)
        {
        }

        /// <summary>reel 이 그 턴을 되살린다. 세계는 턴마다 다른 것일 수 있다 (온라인): Arm 할 때의 것을 그린다.</summary>
        internal ReplayScene(IMatchScene live, ITurnReel reel, FeelSettingsAsset feel)
        {
            _live = live;
            _reel = reel;
            _feel = feel;
            _trail = new DrawTrail(reel.World);
        }

        /// <summary>다시 보는 장면의 사건. 그림만 듣는다.</summary>
        public event Action<SimEvent> EventRaised;

        public World World => _reel.World;
        public int Half => _live.Half;
        public bool PlayerRuns => _live.PlayerRuns;
        public int PlayerCat => _live.PlayerCat;
        public int FocusCat => _live.FocusCat;
        public int PlayerTeam => _live.PlayerTeam;

        /// <summary>짝꿍이 지키러 가던 자리는 두뇌의 것이라 남아 있지 않다: 표식을 그리지 않는다.</summary>
        public int PartnerCat => -1;
        public float PartnerPostX => 0f;
        public float PartnerPostY => 0f;
        public TurnRecord FirstRecord => _live.FirstRecord;
        public bool PlayerWon => _live.PlayerWon;

        /// <summary>다시 보는 세계가 그 턴의 끝까지 갔는가. 이미 확정된 턴이다.</summary>
        public bool IsTurnOver => _reel.World.Phase == TurnPhase.Done;
        public float StageTime => _live.StageTime;
        public float TimeScale => _feel.ReplaySpeed;
        public bool HitStopActive => false;
        public float DrawLag => (1f - Blend) * SimTuning.Dt;

        /// <summary>비출 고양이.</summary>
        public int Star { get; private set; }

        /// <summary>장면이 시작하는 틱까지 돌려 두었는가.</summary>
        public bool IsReady { get; private set; }

        /// <summary>다 보였는가.</summary>
        public bool IsDone => _tick >= _endTick;

        /// <summary>보려는 그 순간까지 남은 화면의 시간 (초). 지났으면 0 아래다. 소리가 사건을 듣는 대신 이것으로 제 한 방을 맞춘다.</summary>
        public float SecondsToMoment => (_momentTick - _tick) * SimTuning.Dt / _feel.ReplaySpeed;

        internal int StartTick { get; private set; }
        internal int EndTick => _endTick;

        /// <summary>적어 둔 턴의 길이 (테스트가 본다).</summary>
        internal int TapeTicks => _reel.Count;

        private float Blend => Math.Min(1f, _accumulator / SimTuning.Dt);

        public float DrawX(int cat)
        {
            return _trail.X(cat, Blend);
        }

        public float DrawY(int cat)
        {
            return _trail.Y(cat, Blend);
        }

        public bool IsDozing(int cat)
        {
            return _reel.IsDozing(_tick - 1, cat);
        }

        public bool IsGazing(int cat)
        {
            return _reel.IsGazing(_tick - 1, cat);
        }

        public bool IsStarting(int cat)
        {
            return false;
        }

        /// <summary>볼 장면을 정한다. 세계는 그 턴의 처음 모습으로 차려져 있어야 한다.</summary>
        internal void Arm(in Highlight highlight, int prepTicks)
        {
            int length = SimTuning.Ticks(_feel.ReplaySeconds * _feel.ReplaySpeed);
            int tail = (int)(length * TailShare);
            int start = Math.Max(highlight.FirstTick - SimTuning.Ticks(_feel.ReplayLeadSeconds), highlight.LastTick - (length - tail));
            start = Math.Max(prepTicks, Math.Min(start, _reel.Count - length));
            StartTick = start;
            _endTick = Math.Min(start + length, _reel.Count);
            _momentTick = highlight.LastTick;
            Star = highlight.Star;
            _tick = 0;
            _accumulator = 0f;
            IsReady = false;
            _trail.Bind(_reel.World);
            _trail.Keep();
        }

        /// <summary>장면 앞까지의 share(0..1) 만큼을 조용히 돌려 둔다. 1 이면 끝까지 돈다.</summary>
        internal void Prepare(float share)
        {
            RunTo(share >= 1f ? StartTick : (int)(StartTick * share));
            IsReady = _tick >= StartTick;
        }

        /// <summary>그 틱까지 사건을 알리지 않고 돌린다.</summary>
        internal void RunTo(int tick)
        {
            while (_tick < tick) Step();
        }

        /// <summary>한 프레임을 보인다. deltaTime 은 화면의 시간이다.</summary>
        internal void Advance(float deltaTime)
        {
            _accumulator += deltaTime * _feel.ReplaySpeed;
            for (int steps = 0; _accumulator >= SimTuning.Dt && steps < MaxStepsPerFrame && !IsDone; steps++)
            {
                _accumulator -= SimTuning.Dt;
                Step();
                SimEventBuffer events = _reel.World.Events;
                for (int i = 0; i < events.Count; i++) EventRaised?.Invoke(events[i]);
            }
        }

        private void Step()
        {
            _trail.Keep();
            _reel.Step(_tick);
            _trail.SkipJumps();
            _tick++;
        }
    }
}
