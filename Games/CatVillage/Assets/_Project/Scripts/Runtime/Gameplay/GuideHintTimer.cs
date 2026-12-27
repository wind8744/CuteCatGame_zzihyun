using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 늦은 힌트의 시계 (M10f §4.4). 진전이 없는 실제 시간과 몰아서 온 빈 누름을 센다. Unity 를 모르고 시간은 받기만 한다 (시험은 가짜 시간을 넣는다).
    /// 언제 흘릴지 (조작이 풀려 있고 창도 낚시도 없을 때) 는 부르는 쪽이 정한다. 긴 프레임은 앱이 뒤로 갔거나 멈춘 것이라 통째로 버린다.
    /// 한 번 준 뒤에는 간격이 배로 늘고 목표가 바뀔 때만 처음으로 돌아간다: 이것저것 하며 노는 사람에게 일마다 다시 재촉하지 않는다.
    /// </summary>
    public sealed class GuideHintTimer
    {
        private const float Backoff = 2f;

        private readonly float _idleSeconds;
        private readonly float _longFrameSeconds;

        // 빈 누름의 시각들 (흘린 시간으로). 가장 오래된 것부터 돌려 쓴다.
        private readonly float[] _refusals;
        private readonly float _refusalSeconds;
        private int _refusalIndex;
        private int _refusalCount;

        private float _now;
        private float _idle;
        private float _interval;
        private float _quietUntil;

        /// <summary>
        /// idleSeconds: 진전 없이 이만큼이면 준다. refusals 번의 빈 누름이 refusalSeconds 안에 와도 준다. longFrameSeconds 를 넘는 프레임은 세지 않는다.
        /// refusals 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public GuideHintTimer(float idleSeconds, int refusals, float refusalSeconds, float longFrameSeconds)
        {
            if (refusals < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(refusals), refusals, "빈 누름의 수는 1 이상이다");
            }

            _idleSeconds = idleSeconds;
            _longFrameSeconds = longFrameSeconds;
            _refusals = new float[refusals];
            _refusalSeconds = refusalSeconds;
            _interval = idleSeconds;
        }

        /// <summary>마지막 진전 뒤로 흐른 시간 (초).</summary>
        public float IdleSeconds => _idle;

        /// <summary>목표가 바뀌었다. 모두 처음부터 다시 센다.</summary>
        public void Restart()
        {
            _interval = _idleSeconds;
            _quietUntil = _now;
            Progress();
        }

        /// <summary>무엇이든 한 가지 했다. 기다린 시간과 빈 누름을 잊되 늘어난 간격은 그대로다.</summary>
        public void Progress()
        {
            _idle = 0f;
            _refusalCount = 0;
        }

        /// <summary>빈 누름 한 번. 때는 마지막으로 흘린 시각이다.</summary>
        public void Refuse()
        {
            _refusals[_refusalIndex] = _now;
            _refusalIndex = (_refusalIndex + 1) % _refusals.Length;
            _refusalCount = Math.Min(_refusalCount + 1, _refusals.Length);
        }

        /// <summary>실제 시간을 흘린다. 지금 힌트를 줄 때면 true 이고, 그 뒤의 간격이 배가 된다. 0 이하, NaN, 긴 프레임은 흘리지 않는다. 할당이 없다.</summary>
        public bool Advance(float realSeconds)
        {
            if (realSeconds > 0f && realSeconds <= _longFrameSeconds)
            {
                _now += realSeconds;
                _idle += realSeconds;
            }

            if (_idle < _interval && !IsMashing())
            {
                return false;
            }

            _quietUntil = _now + _interval;
            _interval *= Backoff;
            Progress();
            return true;
        }

        // 빈 누름이 그 시간 안에 다 찼다. 방금 힌트를 줬으면 조금 둔다 (같은 말을 누를 때마다 되풀이하지 않는다).
        private bool IsMashing()
        {
            // 다 찼으면 다음에 쓸 자리가 가장 오래된 것이다.
            return _refusalCount == _refusals.Length && _now >= _quietUntil && _now - _refusals[_refusalIndex] <= _refusalSeconds;
        }
    }
}
