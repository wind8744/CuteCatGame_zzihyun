using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 게시판의 "빈 자리 채우기"의 규칙 (M11b): 열려 있고 비어 있는 일에, 일이 없고 맡길 수 있는 주민을 정해진 순서대로 붙인다.
    /// 이미 맡은 자리와 이미 일하는 주민은 건드리지 않는다. 재료를 대는 일이 있는 일은 그 일에 주민이 있을 때만 채운다 (이번에 붙는 주민도 센다).
    /// 장부를 읽기만 하고 아무것도 바꾸지 않는다. 일이 무엇인지, 주민이 누구인지는 모른다 (번호뿐이다).
    /// </summary>
    public static class WorkAutoFill
    {
        /// <summary>재료를 대는 일이 없다는 표시.</summary>
        public const int NoSupplier = -1;

        /// <summary>
        /// 채우면 새로 붙을 주민을 plan 에 일마다 적고 (붙지 않는 일은 WorkRoster.NoWorker) 붙는 수를 돌려준다. 0 이면 채울 것이 없다.
        /// fillOrder 는 일의 번호의 순서고 앞에서부터 채운다. suppliers 는 일마다 재료를 대는 일의 번호 (없으면 NoSupplier).
        /// 주민은 번호의 순서대로 붙는다 (주민끼리는 차이가 없다). 할당이 없다.
        /// 인자가 null 이면 ArgumentNullException, 배열의 길이가 장부의 일이나 주민의 수와 다르면 ArgumentException.
        /// </summary>
        public static int Plan(WorkRoster roster, int[] fillOrder, int[] suppliers, bool[] isOpen, bool[] isEligible, int[] plan)
        {
            RequireArguments(roster, fillOrder, suppliers, isOpen, isEligible, plan);
            for (int job = 0; job < plan.Length; job++)
            {
                plan[job] = WorkRoster.NoWorker;
            }

            int added = 0;
            int worker = FindIdle(roster, isEligible, 0);
            for (int i = 0; i < fillOrder.Length && worker != WorkRoster.NoWorker; i++)
            {
                int job = fillOrder[i];
                if (!isOpen[job] || IsStaffed(roster, plan, job))
                {
                    continue;
                }

                // 재료를 대는 이가 없는 일꾼은 거의 쉰다. 주민을 거기에 묶지 않고 다음 일로 넘어간다.
                int supplier = suppliers[job];
                if (supplier != NoSupplier && !IsStaffed(roster, plan, supplier))
                {
                    continue;
                }

                plan[job] = worker;
                added++;
                worker = FindIdle(roster, isEligible, worker + 1);
            }

            return added;
        }

        // 손으로 둔 주민이나 이번에 붙을 주민이 있는가.
        private static bool IsStaffed(WorkRoster roster, int[] plan, int job)
        {
            return roster.GetWorker(job) != WorkRoster.NoWorker || plan[job] != WorkRoster.NoWorker;
        }

        // first 부터 번호의 순서로 일이 없고 맡길 수 있는 첫 주민. 없으면 NoWorker.
        private static int FindIdle(WorkRoster roster, bool[] isEligible, int first)
        {
            for (int worker = first; worker < isEligible.Length; worker++)
            {
                if (isEligible[worker] && roster.FindJob(worker) == WorkRoster.NoJob)
                {
                    return worker;
                }
            }

            return WorkRoster.NoWorker;
        }

        private static void RequireArguments(
            WorkRoster roster, int[] fillOrder, int[] suppliers, bool[] isOpen, bool[] isEligible, int[] plan)
        {
            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            if (fillOrder == null)
            {
                throw new ArgumentNullException(nameof(fillOrder));
            }

            RequireLength(suppliers, roster.JobCount, nameof(suppliers));
            RequireLength(isOpen, roster.JobCount, nameof(isOpen));
            RequireLength(isEligible, roster.WorkerCount, nameof(isEligible));
            RequireLength(plan, roster.JobCount, nameof(plan));
        }

        private static void RequireLength(Array values, int count, string name)
        {
            if (values == null)
            {
                throw new ArgumentNullException(name);
            }

            if (values.Length != count)
            {
                throw new ArgumentException("배열의 길이가 장부와 다르다: " + values.Length + " != " + count, name);
            }
        }
    }
}
