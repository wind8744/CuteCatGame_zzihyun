using System;
using System.Collections.Generic;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 애완동물의 장부. 종마다 길들이는 진행, 친해진 날, 친밀도, 마지막으로 먹인 날을 갖고, 함께 다니는 하나를 기억한다.
    /// 진행은 줄지 않고 친구는 야생으로 돌아가지 않는다. 엔진의 오브젝트나 에셋을 모른다.
    /// </summary>
    public sealed class PetRoster
    {
        /// <summary>없는 날 (친구가 아니다, 먹인 적이 없다). 날짜는 1 부터다.</summary>
        public const int NoDay = 0;

        /// <summary>없는 번호 (함께 다니는 것이 없다, 그 id 의 종이 없다).</summary>
        public const int NoPet = -1;

        /// <summary>굶은 날이 이만큼일 때까지는 친밀도가 내리지 않는다 (시무룩일 뿐이다).</summary>
        public const int MissGrace = 1;

        private const int FirstDay = 1;

        private readonly int _tameFeeds;
        private readonly int _startBond;
        private readonly int _maxBond;
        private readonly int _bondPerHeart;
        private readonly int _missCap;

        // 종의 수만큼의 나란한 목록. 등록한 순서가 번호다. 등록 뒤로는 할당이 없다.
        private readonly List<string> _ids = new List<string>();
        private readonly List<int> _tameCounts = new List<int>();
        private readonly List<int> _friendDays = new List<int>();
        private readonly List<int> _bonds = new List<int>();
        private readonly List<int> _lastFedDays = new List<int>();

        private int _companionIndex = NoPet;

        /// <summary>tameFeeds 가 1 미만, startBond 가 0 미만이거나 maxBond 초과, maxBond 와 bondPerHeart 가 1 미만, missCap 이 0 미만이면 ArgumentOutOfRangeException.</summary>
        public PetRoster(int tameFeeds, int startBond, int maxBond, int bondPerHeart, int missCap)
        {
            if (tameFeeds < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(tameFeeds));
            }

            if (maxBond < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBond));
            }

            if (startBond < 0 || startBond > maxBond)
            {
                throw new ArgumentOutOfRangeException(nameof(startBond));
            }

            if (bondPerHeart < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(bondPerHeart));
            }

            if (missCap < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(missCap));
            }

            _tameFeeds = tameFeeds;
            _startBond = startBond;
            _maxBond = maxBond;
            _bondPerHeart = bondPerHeart;
            _missCap = missCap;
        }

        public int Count => _ids.Count;

        /// <summary>친구가 되는 데 필요한 먹이의 수.</summary>
        public int TameFeeds => _tameFeeds;

        /// <summary>친밀도의 상한.</summary>
        public int MaxBond => _maxBond;

        /// <summary>하트의 상한 (친밀도의 상한을 하트 하나의 크기로 나눈 몫).</summary>
        public int MaxHearts => _maxBond / _bondPerHeart;

        /// <summary>함께 다니는 종의 번호. 없으면 NoPet. 시무룩해서 따라오지 않는 날에도 그대로다.</summary>
        public int CompanionIndex => _companionIndex;

        /// <summary>종을 손대지 않은 상태로 더한다. 더한 순서가 번호이고 저장 순서다. 빈 id 와 이미 있는 id 는 ArgumentException.</summary>
        public void Register(string petId)
        {
            if (string.IsNullOrEmpty(petId))
            {
                throw new ArgumentException("종의 id 가 비어 있다", nameof(petId));
            }

            if (IndexOf(petId) != NoPet)
            {
                throw new ArgumentException("이미 등록된 종이다: " + petId, nameof(petId));
            }

            _ids.Add(petId);
            _tameCounts.Add(0);
            _friendDays.Add(NoDay);
            _bonds.Add(0);
            _lastFedDays.Add(NoDay);
        }

        public string GetId(int index)
        {
            RequireIndex(index);
            return _ids[index];
        }

        /// <summary>그 id 의 번호. 없거나 빈 id 면 NoPet.</summary>
        public int IndexOf(string petId)
        {
            if (string.IsNullOrEmpty(petId))
            {
                return NoPet;
            }

            for (int i = 0; i < _ids.Count; i++)
            {
                if (string.Equals(_ids[i], petId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NoPet;
        }

        /// <summary>야생일 때 받은 먹이의 수. 친구는 TameFeeds 다.</summary>
        public int GetTameCount(int index)
        {
            RequireIndex(index);
            return _tameCounts[index];
        }

        /// <summary>친구가 된 날. 친구가 아니면 NoDay.</summary>
        public int GetFriendDay(int index)
        {
            RequireIndex(index);
            return _friendDays[index];
        }

        public int GetBond(int index)
        {
            RequireIndex(index);
            return _bonds[index];
        }

        /// <summary>마지막으로 먹인 날. 먹인 적이 없으면 NoDay.</summary>
        public int GetLastFedDay(int index)
        {
            RequireIndex(index);
            return _lastFedDays[index];
        }

        /// <summary>친밀도를 하트 하나의 크기로 나눈 몫.</summary>
        public int GetHearts(int index)
        {
            RequireIndex(index);
            return _bonds[index] / _bondPerHeart;
        }

        public bool IsFriend(int index)
        {
            RequireIndex(index);
            return _friendDays[index] != NoDay;
        }

        /// <summary>그날 먹였으면 true. 날짜는 검사하지 않는다.</summary>
        public bool IsFedOn(int index, int day)
        {
            RequireIndex(index);
            return _lastFedDays[index] == day;
        }

        /// <summary>친구이고 그 전날을 굶었으면 true. 날짜는 검사하지 않는다. 그날 먹이면 같은 호출 안에서 풀린다.</summary>
        public bool IsSulkyOn(int index, int day)
        {
            RequireIndex(index);
            return _friendDays[index] != NoDay && MissedDays(index, day) >= 1;
        }

        /// <summary>함께 다니는 것이 있고 그것이 그날 시무룩하지 않으면 true.</summary>
        public bool IsFollowingOn(int day)
        {
            return _companionIndex != NoPet && !IsSulkyOn(_companionIndex, day);
        }

        /// <summary>
        /// 그날의 먹이 하나. 그날 이미 먹였으면 아무것도 바꾸지 않는다. 야생이면 진행이 1 오르고 필요한 수에 닿으면 친구가 된다.
        /// bondGain 은 친구일 때만 쓴다 (상한까지). 함께 다니는 것을 정하지 않는다. day 가 1 미만이거나 bondGain 이 음수면 ArgumentOutOfRangeException.
        /// </summary>
        public PetFeedResult Feed(int index, int day, int bondGain)
        {
            RequireIndex(index);
            RequireDay(day);
            if (bondGain < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bondGain));
            }

            // 같은 날인지만 본다. 날짜가 뒤로 돌아간 저장에서도 그날의 첫 먹이는 받는다.
            if (_lastFedDays[index] == day)
            {
                return PetFeedResult.AlreadyFed;
            }

            _lastFedDays[index] = day;
            if (_friendDays[index] != NoDay)
            {
                // 남은 자리를 뺄셈으로 구한다. 더한 뒤에 상한과 비교하면 int 가 넘친다.
                _bonds[index] += Math.Min(bondGain, _maxBond - _bonds[index]);
                return PetFeedResult.Fed;
            }

            if (_tameCounts[index] + 1 < _tameFeeds)
            {
                _tameCounts[index] += 1;
                return PetFeedResult.Liked;
            }

            _tameCounts[index] = _tameFeeds;
            _friendDays[index] = day;
            _bonds[index] = _startBond;
            return PetFeedResult.Befriended;
        }

        /// <summary>함께 다니는 것을 바꾼다. NoPet 이면 아무도 없다. 친구가 아닌 번호와 범위 밖의 번호는 false 이고 그대로다 (던지지 않는다). 같은 값이어도 true.</summary>
        public bool SetCompanion(int index)
        {
            if (index != NoPet)
            {
                if (index < 0 || index >= _ids.Count || _friendDays[index] == NoDay)
                {
                    return false;
                }
            }

            _companionIndex = index;
            return true;
        }

        /// <summary>
        /// 새 날의 정산. 친구마다 굶은 날(day - 1 - 마지막으로 먹인 날)이 MissGrace 보다 크고 MissGrace + missCap 이하이면 친밀도가 1 내린다 (0 아래로 가지 않는다).
        /// 내린 종의 수를 돌려준다. day 가 1 미만이면 ArgumentOutOfRangeException.
        /// </summary>
        public int StartDay(int day)
        {
            RequireDay(day);

            long lastLossDay = (long)MissGrace + _missCap;
            int lowered = 0;
            for (int i = 0; i < _ids.Count; i++)
            {
                if (_friendDays[i] == NoDay || _bonds[i] <= 0)
                {
                    continue;
                }

                long missed = MissedDays(i, day);
                if (missed > MissGrace && missed <= lastLossDay)
                {
                    _bonds[i] -= 1;
                    lowered++;
                }
            }

            return lowered;
        }

        /// <summary>복원용. 음수가 있거나 tameCount 가 TameFeeds 보다, bond 가 MaxBond 보다 크면 ArgumentOutOfRangeException 이고 아무것도 바꾸지 않는다.</summary>
        public void Set(int index, int tameCount, int friendDay, int bond, int lastFedDay)
        {
            RequireIndex(index);
            if (tameCount < 0 || tameCount > _tameFeeds)
            {
                throw new ArgumentOutOfRangeException(nameof(tameCount));
            }

            if (friendDay < NoDay)
            {
                throw new ArgumentOutOfRangeException(nameof(friendDay));
            }

            if (bond < 0 || bond > _maxBond)
            {
                throw new ArgumentOutOfRangeException(nameof(bond));
            }

            if (lastFedDay < NoDay)
            {
                throw new ArgumentOutOfRangeException(nameof(lastFedDay));
            }

            _tameCounts[index] = tameCount;
            _friendDays[index] = friendDay;
            _bonds[index] = bond;
            _lastFedDays[index] = lastFedDay;
        }

        private static void RequireDay(int day)
        {
            if (day < FirstDay)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }
        }

        private void RequireIndex(int index)
        {
            if (index < 0 || index >= _ids.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        // 그날 아침까지 굶은 날의 수. 넓은 정수로 뺀다 (복원된 날짜가 아주 커도 넘치지 않는다). 마지막 날이 미래면 음수다.
        private long MissedDays(int index, int day)
        {
            return (long)day - 1 - _lastFedDays[index];
        }
    }
}
