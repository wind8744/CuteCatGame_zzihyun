using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 덮칠 때의 화살이 놓일 자리 (허브 §6.4): 공에서 맞는 자리까지의 점, 맞는 자리에서 나가는 화살, 그 뒤로 옅어지는 점, 넘는 것이 있을 때만 내려앉을 자리.
    /// 전부 시뮬레이션의 길 위에 있고 3 u 나 처음 부딪치는 데를 넘지 않는다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    internal sealed class ArrowMarks
    {
        public const int MostLeads = 8;
        public const int MostTails = 3;

        /// <summary>맞는 자리부터 보이는 길이.</summary>
        public const float Length = 3f;

        /// <summary>화살촉의 길이.</summary>
        public const float HeadLength = 0.47f;

        // 내려앉을 자리의 고리와 화살촉이 떨어질 거리
        private const float LandingRoom = 0.34f;
        private const float Rounding = 0.001f;

        // 고리와 발바닥에 가리지 않는 데부터 찍는다
        private const float LeadGap = 0.24f;
        private const float LeadFromContact = 0.32f;
        private const float LeadFromBall = 0.44f;
        private const float TailGap = 0.3f;
        private const float LeastArrow = 1.2f;

        private readonly Field _field;
        private readonly Vector2[] _leads = new Vector2[MostLeads];
        private readonly Vector2[] _tails = new Vector2[MostTails];

        public ArrowMarks(Field field)
        {
            _field = field;
        }

        /// <summary>발이 공에 닿는 자리. 화살은 여기서 나간다.</summary>
        public Vector2 Contact { get; private set; }

        /// <summary>화살촉의 끝.</summary>
        public Vector2 Tip { get; private set; }

        public int LeadCount { get; private set; }
        public int TailCount { get; private set; }

        /// <summary>뜬 동안 낮은 벽, 물, 모래, 비탈을 넘는다. 그때만 Landing 을 보인다.</summary>
        public bool HasLanding { get; private set; }
        public Vector2 Landing { get; private set; }

        /// <summary>공에서 맞는 자리까지의 점. 맞는 자리에 가까운 것부터다.</summary>
        public Vector2 Lead(int index)
        {
            return _leads[index];
        }

        /// <summary>화살촉 뒤로 이어지는 점. 가까운 것부터다.</summary>
        public Vector2 Tail(int index)
        {
            return _tails[index];
        }

        /// <summary>맞는 자리와 거기까지의 점. 공이 그사이 벽에 튕기면 점도 꺾인다.</summary>
        /// <param name="track">지금 덮치면 공이 갈 길. 0 틱이 발이 닿는 순간이다.</param>
        /// <param name="ball">그려진 공.</param>
        public void ReadContact(Stroke stroke, BallTrack track, Vector2 ball)
        {
            Contact = At(track[0]);
            LeadCount = 0;
            Vector2 last = Contact;
            float walked = 0f;
            float next = LeadFromContact;
            for (int tick = stroke.CurrentTick + stroke.LeapTicks - 1; tick >= stroke.CurrentTick && LeadCount < MostLeads; tick--)
            {
                // 상자를 건너뛴 사이에는 길이 없다
                if ((stroke.BallAt(tick + 1).Touch & BallTouch.Box) != 0) return;
                Vector2 place = At(stroke.BallAt(tick));
                float step = Vector2.Distance(last, place);
                while (walked + step >= next && LeadCount < MostLeads)
                {
                    Vector2 dot = Vector2.Lerp(last, place, (next - walked) / step);
                    if ((dot - ball).sqrMagnitude < LeadFromBall * LeadFromBall) return;
                    _leads[LeadCount++] = dot;
                    next += LeadGap;
                }

                walked += step;
                last = place;
            }
        }

        /// <summary>친 공이 나갈 길. ReadContact 다음에 부른다.</summary>
        public void ReadArrow(BallTrack track)
        {
            float length = 0f;
            float landed = 0f;
            int landing = -1;
            for (int tick = 1; tick <= track.LastTick && length < Length; tick++)
            {
                if ((track[tick].Touch & BallTouch.Box) != 0) break;
                length += Vector2.Distance(At(track[tick - 1]), At(track[tick]));
                if (landing < 0 && track[tick].AirTicks == 0)
                {
                    landing = tick;
                    landed = length;
                }

                if (track[tick].Touch != BallTouch.None) break;
            }

            length = Mathf.Min(length, Length);
            HasLanding = landing >= 0 && FliesOver(track, landing);
            if (HasLanding) Landing = At(track[landing]);
            float tip = length - Mathf.Clamp((int)((length - LeastArrow) / TailGap), 0, MostTails) * TailGap;
            if (HasLanding) tip = ClearOfLanding(tip, landed, length);
            Tip = Along(track, tip);
            TailCount = 0;
            for (float at = tip + TailGap; at <= length + Rounding && TailCount < MostTails; at += TailGap)
            {
                if (HasLanding && Mathf.Abs(at - landed) < LandingRoom) continue;
                _tails[TailCount++] = Along(track, at);
            }
        }

        // 화살촉이 내려앉을 자리의 고리와 겹치면 고리 너머로 보내고, 길이 모자라면 고리 앞에서 끝낸다
        private static float ClearOfLanding(float tip, float landed, float length)
        {
            if (tip <= landed - LandingRoom || tip - HeadLength >= landed + LandingRoom) return tip;
            float beyond = landed + LandingRoom + HeadLength;
            if (beyond <= length) return beyond;
            float before = landed - LandingRoom;
            return before >= HeadLength ? before : tip;
        }

        private bool FliesOver(BallTrack track, int landing)
        {
            ref readonly BallState from = ref track[0];
            ref readonly BallState to = ref track[landing];
            foreach (WallSegment wall in _field.Hole.Walls)
            {
                if (!wall.IsHigh && Geometry.Intersects(from.X, from.Y, to.X, to.Y, wall)) return true;
            }

            for (int tick = 0; tick <= landing; tick++)
            {
                double x = track[tick].X;
                double y = track[tick].Y;
                if (_field.IsOn(ZoneKind.Water, x, y) || _field.IsOn(ZoneKind.Sand, x, y) || _field.IsOn(ZoneKind.Slope, x, y)) return true;
            }

            return false;
        }

        // 길을 따라 그만큼 간 자리
        private static Vector2 Along(BallTrack track, float distance)
        {
            Vector2 last = At(track[0]);
            for (int tick = 1; tick <= track.LastTick; tick++)
            {
                Vector2 place = At(track[tick]);
                float step = Vector2.Distance(last, place);
                if (step > 0f && step >= distance) return Vector2.Lerp(last, place, distance / step);
                distance -= step;
                last = place;
            }

            return last;
        }

        private static Vector2 At(in BallState ball)
        {
            return new Vector2((float)ball.X, (float)ball.Y);
        }
    }
}
