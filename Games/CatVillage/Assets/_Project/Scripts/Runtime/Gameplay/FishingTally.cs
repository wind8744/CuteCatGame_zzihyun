using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 마지막으로 물고기를 잡은 날짜와 그날 잡은 수. 날이 바뀌어도 지우지 않는다: 다른 날을 물으면 0 이다.
    /// 엔진의 오브젝트나 에셋을 모른다.
    /// </summary>
    public sealed class FishingTally
    {
        /// <summary>아직 한 마리도 잡지 않았을 때의 날짜.</summary>
        public const int NoDay = 0;

        private int _day = NoDay;
        private int _count;

        /// <summary>마지막으로 잡은 날짜 (1 부터). 없으면 NoDay.</summary>
        public int Day => _day;

        /// <summary>그날 잡은 수.</summary>
        public int Count => _count;

        /// <summary>그날 한 마리를 잡았다. day 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public void Record(int day)
        {
            if (day < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            if (day != _day)
            {
                _day = day;
                _count = 0;
            }

            if (_count < int.MaxValue)
            {
                _count++;
            }
        }

        /// <summary>그날 잡은 수. 마지막으로 잡은 날이 아니면 0.</summary>
        public int CountOn(int day)
        {
            return day == _day ? _count : 0;
        }

        /// <summary>복원할 때 값을 그대로 넣는다. 음수이거나, 날짜와 수 가운데 하나만 0 이면 ArgumentException.</summary>
        public void Set(int day, int count)
        {
            if (day < 0 || count < 0 || (day == NoDay) != (count == 0))
            {
                throw new ArgumentException("날짜와 잡은 수가 서로 맞지 않는다");
            }

            _day = day;
            _count = count;
        }
    }
}
