using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>하루 시계의 순수 로직. 일어나는 시각에서 시작해 잠드는 시각에서 멈춘다. Unity 에 의존하지 않는다.</summary>
    public sealed class GameClock
    {
        /// <summary>첫 날짜.</summary>
        public const int FirstDay = 1;

        /// <summary>날짜의 상한. 넘지 않고 멈춘다.</summary>
        public const int MaxDay = 999999;

        private readonly int _wakeMinute;
        private readonly int _bedtimeMinute;
        private readonly float _secondsPerGameMinute;

        private int _day = FirstDay;
        private int _minuteOfDay;
        private float _carrySeconds;

        public GameClock(int wakeMinute, int bedtimeMinute, float secondsPerGameMinute)
        {
            if (wakeMinute < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(wakeMinute));
            }

            if (bedtimeMinute <= wakeMinute)
            {
                throw new ArgumentOutOfRangeException(nameof(bedtimeMinute));
            }

            // NaN 도 여기서 걸린다 (NaN 과의 비교는 항상 false 다).
            if (!(secondsPerGameMinute > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(secondsPerGameMinute));
            }

            _wakeMinute = wakeMinute;
            _bedtimeMinute = bedtimeMinute;
            _secondsPerGameMinute = secondsPerGameMinute;
            _minuteOfDay = wakeMinute;
        }

        /// <summary>1 부터 세는 날짜.</summary>
        public int Day => _day;

        /// <summary>자정부터 센 분. 일어나는 시각 이상, 잠드는 시각 이하다.</summary>
        public int MinuteOfDay => _minuteOfDay;

        /// <summary>잠드는 시각에 닿아 멈춘 상태면 true.</summary>
        public bool IsDayOver => _minuteOfDay >= _bedtimeMinute;

        /// <summary>실제 시간을 흘린다. 분이 바뀌었으면 true. 잠드는 시각을 넘지 않는다.</summary>
        public bool Tick(float deltaSeconds)
        {
            // 0, 음수, NaN 은 아무 일도 하지 않는다.
            if (!(deltaSeconds > 0f) || IsDayOver)
            {
                return false;
            }

            _carrySeconds += deltaSeconds;
            if (_carrySeconds < _secondsPerGameMinute)
            {
                return false;
            }

            int steps = (int)Math.Min(_carrySeconds / _secondsPerGameMinute, (float)(_bedtimeMinute - _minuteOfDay));
            _minuteOfDay += steps;
            if (IsDayOver)
            {
                // 하루의 끝에서는 남은 시간을 버린다.
                _carrySeconds = 0f;
            }
            else
            {
                _carrySeconds -= steps * _secondsPerGameMinute;
            }

            return steps > 0;
        }

        /// <summary>날짜를 하나 올리고 일어나는 시각으로 돌린다. 분 사이에 쌓인 시간은 버린다.</summary>
        public void StartNextDay()
        {
            if (_day < MaxDay)
            {
                _day++;
            }

            _minuteOfDay = _wakeMinute;
            _carrySeconds = 0f;
        }

        /// <summary>날짜와 분을 정한다. 범위를 벗어난 값은 잘라 넣는다. 분 사이에 쌓인 시간은 버린다.</summary>
        public void Set(int day, int minuteOfDay)
        {
            _day = Math.Max(FirstDay, Math.Min(MaxDay, day));
            _minuteOfDay = Math.Max(_wakeMinute, Math.Min(_bedtimeMinute, minuteOfDay));
            _carrySeconds = 0f;
        }
    }
}
