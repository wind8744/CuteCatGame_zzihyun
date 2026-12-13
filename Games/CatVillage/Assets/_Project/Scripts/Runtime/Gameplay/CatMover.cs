using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>주어진 경유지를 따라 고양이를 일정한 속도로 옮긴다. 길찾기는 하지 않는다.</summary>
    public sealed class CatMover : MonoBehaviour
    {
        private const float FacingThreshold = 0.001f;
        private const float NormalSpeedMultiplier = 1f;

        [SerializeField, Min(0.1f)] private float _speed = 4f;
        [SerializeField] private SpriteRenderer _sprite;

        private readonly List<Vector3> _waypoints = new List<Vector3>();
        private int _nextWaypoint;

        // 지금 걷는 선분의 시작점: 마지막으로 지난 경유지, 아직 하나도 지나지 않았으면 길을 받은 순간의 위치.
        private Vector3 _segmentStart;
        private float _speedMultiplier = NormalSpeedMultiplier;

        public bool IsMoving => _nextWaypoint < _waypoints.Count;

        /// <summary>걷는 속도에 곱하는 배율. 평소는 1 이다.</summary>
        public float SpeedMultiplier => _speedMultiplier;

        /// <summary>마지막 경유지에 도착했을 때 호출된다. Stop 이나 Teleport 로 멈춘 경우에는 호출되지 않는다.</summary>
        public event Action Arrived;

        private void Update()
        {
            if (!IsMoving)
            {
                return;
            }

            float remaining = _speed * _speedMultiplier * Time.deltaTime;
            Vector3 position = transform.position;

            while (remaining > 0f && _nextWaypoint < _waypoints.Count)
            {
                Vector3 toTarget = _waypoints[_nextWaypoint] - position;
                float distance = toTarget.magnitude;

                if (Mathf.Abs(toTarget.x) > FacingThreshold)
                {
                    _sprite.flipX = toTarget.x < 0f;
                }

                if (distance <= remaining)
                {
                    position = _waypoints[_nextWaypoint];
                    _segmentStart = position;
                    remaining -= distance;
                    _nextWaypoint++;
                }
                else
                {
                    position += toTarget / distance * remaining;
                    remaining = 0f;
                }
            }

            transform.position = position;

            if (!IsMoving)
            {
                Arrived?.Invoke();
            }
        }

        /// <summary>새 경로를 따라 움직이기 시작한다. 진행 중이던 경로는 버린다.</summary>
        public void SetPath(List<Vector3> waypoints)
        {
            _waypoints.Clear();
            _waypoints.AddRange(waypoints);
            _nextWaypoint = 0;
            _segmentStart = transform.position;
        }

        /// <summary>걷는 속도에 곱하는 배율을 정한다. 걷는 중에 바꾸면 다음 프레임부터 그 속도다. 길과 위치는 그대로다. 0 이하이거나 NaN 이거나 무한대면 ArgumentOutOfRangeException.</summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            // NaN 은 어떤 비교에도 false 라서 이 모양이어야 함께 걸러진다.
            if (!(multiplier > 0f) || float.IsInfinity(multiplier))
            {
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            }

            _speedMultiplier = multiplier;
        }

        /// <summary>걷는 중이면 지금 향하는 경유지를 waypoint 에 담고 true 를 돌려준다. 서 있으면 false.</summary>
        public bool TryGetNextWaypoint(out Vector3 waypoint)
        {
            if (!IsMoving)
            {
                waypoint = default;
                return false;
            }

            waypoint = _waypoints[_nextWaypoint];
            return true;
        }

        /// <summary>
        /// 걷는 중이면 지금 걷는 선분의 시작점(마지막으로 지난 경유지, 아직 없으면 길을 받은 순간의 위치)과 끝(지금 향하는 경유지)을 담고 true. 서 있으면 false.
        /// </summary>
        public bool TryGetSegment(out Vector3 from, out Vector3 to)
        {
            if (!IsMoving)
            {
                from = default;
                to = default;
                return false;
            }

            from = _segmentStart;
            to = _waypoints[_nextWaypoint];
            return true;
        }

        /// <summary>지금 향하는 경유지에서 멈추게 그 뒤의 길을 버린다. 그 경유지에 닿으면 Arrived 가 불린다. 서 있으면 아무 일도 없다.</summary>
        public void StopAtNextWaypoint()
        {
            if (!IsMoving)
            {
                return;
            }

            int keep = _nextWaypoint + 1;
            _waypoints.RemoveRange(keep, _waypoints.Count - keep);
        }

        public void Stop()
        {
            _waypoints.Clear();
            _nextWaypoint = 0;
        }

        /// <summary>이동을 멈추고 즉시 해당 위치로 옮긴다.</summary>
        public void Teleport(Vector3 position)
        {
            Stop();
            transform.position = position;
        }
    }
}
