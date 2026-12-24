using System;
using System.Collections.Generic;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 어제의 나 (허브 §9.2): 기록한 입력을 자기 세션으로 다시 굴린다. 사람이 n 번째 톡을 치면 고스트의 n 번째 톡이 함께 출발하고, 느려진 시간도 함께 느리다.
    /// 사람의 판은 읽기만 한다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    public sealed class GhostPlay
    {
        private const float TickTime = (float)SimClock.Dt;

        private readonly IReadOnlyList<StrokeRecord> _records;
        private int _restarts;
        private float _intoTick;

        private GhostPlay(HoleSession session, IReadOnlyList<StrokeRecord> records, HolePlay play)
        {
            Session = session;
            Tuning = play.Field.Tuning;
            _records = records;
            _restarts = play.Restarts;
        }

        public HoleSession Session { get; }
        public ShotTuning Tuning { get; }

        /// <summary>앞 틱에서 지금 틱까지의 어디를 그릴까 (0–1).</summary>
        public float Blend => Session.IsRolling ? Math.Min(1f, _intoTick / TickTime) : 1f;

        /// <summary>보일 것이 있는가. 첫 톡 전에는 사람의 공과 겹쳐 있고, 넣은 뒤에는 컵 안이다.</summary>
        public bool IsOut => Session.Strokes > 0 && !Session.IsHoled;

        /// <summary>그 판을 따라갈 고스트를 만든다. 끝까지 미리 굴려 보고, 기록한 타수로 들어가지 않으면 null 이다 (규칙이 바뀐 기록).</summary>
        public static GhostPlay Create(HolePlay play, IReadOnlyList<StrokeRecord> records)
        {
            // 방과 길 표는 만든 뒤 바뀌지 않아 함께 쓴다. 바뀌는 것은 모두 세션 안에 있다.
            var session = new HoleSession(play.Field, play.Map);
            bool isSame = records.Count > 0 && HoleReplay.Run(session, records) && session.IsHoled && session.Strokes == records.Count;
            if (!isSame) return null;
            session.Restart();
            return new GhostPlay(session, records, play);
        }

        /// <summary>프레임마다 사람의 시간이 흐른 뒤에 부른다.</summary>
        public void Follow(HolePlay play)
        {
            if (play.Restarts != _restarts)
            {
                _restarts = play.Restarts;
                _intoTick = 0f;
                Session.Restart();
            }

            int strokes = Math.Min(play.Session.Strokes, _records.Count);
            while (Session.Strokes < strokes)
            {
                // 앞 톡이 아직 구르면 끝난 자리로 보낸다: 다음 톡은 거기서 나간다
                while (Session.IsRolling) Tick();
                if (!Session.Tap(_records[Session.Strokes].Shot)) return;
                _intoTick = 0f;
            }

            Flow(play.Elapsed);
        }

        private void Flow(float seconds)
        {
            while (Session.IsRolling)
            {
                float toTick = TickTime - _intoTick;
                if (seconds < toTick)
                {
                    _intoTick += seconds;
                    return;
                }

                seconds -= toTick;
                Tick();
            }
        }

        private void Tick()
        {
            _intoTick = 0f;
            HoleReplay.Feed(Session, _records[Session.Strokes - 1]);
            Session.Tick();
        }
    }
}
