using System;
using System.Collections.Generic;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 일꾼의 장부: 일마다 맡은 주민 (번호), 마지막으로 일한 날, 마지막으로 재화가 모자라 쉰 날. 그리고 받는 상자.
    /// 한 주민은 많아야 한 일, 한 일은 많아야 한 주민이다. 날짜는 날이 바뀌어도 지우지 않는다 (오늘과 같은가로 읽는다).
    /// 일이 무엇인지, 주민이 누구인지, 아이템이 무엇인지는 모른다 (번호와 id 뿐이다).
    /// </summary>
    public sealed class WorkRoster
    {
        /// <summary>맡은 주민이 없다는 표시.</summary>
        public const int NoWorker = -1;

        /// <summary>맡은 일이 없다는 표시.</summary>
        public const int NoJob = -1;

        /// <summary>날짜가 없다는 표시.</summary>
        public const int NoDay = 0;

        private const int NotFound = -1;

        // 나란한 배열 셋. 일의 번호가 자리다.
        private readonly int[] _workers;
        private readonly int[] _workedDays;
        private readonly int[] _unpaidDays;

        // 나란한 목록 둘. 처음 넣은 순서가 자리다. 상자는 묶음의 크기를 모른다.
        private readonly List<string> _crateIds = new List<string>();
        private readonly List<int> _crateCounts = new List<int>();

        private readonly int _workerCount;
        private readonly int _crateCapacity;

        // 상자에 든 수의 합. 넣고 뺄 때 함께 고친다.
        private int _crateCount;

        /// <summary>셋 가운데 하나라도 음수면 ArgumentOutOfRangeException.</summary>
        public WorkRoster(int jobCount, int workerCount, int crateCapacity)
        {
            if (jobCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(jobCount));
            }

            if (workerCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(workerCount));
            }

            if (crateCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(crateCapacity));
            }

            _workers = new int[jobCount];
            _workedDays = new int[jobCount];
            _unpaidDays = new int[jobCount];
            for (int i = 0; i < jobCount; i++)
            {
                _workers[i] = NoWorker;
            }

            _workerCount = workerCount;
            _crateCapacity = crateCapacity;
        }

        /// <summary>일의 수.</summary>
        public int JobCount => _workers.Length;

        /// <summary>일꾼이 될 수 있는 주민의 수.</summary>
        public int WorkerCount => _workerCount;

        /// <summary>상자에 들어가는 아이템의 수.</summary>
        public int CrateCapacity => _crateCapacity;

        /// <summary>상자에 든 아이템의 합.</summary>
        public int CrateCount => _crateCount;

        /// <summary>상자에 더 들어가는 수 (상한 - 든 수. 0 이상).</summary>
        public int CrateRoom => Math.Max(0, _crateCapacity - _crateCount);

        /// <summary>상자의 항목(아이템의 종류)의 수.</summary>
        public int CrateEntryCount => _crateIds.Count;

        /// <summary>그 일을 맡은 주민의 번호. 없으면 NoWorker.</summary>
        public int GetWorker(int job)
        {
            RequireJob(job);
            return _workers[job];
        }

        /// <summary>그 주민이 맡은 일의 번호. 없으면 NoJob.</summary>
        public int FindJob(int worker)
        {
            RequireWorker(worker);
            for (int i = 0; i < _workers.Length; i++)
            {
                if (_workers[i] == worker)
                {
                    return i;
                }
            }

            return NoJob;
        }

        /// <summary>그 일을 마지막으로 한 날. 없으면 NoDay.</summary>
        public int GetWorkedDay(int job)
        {
            RequireJob(job);
            return _workedDays[job];
        }

        /// <summary>그 일이 마지막으로 재화가 모자라 쉰 날. 없으면 NoDay.</summary>
        public int GetUnpaidDay(int job)
        {
            RequireJob(job);
            return _unpaidDays[job];
        }

        /// <summary>그날의 상태: 맡은 주민이 없으면 None, 그날 일했으면 Worked, 그날 재화가 모자랐으면 Unpaid, 아니면 DayOff.</summary>
        public WorkStatus GetStatus(int job, int day)
        {
            // 오늘 일한 뒤 그만두게 했어도 None 이다.
            if (GetWorker(job) == NoWorker)
            {
                return WorkStatus.None;
            }

            // 날짜가 없는 물음에는 "없음 == 없음"이 일한 것이 되지 않게 한다.
            if (day != NoDay && _workedDays[job] == day)
            {
                return WorkStatus.Worked;
            }

            if (day != NoDay && _unpaidDays[job] == day)
            {
                return WorkStatus.Unpaid;
            }

            return WorkStatus.DayOff;
        }

        /// <summary>
        /// 그 주민에게 그 일을 맡긴다. 그 주민이 하던 다른 일은 비고, 그 일을 하던 다른 주민은 풀린다. 날짜는 그대로다.
        /// 이미 그 주민이 그 일을 하고 있으면 false 이고 그대로다.
        /// </summary>
        public bool Assign(int job, int worker)
        {
            RequireJob(job);
            RequireWorker(worker);

            if (_workers[job] == worker)
            {
                return false;
            }

            // 한 주민 한 일.
            int other = FindJob(worker);
            if (other != NoJob)
            {
                _workers[other] = NoWorker;
            }

            // 한 일 한 주민. 앞의 주민은 덮여 풀린다.
            _workers[job] = worker;
            return true;
        }

        /// <summary>그 일을 비운다. 날짜는 그대로다. 이미 비어 있으면 false.</summary>
        public bool Unassign(int job)
        {
            RequireJob(job);
            if (_workers[job] == NoWorker)
            {
                return false;
            }

            _workers[job] = NoWorker;
            return true;
        }

        /// <summary>그 일을 그날 한 것으로 적는다. day 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public void MarkWorked(int job, int day)
        {
            RequireJob(job);
            RequireDay(day);
            _workedDays[job] = day;
        }

        /// <summary>그 일이 그날 재화가 모자라 쉰 것으로 적는다. day 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public void MarkUnpaid(int job, int day)
        {
            RequireJob(job);
            RequireDay(day);
            _unpaidDays[job] = day;
        }

        /// <summary>index 번째 항목의 아이템 id. 처음 넣은 순서이고 저장 순서다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetCrateItemId(int index)
        {
            RequireEntry(index);
            return _crateIds[index];
        }

        /// <summary>index 번째 항목의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCrateCount(int index)
        {
            RequireEntry(index);
            return _crateCounts[index];
        }

        /// <summary>상자에 든 그 아이템의 수. 없거나 id 가 비었으면 0.</summary>
        public int CountInCrate(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            int index = IndexOfEntry(itemId);
            return index == NotFound ? 0 : _crateCounts[index];
        }

        /// <summary>
        /// count 개 가운데 자리가 되는 만큼만 넣고 넣은 수를 돌려준다 (0 이면 항목도 생기지 않는다). 같은 id 의 항목이 있으면 그 수에 더하고 없으면 끝에 만든다.
        /// id 가 비었으면 ArgumentException, count 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public int AddToCrate(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                throw new ArgumentException("아이템 id 가 비어 있다", nameof(itemId));
            }

            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            // 넘치는 것은 들어가지 않는다. 상자의 수는 상한을 넘지 않는다.
            int added = Math.Min(count, CrateRoom);
            if (added == 0)
            {
                return 0;
            }

            int index = IndexOfEntry(itemId);
            if (index == NotFound)
            {
                _crateIds.Add(itemId);
                _crateCounts.Add(added);
            }
            else
            {
                _crateCounts[index] += added;
            }

            _crateCount += added;
            return added;
        }

        /// <summary>
        /// 그 항목에서 count 개를 뺀다. 0 이 되면 항목이 사라지고 뒤의 항목이 한 칸씩 당겨진다.
        /// 항목의 번호가 범위 밖이거나 count 가 1 보다 작거나 든 수보다 많으면 ArgumentOutOfRangeException 이고 그대로다.
        /// </summary>
        public void RemoveFromCrate(int index, int count)
        {
            RequireEntry(index);
            int held = _crateCounts[index];
            if (count < 1 || count > held)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (count == held)
            {
                _crateIds.RemoveAt(index);
                _crateCounts.RemoveAt(index);
            }
            else
            {
                _crateCounts[index] = held - count;
            }

            _crateCount -= count;
        }

        /// <summary>상자에서 그 아이템 하나를 뺀다 (마지막 하나였으면 항목이 사라진다). 든 것이 없거나 id 가 비었으면 false 이고 그대로다.</summary>
        public bool TryTakeFromCrate(string itemId)
        {
            int index = string.IsNullOrEmpty(itemId) ? NotFound : IndexOfEntry(itemId);
            if (index == NotFound)
            {
                return false;
            }

            RemoveFromCrate(index, 1);
            return true;
        }

        /// <summary>
        /// 복원용. worker 는 NoWorker 이거나 범위 안이어야 하고 날짜는 0 이상이어야 한다 (아니면 ArgumentOutOfRangeException).
        /// 그 주민이 이미 다른 일을 맡고 있으면 ArgumentException. 던지면 아무것도 바꾸지 않는다.
        /// </summary>
        public void SetJob(int job, int worker, int workedDay, int unpaidDay)
        {
            RequireJob(job);
            if (worker != NoWorker)
            {
                RequireWorker(worker);
            }

            if (workedDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(workedDay));
            }

            if (unpaidDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unpaidDay));
            }

            if (worker != NoWorker)
            {
                int other = FindJob(worker);
                if (other != NoJob && other != job)
                {
                    throw new ArgumentException("그 주민은 이미 다른 일을 맡고 있다", nameof(worker));
                }
            }

            _workers[job] = worker;
            _workedDays[job] = workedDay;
            _unpaidDays[job] = unpaidDay;
        }

        // 선형 탐색이다. 문자열 비교는 서수이고 할당이 없다.
        private int IndexOfEntry(string itemId)
        {
            for (int i = 0; i < _crateIds.Count; i++)
            {
                if (string.Equals(_crateIds[i], itemId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NotFound;
        }

        private void RequireJob(int job)
        {
            if (job < 0 || job >= _workers.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(job));
            }
        }

        private void RequireWorker(int worker)
        {
            if (worker < 0 || worker >= _workerCount)
            {
                throw new ArgumentOutOfRangeException(nameof(worker));
            }
        }

        private void RequireEntry(int index)
        {
            if (index < 0 || index >= _crateIds.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private static void RequireDay(int day)
        {
            if (day < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }
        }
    }
}
