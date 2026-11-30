using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 일꾼의 장부와 "work" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고 복원 검증을 전부 여기서 한다.
    /// 일과 주민은 id 의 배열로 받는다 (번호가 자리다). 아이템의 최대 묶음은 델리게이트로 받는다 (에셋을 모른다).
    /// </summary>
    public static class WorkSaveCodec
    {
        private const int NotFound = -1;

        /// <summary>모든 일을 번호 순서로, 상자의 항목을 처음 넣은 순서로 담는다. 맡은 주민이 없는 일도 적는다.</summary>
        public static WorkSaveData Capture(WorkRoster roster, string[] jobIds, string[] workerIds)
        {
            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            RequireIds(roster, jobIds, workerIds);

            int jobCount = roster.JobCount;
            var jobs = new List<WorkJobSaveData>(jobCount);
            for (int i = 0; i < jobCount; i++)
            {
                // 주민이 없으면 빈 글자다 (null 을 쓰지 않는다).
                int worker = roster.GetWorker(i);
                string residentId = worker == WorkRoster.NoWorker ? string.Empty : workerIds[worker];
                jobs.Add(new WorkJobSaveData(jobIds[i], residentId, roster.GetWorkedDay(i), roster.GetUnpaidDay(i)));
            }

            int entryCount = roster.CrateEntryCount;
            var crate = new List<WorkCrateEntrySaveData>(entryCount);
            for (int i = 0; i < entryCount; i++)
            {
                crate.Add(new WorkCrateEntrySaveData(roster.GetCrateItemId(i), roster.GetCrateCount(i)));
            }

            return new WorkSaveData(jobs, crate);
        }

        /// <summary>
        /// roster 는 방금 만든 빈 것이다. 검증을 통과한 값만 넣는다. 고치거나 건너뛴 곳의 수를 돌려준다.
        /// maxStackOf 는 아이템 id → 최대 묶음이고 0 이하면 모르는 아이템이다. 던졌다면 roster 를 건드리지 않은 것이다.
        /// </summary>
        public static int Restore(
            WorkSaveData data, WorkRoster roster, string[] jobIds, string[] workerIds, Func<string, int> maxStackOf)
        {
            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            RequireIds(roster, jobIds, workerIds);

            if (maxStackOf == null)
            {
                throw new ArgumentNullException(nameof(maxStackOf));
            }

            // 던지는 검사를 전부 먼저 한다. 여기를 지나면 아래에서는 던지지 않는다.
            Validate(data);

            int adjusted = 0;

            List<WorkJobSaveData> jobs = data.Jobs;
            for (int i = 0; i < jobs.Count; i++)
            {
                WorkJobSaveData saved = jobs[i];

                // 일이 줄었다. 사라진 일의 기록은 건너뛴다.
                int job = IndexOf(jobIds, saved.JobId);
                if (job == NotFound)
                {
                    adjusted++;
                    continue;
                }

                int worker = WorkRoster.NoWorker;
                if (!string.IsNullOrEmpty(saved.ResidentId))
                {
                    worker = IndexOf(workerIds, saved.ResidentId);
                    if (worker == NotFound)
                    {
                        // 사라진 주민이다. 그 일은 비우고 날짜는 살린다.
                        worker = WorkRoster.NoWorker;
                        adjusted++;
                    }
                    else if (roster.FindJob(worker) != WorkRoster.NoJob)
                    {
                        // 한 주민이 두 일에 적혀 있다. 파일의 앞쪽이 이긴다.
                        worker = WorkRoster.NoWorker;
                        adjusted++;
                    }
                }

                roster.SetJob(job, worker, saved.WorkedDay, saved.UnpaidDay);
            }

            List<WorkCrateEntrySaveData> crate = data.Crate;
            for (int i = 0; i < crate.Count; i++)
            {
                WorkCrateEntrySaveData saved = crate[i];

                // 사라진 아이템의 항목은 건너뛴다.
                if (maxStackOf(saved.ItemId) <= 0)
                {
                    adjusted++;
                    continue;
                }

                // 상한이 줄었다. 들어가는 만큼만 넣는다.
                if (roster.AddToCrate(saved.ItemId, saved.Count) < saved.Count)
                {
                    adjusted++;
                }
            }

            return adjusted;
        }

        // 번호가 자리이므로 두 배열의 길이가 장부와 같아야 한다.
        private static void RequireIds(WorkRoster roster, string[] jobIds, string[] workerIds)
        {
            if (jobIds == null)
            {
                throw new ArgumentNullException(nameof(jobIds));
            }

            if (workerIds == null)
            {
                throw new ArgumentNullException(nameof(workerIds));
            }

            if (jobIds.Length != roster.JobCount)
            {
                throw new ArgumentException("일의 id 의 수가 장부와 다르다: " + Text(jobIds.Length) + " 과 " + Text(roster.JobCount), nameof(jobIds));
            }

            if (workerIds.Length != roster.WorkerCount)
            {
                throw new ArgumentException("주민의 id 의 수가 장부와 다르다: " + Text(workerIds.Length) + " 과 " + Text(roster.WorkerCount), nameof(workerIds));
            }
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(WorkSaveData data)
        {
            if (data == null)
            {
                throw new InvalidDataException("work 섹션이 비어 있다");
            }

            // 빈 목록은 정상이다 (일이 없는 장부, 빈 상자).
            List<WorkJobSaveData> jobs = data.Jobs;
            if (jobs == null)
            {
                throw new InvalidDataException("work 섹션에 일의 목록이 없다");
            }

            List<WorkCrateEntrySaveData> crate = data.Crate;
            if (crate == null)
            {
                throw new InvalidDataException("work 섹션에 받는 상자의 목록이 없다");
            }

            for (int i = 0; i < jobs.Count; i++)
            {
                WorkJobSaveData saved = jobs[i];
                if (saved == null)
                {
                    throw new InvalidDataException("work 섹션의 일의 기록이 비어 있다: 기록 " + Text(i));
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                if (string.IsNullOrEmpty(saved.JobId))
                {
                    throw new InvalidDataException("work 섹션의 일의 기록에 일이 없다: 기록 " + Text(i));
                }

                if (saved.WorkedDay < 0 || saved.UnpaidDay < 0)
                {
                    string days = Text(saved.WorkedDay) + ", " + Text(saved.UnpaidDay);
                    throw new InvalidDataException("work 섹션의 날짜가 음수다: 기록 " + Text(i) + ", 일 " + saved.JobId + ", 값 " + days);
                }

                // 주인은 일마다 기록 하나만 쓴다. 앞의 기록은 이미 null 과 빈 id 를 지났다.
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(jobs[j].JobId, saved.JobId, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("work 섹션에 같은 일의 기록이 둘이다: 기록 " + Text(j) + " 와 " + Text(i) + ", 일 " + saved.JobId);
                    }
                }
            }

            for (int i = 0; i < crate.Count; i++)
            {
                WorkCrateEntrySaveData saved = crate[i];
                if (saved == null)
                {
                    throw new InvalidDataException("work 섹션의 상자 항목이 비어 있다: 항목 " + Text(i));
                }

                if (string.IsNullOrEmpty(saved.ItemId))
                {
                    throw new InvalidDataException("work 섹션의 상자 항목에 아이템이 없다: 항목 " + Text(i) + ", 수 " + Text(saved.Count));
                }

                if (saved.Count < 1)
                {
                    throw new InvalidDataException("work 섹션의 상자 항목의 수가 1 보다 작다: 항목 " + Text(i) + ", 아이템 " + saved.ItemId + ", 수 " + Text(saved.Count));
                }

                // 주인은 아이템 id 마다 항목 하나만 쓴다.
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(crate[j].ItemId, saved.ItemId, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("work 섹션에 같은 아이템의 상자 항목이 둘이다: 항목 " + Text(j) + " 와 " + Text(i) + ", 아이템 " + saved.ItemId);
                    }
                }
            }
        }

        // 선형 탐색이다. 문자열 비교는 서수다.
        private static int IndexOf(string[] ids, string id)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NotFound;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
