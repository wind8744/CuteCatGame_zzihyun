using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 주어진 경유지를 따라 고양이를 일정한 속도로 옮긴다. 길찾기는 하지 않는다.
    /// 조종 걸음(M10d): 길 없이 한 프레임씩 받은 자리로 옮긴다 (Steer). 조종하는 동안과 그다음 한 프레임은 IsMoving 이 참이고 길(TryGetDestination 등)은 없다.
    /// </summary>
    public sealed class CatMover : MonoBehaviour
    {
        private const float FacingThreshold = 0.001f;
        private const float NormalSpeedMultiplier = 1f;

        [SerializeField, Min(0.1f)] private float _speed = 4f;
        [SerializeField] private CatAnimator _animator;

        private readonly List<Vector3> _waypoints = new List<Vector3>();
        private int _nextWaypoint;

        // 지금 걷는 선분의 시작점: 마지막으로 지난 경유지, 아직 하나도 지나지 않았으면 길을 받은 순간의 위치.
        private Vector3 _segmentStart;
        private float _speedMultiplier = NormalSpeedMultiplier;

        // 이 길의 끝에 닿으면 바라볼 점. 새 길, Stop, Teleport 가 지운다 (StopAtNextWaypoint 는 남긴다).
        private Vector3 _arrivalFacingPoint;
        private bool _hasArrivalFacing;

        // 칸 예약의 문. 없으면(플레이어) 묻지 않고 걷는다.
        private ICellGate _gate;
        private int _gateWalker;

        // 지금 선분을 문이 이미 허락했는가. 경유지를 지나거나 새 길을 받으면 다시 묻는다.
        private bool _isSegmentGranted;

        // 다음 한 번은 묻지 않고 지나간다 (기다려도 돌아갈 길이 없을 때).
        private bool _passesNextGate;

        // 마지막으로 조종 걸음을 받은 프레임. 새 길, Stop, Teleport 가 지운다.
        private int _steerFrame;
        private bool _hasSteered;

        /// <summary>길을 걷거나 조종 걸음을 받는 중이면 true.</summary>
        public bool IsMoving => IsWalkingPath || IsSteering;

        /// <summary>
        /// 이번 프레임이나 지난 프레임에 조종 걸음을 받았으면 true. 컴포넌트의 Update 순서와 무관하게 걷는 그림이 끊기지 않게 한 프레임을 더 본다.
        /// </summary>
        public bool IsSteering => _hasSteered && Time.frameCount - _steerFrame <= 1;

        /// <summary>이번 프레임에 조종 걸음 한 번이 갈 거리 (월드 단위). 속도와 배율과 프레임 시간의 곱이다.</summary>
        public float StepLength => _speed * _speedMultiplier * Time.deltaTime;

        // 길(경유지)이 남았으면 true. 조종 걸음과 무관하다.
        private bool IsWalkingPath => _nextWaypoint < _waypoints.Count;

        /// <summary>갈 길이 남았는데 이번 프레임에 문이 막아 경유지에 서 있으면 true.</summary>
        public bool IsHeld { get; private set; }

        /// <summary>SetPath, Stop, Teleport 가 불릴 때마다 는다. 누가 길을 바꿨는지 알아보는 데 쓴다.</summary>
        public int CommandCount { get; private set; }

        /// <summary>걷는 속도에 곱하는 배율. 평소는 1 이다.</summary>
        public float SpeedMultiplier => _speedMultiplier;

        /// <summary>고양이가 왼쪽을 보면 true. 그림을 뒤집을지는 CatAnimator 가 자세 그림마다 원래 보는 쪽과 견주어 정한다.</summary>
        public bool IsFacingLeft => _animator.IsFacingLeft;

        /// <summary>마지막 경유지에 도착했을 때 호출된다. Stop 이나 Teleport 로 멈춘 경우에는 호출되지 않는다.</summary>
        public event Action Arrived;

        private void Update()
        {
            IsHeld = false;
            if (!IsWalkingPath)
            {
                return;
            }

            float remaining = _speed * _speedMultiplier * Time.deltaTime;
            Vector3 position = transform.position;

            while (remaining > 0f && _nextWaypoint < _waypoints.Count)
            {
                if (!_isSegmentGranted)
                {
                    if (_passesNextGate || _gate == null || _gate.CanEnter(_gateWalker, position, _waypoints[_nextWaypoint]))
                    {
                        _passesNextGate = false;
                        _isSegmentGranted = true;
                    }
                    else
                    {
                        // 문이 막았다. 남은 걸음은 버린다 (막히지 않으면 이 분기가 없어 걷는 시간이 그대로다).
                        IsHeld = true;
                        break;
                    }
                }

                Vector3 toTarget = _waypoints[_nextWaypoint] - position;
                float distance = toTarget.magnitude;

                if (Mathf.Abs(toTarget.x) > FacingThreshold)
                {
                    _animator.SetFacingLeft(toTarget.x < 0f);
                }

                if (distance <= remaining)
                {
                    position = _waypoints[_nextWaypoint];
                    _segmentStart = position;
                    remaining -= distance;
                    _nextWaypoint++;
                    _isSegmentGranted = false;
                }
                else
                {
                    position += toTarget / distance * remaining;
                    remaining = 0f;
                }
            }

            transform.position = position;

            if (!IsWalkingPath)
            {
                if (_hasArrivalFacing)
                {
                    _hasArrivalFacing = false;
                    FaceToward(_arrivalFacingPoint);
                }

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
            _hasArrivalFacing = false;
            _isSegmentGranted = false;
            _passesNextGate = false;
            _hasSteered = false;
            CommandCount++;
        }

        /// <summary>
        /// 조종 걸음: 걷던 길을 버리고 이번 프레임에 고양이를 position 으로 옮긴다. 충돌은 부른 쪽이 이미 풀었다.
        /// 그림은 headingX(누른 방향의 가로 성분) 쪽을 본다. 실제로 옮긴 거리가 아니라 누른 방향을 보는 것은 줄 맞춤·벽 미끄러짐이 그림을 뒤집지 않게 하려는 것이다.
        /// </summary>
        public void Steer(Vector3 position, float headingX)
        {
            if (IsWalkingPath)
            {
                _waypoints.Clear();
                _nextWaypoint = 0;
                _hasArrivalFacing = false;
                _passesNextGate = false;
                CommandCount++;
            }

            if (Mathf.Abs(headingX) > FacingThreshold)
            {
                _animator.SetFacingLeft(headingX < 0f);
            }

            transform.position = position;
            _steerFrame = Time.frameCount;
            _hasSteered = true;
        }

        /// <summary>조종 걸음이 새 칸(포털)에 들어선 것을 도착으로 알린다. 길의 끝과 같은 Arrived 를 부른다.</summary>
        public void ArriveBySteering()
        {
            Arrived?.Invoke();
        }

        /// <summary>
        /// 선분을 시작하기 전마다 물을 문을 정한다. walker 는 문에 그대로 넘기는 번호다. null 이면 묻지 않는다.
        /// 문이 늘 허락하면 걷는 시간과 길은 문이 없을 때와 같다.
        /// </summary>
        public void SetGate(ICellGate gate, int walker)
        {
            _gate = gate;
            _gateWalker = walker;
        }

        /// <summary>다음 한 번은 문에 묻지 않고 지나간다. 새 길, Stop, Teleport 가 지운다.</summary>
        public void PassNextGate()
        {
            _passesNextGate = true;
        }

        /// <summary>걷는 중이면 이 길의 마지막 경유지를 담고 true. 서 있으면 false.</summary>
        public bool TryGetDestination(out Vector3 destination)
        {
            if (!IsWalkingPath)
            {
                destination = default;
                return false;
            }

            destination = _waypoints[_waypoints.Count - 1];
            return true;
        }

        /// <summary>그 점이 옆(왼쪽이나 오른쪽)에 있으면 그쪽을 보게 그림을 돌린다. 바로 위나 아래면 그대로다. 걷는 중이면 다음 프레임의 걸음이 다시 정한다.</summary>
        public void FaceToward(Vector3 point)
        {
            float dx = point.x - transform.position.x;
            if (Mathf.Abs(dx) > FacingThreshold)
            {
                _animator.SetFacingLeft(dx < 0f);
            }
        }

        /// <summary>걷는 중이면 이 길의 끝에 닿은 순간(Arrived 앞)에 그 점을 본다. 서 있으면 바로 본다.</summary>
        public void FaceOnArrival(Vector3 point)
        {
            if (!IsWalkingPath)
            {
                FaceToward(point);
                return;
            }

            _arrivalFacingPoint = point;
            _hasArrivalFacing = true;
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
            if (!IsWalkingPath)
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
            if (!IsWalkingPath)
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
            if (!IsWalkingPath)
            {
                return;
            }

            int keep = _nextWaypoint + 1;
            _waypoints.RemoveRange(keep, _waypoints.Count - keep);
        }

        /// <summary>걷기를 멈춘다. Arrived 는 불리지 않고, 끝에서 보려던 점도 잊는다.</summary>
        public void Stop()
        {
            _waypoints.Clear();
            _nextWaypoint = 0;
            _hasArrivalFacing = false;
            _passesNextGate = false;
            _hasSteered = false;
            IsHeld = false;
            CommandCount++;
        }

        /// <summary>이동을 멈추고 즉시 해당 위치로 옮긴다.</summary>
        public void Teleport(Vector3 position)
        {
            Stop();
            transform.position = position;
        }
    }
}
