using System;
using UnityEngine;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 손가락 하나의 당김. 자리는 화면의 mm 다 (화면 크기가 달라도 손의 거리는 같다).
    /// 떼는 순간의 미끄러짐을 버린다: 떼기 직전에 조금 밀린 것은 없던 일로 하고 그 앞의 자리를 쓴다 (허브 §5).
    /// </summary>
    public sealed class PullGesture
    {
        // 초당 240번 오는 화면에서도 미끄러짐을 보는 시간보다 훨씬 길다
        private const int Capacity = 64;

        private readonly FeelSettingsAsset _feel;
        private readonly Vector2[] _points = new Vector2[Capacity];
        private readonly double[] _times = new double[Capacity];
        private Vector2 _origin;
        private int _count;

        public PullGesture(FeelSettingsAsset feel)
        {
            _feel = feel;
        }

        /// <summary>처음 댄 자리에서 지금 자리까지.</summary>
        public Vector2 Pull { get; private set; }

        /// <summary>손가락이 닿았다.</summary>
        public void Press(Vector2 point, double time)
        {
            _origin = point;
            _count = 0;
            Pull = Vector2.zero;
            Keep(point, time);
        }

        /// <summary>손가락이 움직였다.</summary>
        public void Move(Vector2 point, double time)
        {
            Pull = point - _origin;
            Keep(point, time);
        }

        /// <summary>손가락을 떼었다. 미끄러짐을 버린 당김을 돌려준다.</summary>
        public Vector2 Release(Vector2 point, double time)
        {
            Move(point, time);
            Vector2 before = PointAt(time - _feel.SlipTime);
            if ((point - before).sqrMagnitude <= _feel.SlipDistance * _feel.SlipDistance) Pull = before - _origin;
            return Pull;
        }

        /// <summary>당겼다고 할 만한가. 아니면 톡은 취소이고 덮치기는 잡기다.</summary>
        public bool IsPulled(Vector2 pull)
        {
            return pull.sqrMagnitude >= _feel.CancelDistance * _feel.CancelDistance;
        }

        /// <summary>당긴 정도 (0–1). 취소의 끝에서 0 이다: 그래야 가장 약한 톡까지 다 칠 수 있다.</summary>
        public float StrengthOf(Vector2 pull)
        {
            return Mathf.InverseLerp(_feel.CancelDistance, _feel.FullDistance, pull.magnitude);
        }

        private void Keep(Vector2 point, double time)
        {
            int slot = _count % Capacity;
            _points[slot] = point;
            _times[slot] = time;
            _count++;
        }

        // 그때 손가락이 있던 자리. 닿기 앞이면 처음 댄 자리다.
        private Vector2 PointAt(double time)
        {
            int oldest = Math.Max(0, _count - Capacity);
            for (int i = _count - 1; i >= oldest; i--)
            {
                if (_times[i % Capacity] <= time) return _points[i % Capacity];
            }

            return oldest == 0 ? _origin : _points[oldest % Capacity];
        }
    }
}
