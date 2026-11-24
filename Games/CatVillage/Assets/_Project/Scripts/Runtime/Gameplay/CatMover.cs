using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>주어진 경유지를 따라 고양이를 일정한 속도로 옮긴다. 길찾기는 하지 않는다.</summary>
    public sealed class CatMover : MonoBehaviour
    {
        private const float FacingThreshold = 0.001f;

        [SerializeField, Min(0.1f)] private float _speed = 4f;
        [SerializeField] private SpriteRenderer _sprite;

        private readonly List<Vector3> _waypoints = new List<Vector3>();
        private int _nextWaypoint;

        public bool IsMoving => _nextWaypoint < _waypoints.Count;

        /// <summary>마지막 경유지에 도착했을 때 호출된다. Stop 이나 Teleport 로 멈춘 경우에는 호출되지 않는다.</summary>
        public event Action Arrived;

        private void Update()
        {
            if (!IsMoving)
            {
                return;
            }

            float remaining = _speed * Time.deltaTime;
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
