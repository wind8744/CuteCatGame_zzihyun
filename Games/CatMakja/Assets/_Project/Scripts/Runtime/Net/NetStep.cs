using System;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 넷 스텝 (M2 §3.4): TurnRunner 하나를 감싸 60 Hz 의 프레임으로 돌린다. 프레임은 늘 흐르고, 세계는 프레임 일정이 허락하는 프레임에만 한 틱 걷는다.
    /// 히트스톱은 멈춘 프레임 수, 슬로모션은 걷는 프레임 고르기다. 일정, 멈춘 프레임에 모은 누름, 자리마다의 대기 두뇌가 모두 상태 한 벌 (Visit) 에 있고
    /// 배치는 턴 내내 같다: 확정 세계를 복사해 다시 도는 일이 넘겨받는 프레임과 멈춘 프레임을 가로지른다.
    /// 사건은 걸은 프레임에만 있고 두뇌도 걸은 프레임에만 생각한다. 끝난 세계는 더 걷지 않는다. 엔진, 기기 설정, "나" 를 모른다.
    /// </summary>
    public sealed class NetStep : ISimState, INetSim
    {
        private const int Percent = 100;
        private const uint TakeOverStream = 0x7A6Bu;
        private const uint PrintStart = 2166136261u;
        private const uint PrintPrime = 16777619u;

        private readonly TurnRunner _runner;
        private readonly World _world;
        private readonly FeelTuning _feel;
        private readonly StateBuffer _scratch = new StateBuffer();
        private readonly SimInput[] _hands = new SimInput[World.MaxCats];
        private readonly int _repeatFrames;
        private readonly int _slowFrames;
        private readonly int _restFrames;
        private readonly int _slowPercent;
        private readonly uint _feelPrint;

        // 차림 (Begin 이 정한다)
        private uint _seed;

        // 프레임 일정 (상태)
        private readonly bool[] _heldShove = new bool[World.MaxCats];
        private readonly bool[] _heldItem = new bool[World.MaxCats];

        // 앞 프레임에 밀치기를 쥐고 있었는가: 멈춘 프레임에서 "막 눌렀다" 와 "쥐고 있다" 를 가른다
        private readonly bool[] _lastShove = new bool[World.MaxCats];
        private int _frame;
        private int _stopLeft;
        private int _sinceStop;
        private int _slowLeft;
        private int _slowRest;
        private int _slowUsed;
        private int _slowSum;
        private float _lastY;
        private bool _isRising;

        // 마지막 Advance 의 결과 (사건처럼 상태가 아니다)
        private bool _walked;

        /// <summary>runner 는 Setup 과 SeatHuman 을 마친 것이다. feel 의 값은 여기서 프레임으로 바뀐다.</summary>
        public NetStep(TurnRunner runner, FeelTuning feel)
        {
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
            _feel = feel ?? throw new ArgumentNullException(nameof(feel));
            _world = runner.World;
            _repeatFrames = SimTuning.Ticks(feel.HitStopRepeatWindow);
            _slowFrames = feel.SlowSeconds > 0f ? SimTuning.Ticks(feel.SlowSeconds) : 0;
            _restFrames = feel.SlowRestSeconds > 0f ? SimTuning.Ticks(feel.SlowRestSeconds) : 0;
            _slowPercent = (int)(feel.SlowScale * Percent + 0.5f);
            _feelPrint = Print(feel);
        }

        public TurnRunner Runner => _runner;
        public World World => _world;
        public int Frame => _frame;
        public bool IsDone => _world.Phase == TurnPhase.Done;
        public bool Walked => _walked;
        public int Tick => _world.Tick;
        public int EventCount => _walked ? _world.Events.Count : 0;
        public TurnRecord Record => _world.Record;

        /// <summary>판이 멈춰 있는가 (히트스톱).</summary>
        public bool IsStopped => _stopLeft > 0;

        /// <summary>결정 장면의 슬로모션 중인가.</summary>
        public bool IsSlow => _slowLeft > 0;

        /// <summary>이 턴에 건 슬로모션의 수.</summary>
        public int SlowUsed => _slowUsed;

        /// <summary>
        /// 슬로모션 중에 다음 걸음까지 모인 몫과 프레임마다 모이는 몫 (백분율: 100 이 차면 한 틱 걷는다). 화면이 걸음 사이를 이어 그릴 때 읽는다.
        /// </summary>
        public int SlowSum => _slowSum;
        public int SlowPercent => _slowPercent;

        /// <summary>턴을 차린다 (프레임 0). challenge 가 있으면 후반이다.</summary>
        public void Begin(uint seed, TurnRecord? challenge)
        {
            _seed = seed;
            _runner.Begin(seed, challenge);
            _frame = 0;
            _stopLeft = 0;

            // 턴의 첫 멈춤은 되풀이가 아니다 (오프라인의 _sinceHitStop 과 같은 뜻)
            _sinceStop = _repeatFrames;
            _slowLeft = 0;
            _slowRest = 0;
            _slowUsed = 0;
            _slowSum = 0;
            _lastY = float.MaxValue;
            _isRising = false;
            _walked = false;
            Array.Clear(_heldShove, 0, _heldShove.Length);
            Array.Clear(_heldItem, 0, _heldItem.Length);
            Array.Clear(_lastShove, 0, _lastShove.Length);
        }

        public SimEvent GetEvent(int index)
        {
            if (index < 0 || index >= EventCount) throw new ArgumentOutOfRangeException(nameof(index));
            return _world.Events[index];
        }

        /// <summary>
        /// 상태 한 벌: TurnRunner (세계, 칠판, 모든 자리의 두뇌), 프레임 일정, 모은 누름. 느낌 값과 턴 씨앗은 차림이라 견주기만 한다
        /// (느낌 값만 다른 빌드는 프레임 0 해시에서 걸린다).
        /// </summary>
        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            // 차림을 먼저 견준다: 다른 턴이나 다른 느낌 값의 상태는 아무것도 읽어 들이기 전에 걸린다
            v.Check(_feelPrint);
            v.Check(_seed);
            _runner.Visit(ref v);
            _frame = v.Int(_frame);
            _stopLeft = v.Int(_stopLeft);
            _sinceStop = v.Int(_sinceStop);
            _slowLeft = v.Int(_slowLeft);
            _slowRest = v.Int(_slowRest);
            _slowUsed = v.Int(_slowUsed);
            _slowSum = v.Int(_slowSum);
            _lastY = v.Float(_lastY);
            _isRising = v.Bool(_isRising);
            for (int i = 0; i < World.MaxCats; i++)
            {
                _heldShove[i] = v.Bool(_heldShove[i]);
                _heldItem[i] = v.Bool(_heldItem[i]);
                _lastShove[i] = v.Bool(_lastShove[i]);
            }
        }

        public void Advance(PackedInput[] inputs, int handMask, int takeOverMask)
        {
            _walked = false;
            int cats = _world.CatCount;
            if (takeOverMask != 0) TakeOver(takeOverMask, cats);
            _frame++;

            // 끝난 세계는 더 걷지 않는다. 프레임 번호만 간다 (예측 세계가 잘못 끝냈으면 다시 돌 때 고쳐진다).
            if (_world.Phase == TurnPhase.Done) return;
            if (_sinceStop < _repeatFrames) _sinceStop++;
            if (_stopLeft > 0)
            {
                // 히트스톱 중에는 슬로모션의 시계가 가지 않는다 (오프라인과 같다)
                _stopLeft--;
                Hold(inputs, handMask, cats);
                return;
            }

            if (_slowLeft > 0)
            {
                _slowLeft--;
                _slowSum += _slowPercent;
                if (_slowSum < Percent)
                {
                    Hold(inputs, handMask, cats);
                    return;
                }

                _slowSum -= Percent;
            }
            else if (_slowRest > 0)
            {
                _slowRest--;
            }

            for (int i = 0; i < cats; i++)
            {
                if ((handMask & (1 << i)) == 0) continue;
                SimInput input = inputs[i].Unpack();

                // 멈춘 프레임의 누름은 이 걸음에 든다. 스틱과 쥠은 이 프레임의 값이다.
                _lastShove[i] = input.Shove;
                if (_heldShove[i]) input.Shove = true;
                if (_heldItem[i]) input.ItemPress = true;
                _heldShove[i] = false;
                _heldItem[i] = false;
                _hands[i] = input;
            }

            _runner.Step(_hands, handMask);
            _walked = true;
            Schedule();
        }

        public void CopyFrom(INetSim source)
        {
            if (!(source is NetStep other)) throw new ArgumentException("넷 스텝끼리만 옮긴다", nameof(source));
            SimState.Copy(other, this, _scratch);
            _walked = false;
        }

        public uint Hash()
        {
            return SimState.Hash(this);
        }

        // 이 프레임부터 두뇌가 맡는다. 준비는 (턴 씨앗, 프레임, 자리) 와 지금의 세계만으로 정해진다: 어느 기기에서나, 다시 돌 때도 같다.
        private void TakeOver(int mask, int cats)
        {
            for (int i = 0; i < cats; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                uint seed = SimRandom.Mix(SimRandom.Mix(_seed, (uint)_frame), TakeOverStream + (uint)i);
                _runner.TakeOver(i, seed);
                _heldShove[i] = false;
                _heldItem[i] = false;
                _lastShove[i] = false;
            }
        }

        // 멈춘 프레임: 누른 순간만 모은다. 쥐고 있던 밀치기를 멈춘 사이에 뗐으면 다음 걸음에서는 뗀 것이다
        // (오프라인의 감독도 누른 순간만 줄 세운다: MatchDirector.QueuePress).
        private void Hold(PackedInput[] inputs, int handMask, int cats)
        {
            for (int i = 0; i < cats; i++)
            {
                if ((handMask & (1 << i)) == 0) continue;
                bool isShoving = inputs[i].Shove;
                if (isShoving && !_lastShove[i]) _heldShove[i] = true;
                _lastShove[i] = isShoving;
                if (inputs[i].ItemPress) _heldItem[i] = true;
            }
        }

        // 방금 걸은 틱의 사건으로 다음 프레임들의 일정을 정한다
        private void Schedule()
        {
            SimEventBuffer events = _world.Events;
            for (int i = 0; i < events.Count; i++)
            {
                if (!FeelRules.TryHitStop(events[i], _world.Tuning, _feel, _sinceStop < _repeatFrames, out float seconds)) continue;
                int frames = seconds > 0f ? SimTuning.Ticks(seconds) : 0;
                if (frames > _stopLeft) _stopLeft = frames;
                _sinceStop = 0;
            }

            _isRising = _world.Runner.Y > _lastY;
            _lastY = _world.Runner.Y;
            if (_slowLeft > 0 || _slowRest > 0 || _slowUsed >= _feel.SlowPerTurn || _world.Phase != TurnPhase.Run) return;
            if (!FeelRules.IsDecisive(_world, _feel, FeelRules.SecondsLeft(_world), _isRising)) return;
            _slowLeft = _slowFrames;
            _slowRest = _restFrames;
            _slowSum = 0;
            _slowUsed++;
        }

        private static uint Print(FeelTuning f)
        {
            uint h = PrintStart;
            h = Fold(h, f.HitStopShove);
            h = Fold(h, f.HitStopChargeMin);
            h = Fold(h, f.HitStopChargeMax);
            h = Fold(h, f.HitStopCap);
            h = Fold(h, f.HitStopRepeatWindow);
            h = Fold(h, f.HitStopRepeatScale);
            h = Fold(h, f.SlowScale);
            h = Fold(h, f.SlowSeconds);
            h = (h ^ (uint)f.SlowPerTurn) * PrintPrime;
            h = Fold(h, f.SlowRestSeconds);
            h = Fold(h, f.SlowFinishRange);
            h = Fold(h, f.SlowClockSeconds);
            h = Fold(h, f.SlowRivalRange);
            return Fold(h, f.SlowBlockRange);
        }

        private static uint Fold(uint h, float value)
        {
            return (h ^ (uint)BitConverter.SingleToInt32Bits(value)) * PrintPrime;
        }
    }
}
