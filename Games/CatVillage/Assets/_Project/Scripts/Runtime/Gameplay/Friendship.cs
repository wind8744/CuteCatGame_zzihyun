using System;
using System.Collections.Generic;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>주민마다의 호감도: 점수, 마지막으로 대화 점수를 받은 날, 마지막으로 선물을 받은 날. 점수는 줄지 않고 상한에서 멈춘다. 엔진의 오브젝트나 에셋을 모른다.</summary>
    public sealed class Friendship
    {
        /// <summary>받은 적이 없을 때의 날짜.</summary>
        public const int NeverDay = 0;

        private const int NoIndex = -1;
        private const int FirstDay = 1;

        private readonly int _pointsPerLevel;
        private readonly int _maxLevel;
        private readonly int _maxPoints;

        // 주민 수만큼의 나란한 목록. 등록한 순서가 번호다. 등록 뒤로는 할당이 없다.
        private readonly List<string> _ids = new List<string>();
        private readonly List<int> _points = new List<int>();
        private readonly List<int> _lastTalkDays = new List<int>();
        private readonly List<int> _lastGiftDays = new List<int>();

        /// <summary>단계의 크기와 최고 단계. 둘 중 하나라도 1 미만이면 ArgumentOutOfRangeException.</summary>
        public Friendship(int pointsPerLevel, int maxLevel)
        {
            if (pointsPerLevel < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pointsPerLevel));
            }

            if (maxLevel < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLevel));
            }

            _pointsPerLevel = pointsPerLevel;
            _maxLevel = maxLevel;

            // 곱이 int 를 넘으면 int 의 끝에서 멈춘다.
            _maxPoints = (int)Math.Min((long)pointsPerLevel * maxLevel, int.MaxValue);
        }

        public int Count => _ids.Count;

        public int MaxLevel => _maxLevel;

        /// <summary>점수의 상한 (단계의 크기 × 최고 단계).</summary>
        public int MaxPoints => _maxPoints;

        /// <summary>주민을 0점, 받은 날 없음으로 더한다. 더한 순서가 번호이고 저장 순서다. 빈 id 와 이미 있는 id 는 ArgumentException.</summary>
        public void Register(string residentId)
        {
            if (string.IsNullOrEmpty(residentId))
            {
                throw new ArgumentException("주민의 id 가 비어 있다", nameof(residentId));
            }

            if (IndexOf(residentId) != NoIndex)
            {
                throw new ArgumentException("이미 등록된 주민이다: " + residentId, nameof(residentId));
            }

            _ids.Add(residentId);
            _points.Add(0);
            _lastTalkDays.Add(NeverDay);
            _lastGiftDays.Add(NeverDay);
        }

        public string GetId(int index)
        {
            RequireIndex(index);
            return _ids[index];
        }

        /// <summary>그 id 의 번호. 없거나 빈 id 면 -1.</summary>
        public int IndexOf(string residentId)
        {
            if (string.IsNullOrEmpty(residentId))
            {
                return NoIndex;
            }

            for (int i = 0; i < _ids.Count; i++)
            {
                if (string.Equals(_ids[i], residentId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NoIndex;
        }

        public int GetPoints(int index)
        {
            RequireIndex(index);
            return _points[index];
        }

        /// <summary>점수를 단계의 크기로 나눈 몫. 최고 단계에서 멈춘다.</summary>
        public int GetLevel(int index)
        {
            RequireIndex(index);
            return Math.Min(_maxLevel, _points[index] / _pointsPerLevel);
        }

        /// <summary>마지막으로 대화 점수를 받은 날. 받은 적이 없으면 NeverDay.</summary>
        public int GetLastTalkDay(int index)
        {
            RequireIndex(index);
            return _lastTalkDays[index];
        }

        /// <summary>마지막으로 선물을 받은 날. 받은 적이 없으면 NeverDay.</summary>
        public int GetLastGiftDay(int index)
        {
            RequireIndex(index);
            return _lastGiftDays[index];
        }

        /// <summary>그날의 첫 대화면 points 를 상한까지 더하고 그날을 기억한다. 실제로 는 점수를 돌려준다. 그날 이미 받았으면 0 이고 아무것도 바꾸지 않는다.</summary>
        public int Talk(int index, int day, int points)
        {
            RequireIndex(index);
            RequireDayAndPoints(day, points);

            // 같은 날인지만 본다. 날짜가 뒤로 돌아간 저장에서도 그날의 첫 대화는 받는다.
            if (_lastTalkDays[index] == day)
            {
                return 0;
            }

            _lastTalkDays[index] = day;
            return AddPoints(index, points);
        }

        /// <summary>그날 선물을 아직 받지 않았으면 true. 아무것도 바꾸지 않는다.</summary>
        public bool CanGift(int index, int day)
        {
            RequireIndex(index);
            RequireDayAndPoints(day, 0);
            return _lastGiftDays[index] != day;
        }

        /// <summary>points 를 상한까지 더하고 그날을 선물 받은 날로 기억한다. 실제로 는 점수를 돌려준다. 그날 이미 받았으면 InvalidOperationException 이고 아무것도 바꾸지 않는다.</summary>
        public int Gift(int index, int day, int points)
        {
            RequireIndex(index);
            RequireDayAndPoints(day, points);
            if (_lastGiftDays[index] == day)
            {
                throw new InvalidOperationException("그날 이미 선물을 받았다: " + _ids[index]);
            }

            _lastGiftDays[index] = day;
            return AddPoints(index, points);
        }

        /// <summary>복원용. 점수가 0..MaxPoints 밖이거나 날짜가 음수면 ArgumentOutOfRangeException 이고 아무것도 바꾸지 않는다.</summary>
        public void Set(int index, int points, int lastTalkDay, int lastGiftDay)
        {
            RequireIndex(index);
            if (points < 0 || points > _maxPoints)
            {
                throw new ArgumentOutOfRangeException(nameof(points));
            }

            if (lastTalkDay < NeverDay)
            {
                throw new ArgumentOutOfRangeException(nameof(lastTalkDay));
            }

            if (lastGiftDay < NeverDay)
            {
                throw new ArgumentOutOfRangeException(nameof(lastGiftDay));
            }

            _points[index] = points;
            _lastTalkDays[index] = lastTalkDay;
            _lastGiftDays[index] = lastGiftDay;
        }

        private static void RequireDayAndPoints(int day, int points)
        {
            if (day < FirstDay)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points));
            }
        }

        private void RequireIndex(int index)
        {
            if (index < 0 || index >= _ids.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        // 남은 자리를 뺄셈으로 구한다. 더한 뒤에 상한과 비교하면 int 가 넘친다.
        private int AddPoints(int index, int points)
        {
            int added = Math.Min(points, _maxPoints - _points[index]);
            _points[index] += added;
            return added;
        }
    }
}
