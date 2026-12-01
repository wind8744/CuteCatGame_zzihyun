using UnityEngine;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Data
{
    /// <summary>지역 하나의 정의. 지역의 실제 내용은 프리팹에 있다.</summary>
    [CreateAssetMenu(fileName = "SO_Region_New", menuName = "CatGames/CatVillage/Region Definition")]
    public sealed class RegionDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Region _prefab;
        [SerializeField] private bool _isIndoor;
        [Tooltip("Cells that can be farmed. Written by the placeholder world builder from the soil tiles of the map.")]
        [SerializeField] private Vector2Int[] _soilCells = new Vector2Int[0];
        [Tooltip("Water cells that can be fished. Written by the placeholder world builder from the water tiles of the map.")]
        [SerializeField] private Vector2Int[] _waterCells = new Vector2Int[0];
        [Tooltip("Larger variant of the prefab with the same cell coordinates. Null when the region cannot be expanded.")]
        [SerializeField] private Region _expandedPrefab;

        public string Id => _id;

        public string DisplayName => _displayName;

        public Region Prefab => _prefab;

        /// <summary>같은 칸 좌표의 넓힌 프리팹. 넓힐 수 없는 지역이면 null.</summary>
        public Region ExpandedPrefab => _expandedPrefab;

        /// <summary>실내 지역이면 true. 실내는 시간과 무관한 고정 조명을 쓴다.</summary>
        public bool IsIndoor => _isIndoor;

        /// <summary>이 지역에서 농사를 지을 수 있는 칸의 수.</summary>
        public int SoilCellCount => _soilCells.Length;

        /// <summary>이 지역에서 낚시할 수 있는 물 칸의 수.</summary>
        public int WaterCellCount => _waterCells.Length;

        /// <summary>index 번째 흙 칸. 순서는 빌더가 지도를 훑은 순서다.</summary>
        public Vector2Int GetSoilCell(int index)
        {
            return _soilCells[index];
        }

        /// <summary>이 지역에서 농사를 지을 수 있는 칸(빌더 지도의 흙)이면 true.</summary>
        public bool IsSoil(Vector2Int cell)
        {
            // 흙은 지역마다 18칸 이하라 선형 탐색으로 충분하다. 할당이 없다.
            for (int i = 0; i < _soilCells.Length; i++)
            {
                if (_soilCells[i] == cell)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>index 번째 물 칸. 순서는 빌더가 지도를 훑은 순서다.</summary>
        public Vector2Int GetWaterCell(int index)
        {
            return _waterCells[index];
        }

        /// <summary>이 지역에서 낚시할 수 있는 칸(빌더 지도의 물)이면 true.</summary>
        public bool IsWater(Vector2Int cell)
        {
            // 물은 지역마다 12칸 이하라 선형 탐색으로 충분하다. 할당이 없다.
            for (int i = 0; i < _waterCells.Length; i++)
            {
                if (_waterCells[i] == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
