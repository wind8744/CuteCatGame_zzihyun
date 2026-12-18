using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 일꾼의 수치: 맡길 수 있는 호감도, 일꾼이 될 주민의 목록 (이 순서가 창의 버튼 열이다), 일의 목록과 일당 (이 순서가 하루치의 순서다),
    /// 빈 자리를 채우는 순서 (이 순서가 창의 줄이다. 하루치의 순서와 다른 데이터다), 받는 상자의 상한, 채집 일꾼의 하루치. 하루치는 전부 날짜에서 나온다 (저장되는 난수 상태가 없다). 고르는 함수는 할당이 없고 아무것도 바꾸지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_WorkSettings_New", menuName = "CatGames/CatVillage/Work Settings")]
    public sealed class WorkSettings : ScriptableObject
    {
        // 저장 파일에 들어가는 일의 id. 한번 정하면 바꾸지 않는다.
        private const string WaterJobId = "Water";
        private const string RanchJobId = "Ranch";
        private const string GatherJobId = "Gather";
        private const string AtelierJobId = "Atelier";

        private const int NotFound = -1;

        [SerializeField, Min(0)] private int _minFriendshipLevel = 2;
        [SerializeField] private ResidentDefinition[] _workers = new ResidentDefinition[0];
        [Tooltip("Jobs and the wage of each, same index in both arrays.")]
        [SerializeField] private WorkJob[] _jobs = new WorkJob[0];
        [SerializeField] private int[] _wages = new int[0];
        [Tooltip("Every job once, in the order empty jobs are filled. The board shows its rows in this order, so a fill goes top to bottom. Not the order of a day's work (that is Jobs).")]
        [SerializeField] private WorkJob[] _fillOrder = new WorkJob[0];
        [SerializeField, Min(0)] private int _crateCapacity = 60;
        [SerializeField] private WildSettings _wild;
        [Tooltip("Ponds the gatherer fishes in, taken in turn.")]
        [SerializeField] private string[] _fishRegionIds = new string[0];
        [SerializeField, Min(0)] private int _fishPerDay = 6;
        [SerializeField, Min(0)] private int _firstFishMinute = 420;
        [SerializeField, Min(1)] private int _fishMinuteStep = 120;
        [SerializeField, Min(0)] private int _forageSpotCount = 4;

        /// <summary>일을 맡길 수 있는 호감도의 가장 낮은 단계.</summary>
        public int MinFriendshipLevel => _minFriendshipLevel;

        /// <summary>일꾼이 될 수 있는 주민의 수.</summary>
        public int WorkerCount => _workers.Length;

        /// <summary>일의 수 (두 배열 가운데 짧은 쪽).</summary>
        public int JobCount => Mathf.Min(_jobs.Length, _wages.Length);

        /// <summary>받는 상자에 들어가는 아이템의 수.</summary>
        public int CrateCapacity => _crateCapacity;

        /// <summary>채집 일꾼의 하루치 자리의 수 (물고기의 수 + 채집 자리의 수). 표가 비어 있으면 그 몫은 0 이다.</summary>
        public int GatherSlotCount => FishCount + SpotCount;

        // 물고기의 몫. 표나 연못이 없으면 0 이다.
        private int FishCount => _wild == null || _fishRegionIds.Length == 0 ? 0 : _fishPerDay;

        // 채집의 몫. 표에 있는 자리보다 많이 세지 않는다.
        private int SpotCount => _wild == null ? 0 : Mathf.Min(_forageSpotCount, _wild.ForageSpotCount);

        /// <summary>index 번째 주민의 id. 비어 있는 자리면 빈 글자. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetWorkerId(int index)
        {
            if (index < 0 || index >= WorkerCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _workers[index] != null ? _workers[index].Id : string.Empty;
        }

        /// <summary>index 번째 일의 종류. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public WorkJob GetJob(int index)
        {
            RequireJob(index);
            return _jobs[index];
        }

        /// <summary>index 번째 일의 일당 (0 이상). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetWage(int index)
        {
            RequireJob(index);
            return Mathf.Max(0, _wages[index]);
        }

        /// <summary>index 번째 일의 id. 저장 파일에 들어간다 ("Water", "Ranch", "Gather", "Atelier"). 모르는 종류면 빈 글자. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetJobId(int index)
        {
            switch (GetJob(index))
            {
                case WorkJob.Water:
                    return WaterJobId;
                case WorkJob.Ranch:
                    return RanchJobId;
                case WorkJob.Gather:
                    return GatherJobId;
                case WorkJob.Atelier:
                    return AtelierJobId;
                default:
                    return string.Empty;
            }
        }

        /// <summary>그 종류의 일의 번호. 목록에 없으면 -1.</summary>
        public int IndexOfJob(WorkJob job)
        {
            int count = JobCount;
            for (int i = 0; i < count; i++)
            {
                if (_jobs[i] == job)
                {
                    return i;
                }
            }

            return NotFound;
        }

        /// <summary>
        /// 빈 자리를 채우는 순서의 order 번째 일의 번호 (GetJob 의 번호다). 창의 order 번째 줄도 이 일이다.
        /// 순서는 일마다 한 번씩이다 (빌더가 지킨다). 목록에 없는 일이거나 범위 밖이면 -1.
        /// </summary>
        public int GetFillJob(int order)
        {
            return order < 0 || order >= _fillOrder.Length ? NotFound : IndexOfJob(_fillOrder[order]);
        }

        /// <summary>
        /// 그 일에 재료를 대는 일의 번호. 공방의 일은 목장 일꾼이 상자에 가져온 것만 넣으므로 동물 돌보기다. 대는 일이 없으면 -1. 범위 밖이면 ArgumentOutOfRangeException.
        /// </summary>
        public int GetSupplierJob(int index)
        {
            return GetJob(index) == WorkJob.Atelier ? IndexOfJob(WorkJob.Ranch) : NotFound;
        }

        /// <summary>
        /// 그날 채집 일꾼이 그 자리에서 가져오는 것. 앞의 자리들은 물고기 (연못을 번갈아, 정해진 분에 던진 것과 같다), 뒤의 자리들은 채집 자리 0 부터의 그날 것이다.
        /// 나지 않았거나 후보가 없거나 자리가 범위 밖이면 null.
        /// </summary>
        public ItemDefinition GetGatherItem(int slot, int day, Season season)
        {
            if (slot < 0 || slot >= GatherSlotCount)
            {
                return null;
            }

            int fishCount = FishCount;
            if (slot < fishCount)
            {
                // 분은 주사위의 입력일 뿐이다. 그 시각에 일어나는 일은 없다.
                string regionId = _fishRegionIds[slot % _fishRegionIds.Length];
                int minute = _firstFishMinute + slot * _fishMinuteStep;
                return _wild.PickFish(regionId, season, day, minute);
            }

            return _wild.GetForageItem(slot - fishCount, day, season);
        }

        private void RequireJob(int index)
        {
            if (index < 0 || index >= JobCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
