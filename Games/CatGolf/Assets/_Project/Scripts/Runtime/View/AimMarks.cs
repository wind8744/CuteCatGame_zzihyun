using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 미리보기를 자국의 자리로 바꾼다 (허브 §6.4): 공의 길은 흰 점이고, 그 가운데 덮칠 수 있는 데는 점 대신 분홍 발바닥이다. 고양이의 길은 발자국이다.
    /// 점과 발바닥은 늘 시뮬레이션의 자리에 있다. 발자국만 공의 자국과 겹치면 옆으로 비키거나 작아진다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    internal sealed class AimMarks
    {
        public const int Capacity = 64;

        // 같은 시간마다 찍는다: 사이가 넓을수록 빠르다. 느린 끝에서는 겹치지 않게 거리로 띄운다.
        private const int MarkTicks = 5;
        private const float DotGap = 0.28f;
        private const float DotToPaw = 0.34f;
        private const float PawGap = 0.42f;
        private const float FirstPawGap = 0.5f;

        private const float StepLength = 0.42f;
        private const float StepSide = 0.15f;
        private const float SmallFoot = 0.6f;

        // 겹치지 않으려면 떨어져야 하는 거리: 발자국의 반지름에 점, 발바닥, 공의 반지름을 더했다
        private const float FootToDot = 0.27f;
        private const float FootToPaw = 0.36f;
        private const float FootToBall = 0.42f;

        // 비켜 찍을 때의 거리. 한쪽으로만 비켜야 나란히 걷는 다른 길로 보인다.
        private const float NearAside = 0.32f;
        private const float FarAside = 0.46f;
        private const float AsideSway = 0.04f;
        private const float FootReach = 0.2f;

        private readonly Field _field;
        private readonly Vector2[] _dots = new Vector2[Capacity];
        private readonly Vector2[] _paws = new Vector2[Capacity];
        private readonly Vector2[] _feet = new Vector2[Capacity];
        private readonly Vector2[] _headings = new Vector2[Capacity];
        private readonly float[] _footScales = new float[Capacity];
        private Vector2 _ball;
        private float _walkSide;

        public AimMarks(Field field)
        {
            _field = field;
        }

        public int DotCount { get; private set; }

        /// <summary>덮칠 수 있는 자리의 수. 첫째가 처음 되는 곳이다.</summary>
        public int PawCount { get; private set; }
        public int FootCount { get; private set; }

        public Vector2 Dot(int index)
        {
            return _dots[index];
        }

        public Vector2 Paw(int index)
        {
            return _paws[index];
        }

        public Vector2 Foot(int index)
        {
            return _feet[index];
        }

        /// <summary>발자국이 보는 쪽 (길이 1).</summary>
        public Vector2 FootHeading(int index)
        {
            return _headings[index];
        }

        public float FootScale(int index)
        {
            return _footScales[index];
        }

        /// <summary>보이는 데까지 읽는다.</summary>
        public void Read(ShotPreview preview)
        {
            _ball = BallAt(preview, 0);
            ReadPaws(preview);
            ReadDots(preview);
            ReadFeet(preview);
        }

        // 덮칠 수 있는 틱이 이어지기 시작하면 바로 하나를 찍는다: 아무리 좁은 구간도 발바닥 하나는 보인다
        private void ReadPaws(ShotPreview preview)
        {
            PawCount = 0;
            int lastTick = 0;
            bool wasIn = false;
            for (int tick = 1; tick <= preview.VisibleTicks && PawCount < Capacity; tick++)
            {
                bool isIn = preview.CanContactAt(tick);
                bool isStart = isIn && !wasIn;
                wasIn = isIn;
                if (!isIn || (!isStart && tick - lastTick < MarkTicks)) continue;
                Vector2 place = BallAt(preview, tick);
                if (PawCount > 0 && IsNear(_paws[0], place, FirstPawGap) || IsNearAny(_paws, PawCount, place, PawGap)) continue;
                _paws[PawCount++] = place;
                lastTick = tick;
            }
        }

        private void ReadDots(ShotPreview preview)
        {
            DotCount = 0;
            int lastTick = 0;
            Vector2 last = _ball;
            for (int tick = 1; tick <= preview.VisibleTicks && DotCount < Capacity; tick++)
            {
                if (tick - lastTick < MarkTicks || preview.CanContactAt(tick)) continue;
                Vector2 place = BallAt(preview, tick);
                if (IsNear(last, place, DotGap) || IsNearAny(_paws, PawCount, place, DotToPaw)) continue;
                _dots[DotCount++] = place;
                last = place;
                lastTick = tick;
            }
        }

        // 닿기 시작한 뒤의 길은 분홍 발바닥이 말한다. 발자국까지 얹으면 둘 다 안 읽힌다.
        private void ReadFeet(ShotPreview preview)
        {
            FootCount = 0;
            _walkSide = 0f;
            Vector2 last = CatAt(preview, 0);
            int end = preview.FirstPounceTick >= 0 ? preview.FirstPounceTick : preview.VisibleTicks;
            for (int tick = 1; tick <= end && FootCount < Capacity; tick++)
            {
                Vector2 place = CatAt(preview, tick);
                Vector2 along = place - last;
                if (along.sqrMagnitude < StepLength * StepLength) continue;
                last = place;
                PutFoot(place, along.normalized);
            }
        }

        private void PutFoot(Vector2 place, Vector2 along)
        {
            var across = new Vector2(-along.y, along.x);
            float sway = FootCount % 2 == 0 ? 1f : -1f;
            float scale = 1f;
            Vector2 foot = place + across * (sway * StepSide);
            if (!IsClear(place, foot) && !TryAside(place, across, sway, out foot))
            {
                foot = place + across * (sway * StepSide);
                scale = SmallFoot;
            }

            _feet[FootCount] = foot;
            _headings[FootCount] = along;
            _footScales[FootCount++] = scale;
        }

        // 처음 비킬 때 공의 길에서 먼 쪽을 고르고, 되는 동안 그쪽을 지킨다
        private bool TryAside(Vector2 place, Vector2 across, float sway, out Vector2 foot)
        {
            if (_walkSide == 0f) _walkSide = Vector2.Dot(NearestMark(place) - place, across) > 0f ? -1f : 1f;
            for (int i = 0; i < 4; i++)
            {
                float side = i < 2 ? _walkSide : -_walkSide;
                float aside = i % 2 == 0 ? NearAside : FarAside;
                foot = place + across * (side * aside + sway * AsideSway);
                if (!IsClear(place, foot)) continue;
                _walkSide = side;
                return true;
            }

            foot = place;
            return false;
        }

        // 공의 자국과 안 겹치고, 고양이가 디딜 수 있는 자리인가. 벽 너머와 은박지 위에는 찍지 않는다.
        private bool IsClear(Vector2 place, Vector2 foot)
        {
            if (IsNear(_ball, foot, FootToBall) || IsNearAny(_dots, DotCount, foot, FootToDot) || IsNearAny(_paws, PawCount, foot, FootToPaw)) return false;
            Vector2 toe = foot + (foot - place).normalized * FootReach;
            return !_field.IsForbiddenToCat(foot.x, foot.y) && !_field.IsBlockedByHigh(place.x, place.y, toe.x, toe.y);
        }

        private Vector2 NearestMark(Vector2 place)
        {
            Vector2 nearest = _ball;
            for (int i = 0; i < DotCount; i++) nearest = Nearer(place, nearest, _dots[i]);
            for (int i = 0; i < PawCount; i++) nearest = Nearer(place, nearest, _paws[i]);
            return nearest;
        }

        private static Vector2 Nearer(Vector2 place, Vector2 a, Vector2 b)
        {
            return (b - place).sqrMagnitude < (a - place).sqrMagnitude ? b : a;
        }

        private static bool IsNearAny(Vector2[] marks, int count, Vector2 place, float gap)
        {
            for (int i = 0; i < count; i++)
            {
                if (IsNear(marks[i], place, gap)) return true;
            }

            return false;
        }

        private static bool IsNear(Vector2 a, Vector2 b, float gap)
        {
            return (a - b).sqrMagnitude < gap * gap;
        }

        private static Vector2 BallAt(ShotPreview preview, int tick)
        {
            ref readonly BallState ball = ref preview.BallAt(tick);
            return new Vector2((float)ball.X, (float)ball.Y);
        }

        private static Vector2 CatAt(ShotPreview preview, int tick)
        {
            CatState cat = preview.CatAt(tick);
            return new Vector2((float)cat.X, (float)cat.Y);
        }
    }
}
