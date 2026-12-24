using System;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 사건 장부 (M2 §3.5, 검토 4.2). 예측 세계는 같은 프레임들을 여러 번 다시 돌고, 다시 돌 때마다 같은 사건이 또 나오거나 한두 틱 옮겨 가거나 사라진다.
    /// 장부는 예측의 사건을 한 번만 내보내고 (느낌 흐름: 효과음, 진동, 효과), 확정 세계의 사건은 빠짐없이 한 번 내보낸다 (기록 흐름).
    /// 열쇠는 (종류, 누가, 누구에게) 이고 틱이나 프레임이 ±W 안이면 같은 사건이다. 프레임이 열쇠면 한 틱 옮겨 간 맞음이 두 번 난다.
    /// 확정 세계가 지나가도 확정되지 않은 사건은 물린다. 예측에 없던 확정 사건은 그때 낸다. 판정 (Finish, TimeUp, Decided) 은 확정된 것만 낸다.
    /// 그래서 느낌 흐름으로 낸 것의 모음 = 확정 사건 (빠짐없이 한 번) + 물린 것 이다.
    /// </summary>
    public sealed class EventLedger
    {
        private const int Capacity = 256;
        private const int AnyPass = -1;

        private readonly SimEvent[] _events = new SimEvent[Capacity];
        private readonly int[] _ticks = new int[Capacity];
        private readonly int[] _frames = new int[Capacity];
        private readonly int[] _passes = new int[Capacity];
        private readonly ISessionSink _sink;
        private readonly SessionStats _stats;
        private int _count;
        private int _pass;
        private int _window;

        public EventLedger(ISessionSink sink, SessionStats stats)
        {
            _sink = sink;
            _stats = stats ?? throw new ArgumentNullException(nameof(stats));
        }

        /// <summary>느꼈지만 아직 확정되지 않은 사건의 수.</summary>
        public int Pending => _count;

        /// <summary>턴을 시작한다. window 는 같은 사건으로 보는 틱·프레임의 폭 (창 W, 적어도 1).</summary>
        public void Begin(int window)
        {
            _count = 0;
            _pass = 0;
            _window = window < 1 ? 1 : window;
        }

        /// <summary>예측 세계를 확정 세계에서 다시 돌기 시작한다. 한 번 도는 동안 장부의 사건 하나는 한 번만 짝지어진다.</summary>
        public void BeginPass()
        {
            _pass++;
        }

        /// <summary>
        /// 예측 세계가 frame 을 걸으며 낸 사건. 확정 세계가 이미 지난 프레임 (frame &lt; confirmedFrames) 의 것은 버린다: 확정 쪽이 이미 냈다.
        /// </summary>
        public void Predicted(in SimEvent e, int tick, int frame, int confirmedFrames)
        {
            if (frame < confirmedFrames || IsVerdict(e.Type)) return;
            int at = Find(e, tick, frame, _pass);
            if (at >= 0)
            {
                // 다시 돈 뒤에도 있다 (옮겨 갔을 수 있다). 이미 냈으니 자리만 고친다.
                _ticks[at] = tick;
                _frames[at] = frame;
                _passes[at] = _pass;
                _stats.EventsMatched++;
                return;
            }

            Add(e, tick, frame, _pass);
            _stats.EventsFelt++;
            _sink?.OnFeltEvent(e, tick, frame);
        }

        /// <summary>
        /// 시뮬보다 먼저 보여 준 사건 (내 누름의 시동: 누른 프레임에 보기만). D 프레임 뒤의 진짜 사건이 이것과 짝지어져 두 번 나지 않는다.
        /// </summary>
        public void Preview(in SimEvent e, int tick, int frame)
        {
            Add(e, tick, frame, AnyPass);
            _stats.EventsFelt++;
            _sink?.OnFeltEvent(e, tick, frame);
        }

        /// <summary>확정 세계가 frame 을 걸으며 낸 사건. predictedFrames 는 예측 세계가 지난 프레임 수다 (통계: 예측이 지나고도 못 낸 사건인가).</summary>
        public void Confirmed(in SimEvent e, int tick, int frame, int predictedFrames)
        {
            _sink?.OnConfirmedEvent(e, tick, frame);
            if (IsVerdict(e.Type))
            {
                _stats.EventsFelt++;
                _sink?.OnFeltEvent(e, tick, frame);
                return;
            }

            int at = Find(e, tick, frame, AnyPass - 1);
            if (at >= 0)
            {
                Remove(at);
                return;
            }

            // 예측에 없던 일이다. 지금이라도 낸다.
            _stats.EventsFelt++;
            if (frame < predictedFrames) _stats.EventsLate++;
            _sink?.OnFeltEvent(e, tick, frame);
        }

        /// <summary>확정 세계가 여기까지 왔다. 더는 짝지어질 수 없는 사건 (틱도 프레임도 W 넘게 지났다) 을 물린다.</summary>
        public void Retire(int confirmedTick, int confirmedFrames)
        {
            for (int i = _count - 1; i >= 0; i--)
            {
                if (_ticks[i] + _window < confirmedTick && _frames[i] + _window < confirmedFrames) Retract(i);
            }
        }

        /// <summary>턴이 확정으로 끝났다. 남은 것은 모두 일어나지 않은 일이다.</summary>
        public void Flush()
        {
            for (int i = _count - 1; i >= 0; i--)
            {
                Retract(i);
            }
        }

        /// <summary>판정의 사건인가. 예측 세계가 먼저 끝났다고 해도 그림과 소리는 확정된 뒤에 난다.</summary>
        public static bool IsVerdict(SimEventType type)
        {
            return type == SimEventType.Finish || type == SimEventType.TimeUp || type == SimEventType.Decided;
        }

        // 같은 열쇠이고 틱이나 프레임이 창 안인 것 가운데 가장 가까운 것. skipPass 에서 이미 짝지어진 것은 뺀다.
        private int Find(in SimEvent e, int tick, int frame, int skipPass)
        {
            int best = -1;
            int bestGap = int.MaxValue;
            for (int i = 0; i < _count; i++)
            {
                if (_passes[i] == skipPass) continue;
                SimEvent other = _events[i];
                if (other.Type != e.Type || other.Actor != e.Actor || other.Target != e.Target) continue;
                int dt = Math.Abs(_ticks[i] - tick);
                int df = Math.Abs(_frames[i] - frame);
                if (dt > _window && df > _window) continue;
                int gap = dt < df ? dt : df;
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = i;
                }
            }

            return best;
        }

        private void Add(in SimEvent e, int tick, int frame, int pass)
        {
            // 넘치면 가장 오래된 것을 물린다 (한 창에 256 개가 넘는 사건은 없다)
            if (_count == Capacity) Retract(0);
            _events[_count] = e;
            _ticks[_count] = tick;
            _frames[_count] = frame;
            _passes[_count] = pass;
            _count++;
        }

        private void Retract(int at)
        {
            SimEvent e = _events[at];
            int tick = _ticks[at];
            int frame = _frames[at];
            Remove(at);
            _stats.EventsRetracted++;
            _sink?.OnRetractedEvent(e, tick, frame);
        }

        // 차례를 지킨다 (가장 오래된 것이 앞)
        private void Remove(int at)
        {
            _count--;
            for (int i = at; i < _count; i++)
            {
                _events[i] = _events[i + 1];
                _ticks[i] = _ticks[i + 1];
                _frames[i] = _frames[i + 1];
                _passes[i] = _passes[i + 1];
            }
        }
    }
}
