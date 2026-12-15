using System;
using System.Collections.Generic;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방의 장부: 공방의 단계와 차 있는 칸의 목록. 칸은 (설비, 만드는 아이템, 다 되는 날) 셋이고 넣은 순서로 든다.
    /// 칸의 상태는 날짜에서 나온다: 다 되는 날이 그날 이하면 "다 됨", 아니면 "만드는 중", 기록이 없으면 빈 칸이다.
    /// 날이 바뀌어도 지우거나 옮기는 것이 없다. 그래서 잠, 꺼 둔 날, 날 건너뛰기가 같은 결과다 (어느 길도 이 장부를 건드리지 않는다).
    /// 다 된 것은 꺼낼 때까지 기다린다 (기한이 없다). 넣은 것은 도로 빼지 못한다.
    /// 0 단계는 공방이 없는 것이다: 어느 설비에도 칸이 없어 넣을 수 없다.
    /// 설비의 칸 수보다 많은 기록도 들고 있을 수 있다 (복원. 수치가 줄어든 빌드): 꺼낼 수 있고, 칸 수 아래로 줄 때까지 새로 넣지 못한다.
    /// 설비가 무엇이고 어디 있는지, 재료가 무엇인지는 모른다.
    /// </summary>
    public sealed class AtelierLedger
    {
        /// <summary>날짜가 없다는 표시.</summary>
        public const int NoDay = 0;

        /// <summary>그 id 의 설비가 없다는 표시.</summary>
        public const int NoStation = -1;

        // 공방을 짓지 않은 단계.
        private const int BaseLevel = 0;

        private const int FirstDay = 1;

        // 찾는 칸이 없다는 표시.
        private const int NoSlot = -1;

        private readonly AtelierStation[] _stations;
        private readonly int _maxLevel;

        // 나란한 목록 셋. 넣은 순서다.
        private readonly List<int> _slotStations = new List<int>();
        private readonly List<string> _slotItemIds = new List<string>();
        private readonly List<int> _slotReadyDays = new List<int>();

        private int _level = BaseLevel;

        /// <summary>
        /// stations: 설비의 규칙 (번호 순서). maxLevel: 끝 단계 (0 이상). 공방은 0 단계 (없음) 에서 시작한다.
        /// stations 가 null 이거나 빈 자리가 있으면 ArgumentNullException, 같은 id 의 설비가 둘이면 ArgumentException,
        /// maxLevel 이 음수면 ArgumentOutOfRangeException.
        /// </summary>
        public AtelierLedger(AtelierStation[] stations, int maxLevel)
        {
            if (stations == null)
            {
                throw new ArgumentNullException(nameof(stations));
            }

            if (maxLevel < BaseLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLevel));
            }

            for (int i = 0; i < stations.Length; i++)
            {
                if (stations[i] == null)
                {
                    throw new ArgumentNullException(nameof(stations));
                }

                for (int earlier = 0; earlier < i; earlier++)
                {
                    if (string.Equals(stations[earlier].Id, stations[i].Id, StringComparison.Ordinal))
                    {
                        throw new ArgumentException("같은 id 의 설비가 둘이다: " + stations[i].Id, nameof(stations));
                    }
                }
            }

            _stations = (AtelierStation[])stations.Clone();
            _maxLevel = maxLevel;
        }

        /// <summary>설비의 수.</summary>
        public int StationCount => _stations.Length;

        /// <summary>공방의 단계 (0 이 아직 짓지 않은 것).</summary>
        public int Level => _level;

        /// <summary>끝 단계.</summary>
        public int MaxLevel => _maxLevel;

        /// <summary>차 있는 칸의 수 (모든 설비, 만드는 중과 다 됨을 합쳐). 저장되는 기록의 수다.</summary>
        public int SlotCount => _slotStations.Count;

        /// <summary>그 번호의 설비의 규칙. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public AtelierStation GetStation(int station)
        {
            RequireStation(station);
            return _stations[station];
        }

        /// <summary>그 id 의 설비의 번호. 없거나 id 가 비었으면 NoStation.</summary>
        public int IndexOfStation(string stationId)
        {
            if (string.IsNullOrEmpty(stationId))
            {
                return NoStation;
            }

            for (int i = 0; i < _stations.Length; i++)
            {
                if (string.Equals(_stations[i].Id, stationId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NoStation;
        }

        /// <summary>지금 단계에서 그 설비의 칸의 수. 공방이 없거나 그 단계에 아직 없는 설비면 0. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCapacity(int station)
        {
            RequireStation(station);
            return _stations[station].GetSlotCount(_level);
        }

        /// <summary>그 설비의 차 있는 칸의 수 (만드는 중과 다 됨). 칸의 수보다 많을 수 있다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int CountFilled(int station)
        {
            RequireStation(station);
            int count = 0;
            for (int i = 0; i < _slotStations.Count; i++)
            {
                if (_slotStations[i] == station)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>그 설비에 그날 다 되어 있는 칸의 수 (다 되는 날이 그날 이하). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int CountReady(int station, int day)
        {
            RequireStation(station);
            int count = 0;
            for (int i = 0; i < _slotStations.Count; i++)
            {
                if (_slotStations[i] == station && _slotReadyDays[i] <= day)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// 그날 아침에 막 다 된 칸의 수 (다 되는 날이 바로 그날. 모든 설비). 아침의 "다 됨 N" 이 쓴다: 그날을 넘어 묵은 것은 세지 않으므로
        /// 꺼 둔 날을 하루씩 넘겨도 칸 하나는 한 번만 세어진다. 지금 단계에 아직 없는 설비의 기록 (넘친 기록) 은 꺼낼 수 없으므로 세지 않는다.
        /// day 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public int CountBecameReadyOn(int day)
        {
            RequireDay(day);
            int count = 0;
            for (int i = 0; i < _slotReadyDays.Count; i++)
            {
                if (_slotReadyDays[i] == day && _stations[_slotStations[i]].GetSlotCount(_level) > 0)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>그 설비의 빈 칸의 수: 칸의 수에서 차 있는 칸을 뺀 것이고 0 아래로 내려가지 않는다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int CountFree(int station)
        {
            return Math.Max(0, GetCapacity(station) - CountFilled(station));
        }

        /// <summary>
        /// 그 설비의 빈 칸 하나에 그날 넣은 것으로 적는다: 다 되는 날은 그날 + 설비의 밤의 수다. 빈 칸이 없으면 (공방이 없는 때도) false 이고 그대로다.
        /// 재료를 치르는 것은 부르는 쪽의 일이다. station 이 범위 밖이거나 day 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public bool Load(int station, int day)
        {
            RequireStation(station);
            RequireDay(day);
            if (CountFree(station) == 0)
            {
                return false;
            }

            AtelierStation rule = _stations[station];
            _slotStations.Add(station);
            _slotItemIds.Add(rule.ProductId);
            _slotReadyDays.Add(day + rule.Nights);
            return true;
        }

        /// <summary>
        /// 그 설비에서 그날 꺼낼 수 있는 것 (다 된 칸 가운데 먼저 넣은 것) 의 아이템 id. 없으면 false 이고 itemId 는 null 이다. 아무것도 바꾸지 않는다.
        /// 범위 밖이면 ArgumentOutOfRangeException.
        /// </summary>
        public bool TryPeekReady(int station, int day, out string itemId)
        {
            int slot = FindReady(station, day);
            itemId = slot == NoSlot ? null : _slotItemIds[slot];
            return slot != NoSlot;
        }

        /// <summary>
        /// 그 설비의 다 된 칸 하나 (먼저 넣은 것) 를 비운다. 꺼낸 아이템의 id 를 준다. 없으면 false 이고 그대로다.
        /// 꺼낸 것을 받을 자리 (가방, 받는 상자) 는 부르는 쪽이 먼저 확인한다: 여기서 비운 칸은 되돌리지 못한다.
        /// 범위 밖이면 ArgumentOutOfRangeException.
        /// </summary>
        public bool TakeReady(int station, int day, out string itemId)
        {
            int slot = FindReady(station, day);
            if (slot == NoSlot)
            {
                itemId = null;
                return false;
            }

            itemId = _slotItemIds[slot];
            _slotStations.RemoveAt(slot);
            _slotItemIds.RemoveAt(slot);
            _slotReadyDays.RemoveAt(slot);
            return true;
        }

        /// <summary>한 단계 넓힌다 (0 단계에서는 짓는다). 그 단계의 칸이 그 자리에서 열린다 (기록은 그대로다). 이미 끝 단계면 false 이고 그대로다.</summary>
        public bool Expand()
        {
            if (_level >= _maxLevel)
            {
                return false;
            }

            _level++;
            return true;
        }

        /// <summary>복원용. 단계는 내려가지 않는다: 지금 단계보다 낮거나 끝 단계를 넘으면 ArgumentOutOfRangeException.</summary>
        public void SetLevel(int level)
        {
            if (level < _level || level > _maxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            _level = level;
        }

        /// <summary>차 있는 칸 (넣은 순서의 번호) 의 설비의 번호. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetSlotStation(int slot)
        {
            RequireSlot(slot);
            return _slotStations[slot];
        }

        /// <summary>차 있는 칸의 아이템 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetSlotItemId(int slot)
        {
            RequireSlot(slot);
            return _slotItemIds[slot];
        }

        /// <summary>차 있는 칸의 다 되는 날 (1 부터). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetSlotReadyDay(int slot)
        {
            RequireSlot(slot);
            return _slotReadyDays[slot];
        }

        /// <summary>
        /// 복원용. 기록 하나를 끝에 붙인다. 칸의 수를 보지 않는다 (넘친 기록도 든다: 꺼낼 수 있어야 한다).
        /// station 이 범위 밖이거나 readyDay 가 1 보다 작으면 ArgumentOutOfRangeException,
        /// itemId 가 그 설비가 만드는 아이템이 아니면 ArgumentException.
        /// </summary>
        public void AddRestored(int station, string itemId, int readyDay)
        {
            RequireStation(station);
            if (readyDay < FirstDay)
            {
                throw new ArgumentOutOfRangeException(nameof(readyDay));
            }

            if (!string.Equals(_stations[station].ProductId, itemId, StringComparison.Ordinal))
            {
                throw new ArgumentException("그 설비가 만들지 않는 아이템이다: " + itemId, nameof(itemId));
            }

            _slotStations.Add(station);
            _slotItemIds.Add(itemId);
            _slotReadyDays.Add(readyDay);
        }

        /// <summary>
        /// 다 되는 날이 today + 그 설비의 밤의 수보다 먼 기록을 그날로 당긴다. 당긴 기록의 수를 돌려준다.
        /// 오늘 넣은 것보다 늦게 되는 칸은 정상 저장에 없다: 날짜가 뒤로 간 저장 (시계 섹션만 깨진 파일) 에서 칸이 수십 일을 기다리지 않게 한다.
        /// today 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public int PullReadyDays(int today)
        {
            RequireDay(today);
            int pulled = 0;
            for (int i = 0; i < _slotReadyDays.Count; i++)
            {
                int latest = today + _stations[_slotStations[i]].Nights;
                if (_slotReadyDays[i] > latest)
                {
                    _slotReadyDays[i] = latest;
                    pulled++;
                }
            }

            return pulled;
        }

        // 그 설비의 다 된 칸 가운데 먼저 넣은 것의 번호. 없으면 NoSlot.
        private int FindReady(int station, int day)
        {
            RequireStation(station);
            for (int i = 0; i < _slotStations.Count; i++)
            {
                if (_slotStations[i] == station && _slotReadyDays[i] <= day)
                {
                    return i;
                }
            }

            return NoSlot;
        }

        private void RequireStation(int station)
        {
            if (station < 0 || station >= _stations.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(station));
            }
        }

        private void RequireSlot(int slot)
        {
            if (slot < 0 || slot >= _slotStations.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        private static void RequireDay(int day)
        {
            if (day < FirstDay)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }
        }
    }
}
