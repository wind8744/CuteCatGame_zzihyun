using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 낚시와 채집의 수치와 표. 무엇이 나고 잡히는지는 전부 날짜에서 나온다 (DailyRoll). 저장되는 난수 상태가 없다.
    /// 고르는 함수는 할당이 없고 아무것도 바꾸지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_WildSettings_New", menuName = "CatGames/CatVillage/Wild Settings")]
    public sealed class WildSettings : ScriptableObject
    {
        // 주사위의 자리. 채집 자리 i 의 "났는가"는 i × 2, "무엇이"는 i × 2 + 1 이다.
        // 낚시는 FishSlotBase + 분 × 2 가 기다림, 거기에 1 을 더한 것이 물고기다. 채집 자리가 500 곳 미만이어야 둘이 겹치지 않는다.
        private const int SlotsPerRoll = 2;
        private const int PickSlotOffset = 1;
        private const int FishSlotBase = 1000;

        // 주사위와 확률의 눈금. 기다림의 주사위는 0 이상 이 값 미만이고, 가장 큰 값(99)이 가장 긴 기다림이다.
        private const int PercentScale = 100;
        private const float LastRoll = PercentScale - 1;

        [SerializeField] private int _seed;
        [SerializeField, Range(0, 100)] private int _forageAppearPercent = 60;
        [SerializeField] private WildItemDefinition[] _forageItems = new WildItemDefinition[0];
        [Tooltip("Forage spots: region id and cell, same index in both arrays.")]
        [SerializeField] private string[] _forageRegionIds = new string[0];
        [SerializeField] private Vector2Int[] _forageCells = new Vector2Int[0];
        [Tooltip("Forage spot cells on the map before it was widened (M10b S4g), same index as Forage Cells. Old saves are moved by this.")]
        [SerializeField] private Vector2Int[] _foragePreviousCells = new Vector2Int[0];
        [SerializeField] private WildItemDefinition[] _fish = new WildItemDefinition[0];
        [SerializeField, Min(0.1f)] private float _minWaitSeconds = 4f;
        [SerializeField, Min(0.1f)] private float _maxWaitSeconds = 10f;
        [SerializeField, Min(0.1f)] private float _biteSeconds = 1.2f;
        [SerializeField, Range(1, 100)] private int _rainWaitPercent = 75;

        /// <summary>입질까지의 가장 긴 기다림 (초). 어떤 날씨의 기다림도 이 값 이하다.</summary>
        public float MaxWaitSeconds => Mathf.Max(_maxWaitSeconds, _minWaitSeconds);

        /// <summary>입질이 이어지는 초. 이 안에 당기면 잡는다.</summary>
        public float BiteSeconds => _biteSeconds;

        /// <summary>채집 자리의 수. 자리의 번호가 주사위의 입력이다.</summary>
        public int ForageSpotCount => Mathf.Min(_forageRegionIds.Length, _forageCells.Length);

        /// <summary>index 번째 채집 자리의 지역 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetForageRegionId(int index)
        {
            if (index < 0 || index >= ForageSpotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _forageRegionIds[index];
        }

        /// <summary>index 번째 채집 자리의 칸. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetForageCell(int index)
        {
            if (index < 0 || index >= ForageSpotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _forageCells[index];
        }

        /// <summary>그 지역의 그 칸이 채집 자리면 true 와 자리의 번호. 아니면 false 와 -1.</summary>
        public bool TryFindForageSpot(string regionId, Vector2Int cell, out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(regionId))
            {
                return false;
            }

            int count = ForageSpotCount;
            for (int i = 0; i < count; i++)
            {
                if (_forageCells[i] == cell && string.Equals(_forageRegionIds[i], regionId, StringComparison.Ordinal))
                {
                    index = i;
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 지역의 예전 지도의 자리 칸이면 true 와 같은 번호의 지금 칸. 아니면 false. 할당이 없다.</summary>
        public bool TryGetMovedForageSpot(string regionId, Vector2Int previousCell, out Vector2Int cell)
        {
            cell = previousCell;
            if (string.IsNullOrEmpty(regionId))
            {
                return false;
            }

            int count = Mathf.Min(ForageSpotCount, _foragePreviousCells.Length);
            for (int i = 0; i < count; i++)
            {
                if (_foragePreviousCells[i] == previousCell && string.Equals(_forageRegionIds[i], regionId, StringComparison.Ordinal))
                {
                    cell = _forageCells[i];
                    return true;
                }
            }

            return false;
        }

        /// <summary>그날 그 자리에 난 채집물의 아이템. 나지 않았거나 자리의 번호가 범위 밖이면 null. 주웠는지는 모른다.</summary>
        public ItemDefinition GetForageItem(int spotIndex, int day, Season season)
        {
            WildItemDefinition picked = GetForage(spotIndex, day, season);
            return picked != null ? picked.Item : null;
        }

        /// <summary>그날 그 자리에 난 채집물 (아이템과 땅에 난 모습). 나지 않았거나 자리의 번호가 범위 밖이면 null. 주웠는지는 모른다.</summary>
        public WildItemDefinition GetForage(int spotIndex, int day, Season season)
        {
            if (spotIndex < 0 || spotIndex >= ForageSpotCount)
            {
                return null;
            }

            int slot = spotIndex * SlotsPerRoll;
            if (DailyRoll.Roll(day, slot, _seed, PercentScale) >= _forageAppearPercent)
            {
                return null;
            }

            return Pick(_forageItems, _forageRegionIds[spotIndex], season, day, slot + PickSlotOffset);
        }

        /// <summary>그 아이템의 채집물이나 물고기 정의 (나는 계절과 지역). 들에서 나지 않는 아이템이면 false. 아무것도 바꾸지 않고 할당이 없다.</summary>
        public bool TryFindWild(string itemId, out WildItemDefinition wild, out bool isFish)
        {
            isFish = false;
            if (TryFind(_forageItems, itemId, out wild))
            {
                return true;
            }

            isFish = TryFind(_fish, itemId, out wild);
            return isFish;
        }

        /// <summary>
        /// 그날 그 분에 그 지역에서 던지면 잡히는 물고기. 후보가 없으면 null.
        /// 물 칸을 모른다: 어디서나 나는 물고기는 물이 없는 지역의 id 에도 후보다. 던질 수 있는 곳은 부르는 쪽이 가린다.
        /// </summary>
        public ItemDefinition PickFish(string regionId, Season season, int day, int minuteOfDay)
        {
            WildItemDefinition picked = Pick(_fish, regionId, season, day, GetFishSlot(minuteOfDay) + PickSlotOffset);
            return picked != null ? picked.Item : null;
        }

        /// <summary>그날 그 분에 던졌을 때 입질까지의 기다림 (초). 비 오는 날은 짧다. 눈과 맑음은 같다.</summary>
        public float GetWaitSeconds(int day, int minuteOfDay, Weather weather)
        {
            int roll = DailyRoll.Roll(day, GetFishSlot(minuteOfDay), _seed, PercentScale);
            float seconds = _minWaitSeconds + (MaxWaitSeconds - _minWaitSeconds) * roll / LastRoll;
            if (weather == Weather.Rain)
            {
                seconds = seconds * _rainWaitPercent / PercentScale;
            }

            return seconds;
        }

        private static bool TryFind(WildItemDefinition[] candidates, string itemId, out WildItemDefinition found)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                WildItemDefinition candidate = candidates[i];
                if (candidate != null && candidate.Item != null && string.Equals(candidate.Item.Id, itemId, StringComparison.Ordinal))
                {
                    found = candidate;
                    return true;
                }
            }

            found = null;
            return false;
        }

        private static int GetFishSlot(int minuteOfDay)
        {
            return FishSlotBase + minuteOfDay * SlotsPerRoll;
        }

        // 후보(그 계절, 그 지역의 것)들 가운데 하나를 무게대로 고른다. 목록을 두 번 훑는다 (무게의 합, 고르기). 임시 목록을 만들지 않는다.
        private WildItemDefinition Pick(WildItemDefinition[] candidates, string regionId, Season season, int day, int slot)
        {
            int total = 0;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (IsCandidate(candidates[i], regionId, season))
                {
                    total += candidates[i].Weight;
                }
            }

            if (total < 1)
            {
                return null;
            }

            int roll = DailyRoll.Roll(day, slot, _seed, total);
            for (int i = 0; i < candidates.Length; i++)
            {
                if (!IsCandidate(candidates[i], regionId, season))
                {
                    continue;
                }

                if (roll < candidates[i].Weight)
                {
                    return candidates[i];
                }

                roll -= candidates[i].Weight;
            }

            return null;
        }

        private static bool IsCandidate(WildItemDefinition candidate, string regionId, Season season)
        {
            return candidate != null && candidate.Item != null && candidate.IsInSeason(season)
                && candidate.IsFoundIn(regionId);
        }
    }
}
