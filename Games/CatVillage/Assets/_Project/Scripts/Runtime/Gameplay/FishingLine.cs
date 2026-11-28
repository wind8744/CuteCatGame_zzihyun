using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 낚시의 상태 기계: Idle → Waiting → Biting → Idle. 흐른 초는 밖에서 넣어 준다. 엔진의 오브젝트나 에셋을 모른다.
    /// 무엇이 잡히는지, 가방에 들어가는지는 모른다. 입질 중에 당겼는지만 답한다.
    /// </summary>
    public sealed class FishingLine
    {
        private FishingPhase _phase = FishingPhase.Idle;
        private float _secondsLeft;
        private float _biteSeconds;

        public FishingPhase Phase => _phase;

        /// <summary>지금 단계의 남은 초. Idle 이면 0.</summary>
        public float SecondsLeft => _secondsLeft;

        /// <summary>
        /// 줄을 드리운다. waitSeconds 뒤에 입질이 오고 biteSeconds 동안 이어진다. 이미 드리웠으면 false 를 돌려주고 그대로다.
        /// 두 값 가운데 0 보다 크지 않은 것(NaN 포함)이 있으면 ArgumentOutOfRangeException.
        /// </summary>
        public bool Cast(float waitSeconds, float biteSeconds)
        {
            // 단계보다 값을 먼저 본다. NaN 은 어떤 비교에도 false 라서 "크다"의 부정으로 잡는다.
            if (!(waitSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(waitSeconds));
            }

            if (!(biteSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(biteSeconds));
            }

            if (_phase != FishingPhase.Idle)
            {
                return false;
            }

            _phase = FishingPhase.Waiting;
            _secondsLeft = waitSeconds;
            _biteSeconds = biteSeconds;
            return true;
        }

        /// <summary>seconds 만큼 흘린다. 단계가 바뀌었으면 true. 한 번에 단계를 하나만 넘긴다.</summary>
        public bool Tick(float seconds)
        {
            if (_phase == FishingPhase.Idle || !(seconds > 0f))
            {
                return false;
            }

            _secondsLeft -= seconds;
            if (_secondsLeft > 0f)
            {
                return false;
            }

            if (_phase == FishingPhase.Waiting)
            {
                // 넘친 초는 버린다. 느린 프레임 하나가 입질을 통째로 건너뛰지 않는다.
                _phase = FishingPhase.Biting;
                _secondsLeft = _biteSeconds;
                return true;
            }

            // 입질이 끝났다 (놓쳤다).
            Clear();
            return true;
        }

        /// <summary>줄을 당긴다. 입질 중이었으면 true (잡았다). 어느 쪽이든 Idle 이 된다.</summary>
        public bool Pull()
        {
            bool wasBiting = _phase == FishingPhase.Biting;
            Clear();
            return wasBiting;
        }

        /// <summary>어느 단계에서든 줄을 거둔다.</summary>
        public void Clear()
        {
            _phase = FishingPhase.Idle;
            _secondsLeft = 0f;
        }
    }
}
