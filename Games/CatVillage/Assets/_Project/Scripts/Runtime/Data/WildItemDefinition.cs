using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>물고기나 채집물 하나: 가방에 들어오는 아이템, 나는 계절, 나는 지역, 고를 때의 무게.</summary>
    [CreateAssetMenu(fileName = "SO_Wild_New", menuName = "CatGames/CatVillage/Wild Item Definition")]
    public sealed class WildItemDefinition : ScriptableObject
    {
        [SerializeField] private ItemDefinition _item;
        [Tooltip("Optional picture for a forage spot, drawn for the ground and placed as it is. Empty: the bag icon is shrunk instead.")]
        [SerializeField] private Sprite _groundSprite;
        [Tooltip("Seasons in which this can be found, indexed by Season (Spring, Summer, Autumn, Winter).")]
        [SerializeField] private bool[] _inSeason = { true, true, true, true };
        [Tooltip("Region id where this is found. Empty means every region.")]
        [SerializeField] private string _regionId = "";
        [SerializeField, Min(1)] private int _weight = 1;

        /// <summary>잡거나 주우면 가방에 들어오는 아이템.</summary>
        public ItemDefinition Item => _item;

        /// <summary>땅에 난 모습. 땅에 놓이는 크기로 따로 그린 것이라 줄이지 않고 그대로 놓는다 (M11c S22b). 없으면 null 이고 가방 아이콘을 줄여 놓는다.</summary>
        public Sprite GroundSprite => _groundSprite;

        /// <summary>이것이 나는 지역의 id. 빈 글자면 어디서나 난다.</summary>
        public string RegionId => _regionId;

        /// <summary>같은 자리의 후보들 사이에서 고를 때의 무게.</summary>
        public int Weight => _weight;

        /// <summary>그 계절에 나면 true. 배열에 그 자리가 없으면 false.</summary>
        public bool IsInSeason(Season season)
        {
            int index = (int)season;
            return _inSeason != null && index >= 0 && index < _inSeason.Length && _inSeason[index];
        }

        /// <summary>그 지역에서 나면 true. 지역이 정해지지 않은 것은 어느 지역에서나 난다.</summary>
        public bool IsFoundIn(string regionId)
        {
            return string.IsNullOrEmpty(_regionId) || string.Equals(_regionId, regionId, StringComparison.Ordinal);
        }
    }
}
