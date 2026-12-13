using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 월드를 누른 손가락 하나가 탭인지 누르고 걷기인지 가른다. 한 번 누르고 걷기가 되면 뗄 때까지 그대로다.
    /// 머문 시간으로도 걷기가 될 수 있는 누름(평소의 이동)과 끌어야만 걷기가 되는 누름(걸어가서 할 일)이 있다.
    /// 시각과 좌표를 받기만 하는 순수 로직이라 할당이 없다.
    /// </summary>
    public sealed class PressHoldTracker
    {
        private Vector2 _startPosition;
        private float _startTime;
        private bool _canHoldByTime;

        /// <summary>누른 손가락을 따라가는 중이면 true.</summary>
        public bool IsTracking { get; private set; }

        /// <summary>누르고 걷기가 된 뒤면 true. 뗄 때까지 false 로 돌아가지 않는다.</summary>
        public bool IsHolding { get; private set; }

        /// <summary>새 누름을 따라가기 시작한다. 앞의 누름은 잊는다.</summary>
        public void Begin(Vector2 screenPosition, float time, bool canHoldByTime)
        {
            _startPosition = screenPosition;
            _startTime = time;
            _canHoldByTime = canHoldByTime;
            IsTracking = true;
            IsHolding = false;
        }

        /// <summary>
        /// 손가락의 지금 좌표와 시각이 누르고 걷기의 문턱을 넘었는지 본다. 상태는 바꾸지 않는다. 끌린 거리가 slopPixels 를 넘거나,
        /// 머문 시간으로 걷기가 될 수 있는 누름이 holdSeconds 이상 머물렀으면 true. 따라가는 중이 아니면 false, 이미 걷기면 true.
        /// </summary>
        public bool ShouldHold(Vector2 screenPosition, float time, float holdSeconds, float slopPixels)
        {
            if (!IsTracking)
            {
                return false;
            }

            return IsHolding
                   || (screenPosition - _startPosition).sqrMagnitude > slopPixels * slopPixels
                   || (_canHoldByTime && time - _startTime >= holdSeconds);
        }

        /// <summary>누르고 걷기로 정한다. 따라가는 중이 아니면 아무 일도 없다. 뗄 때까지 그대로다.</summary>
        public void MarkHolding()
        {
            if (IsTracking)
            {
                IsHolding = true;
            }
        }

        /// <summary>ShouldHold 가 true 면 MarkHolding 하고 IsHolding 을 돌려준다.</summary>
        public bool Update(Vector2 screenPosition, float time, float holdSeconds, float slopPixels)
        {
            if (ShouldHold(screenPosition, time, holdSeconds, slopPixels))
            {
                MarkHolding();
            }

            return IsHolding;
        }

        /// <summary>따라가기를 그만둔다 (뗐거나, 입력이 잠겼거나, 지역이 바뀌었다).</summary>
        public void End()
        {
            IsTracking = false;
            IsHolding = false;
        }
    }
}
