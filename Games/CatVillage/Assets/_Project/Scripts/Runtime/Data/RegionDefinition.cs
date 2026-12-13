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
        [Tooltip("Soil cells of an earlier map. Each moved to the cell at the same index of Moved Soil To. Used only to load saves made before the map changed.")]
        [SerializeField] private Vector2Int[] _movedSoilFrom = new Vector2Int[0];
        [Tooltip("Where each cell of Moved Soil From is now. Same length as Moved Soil From.")]
        [SerializeField] private Vector2Int[] _movedSoilTo = new Vector2Int[0];
        [Tooltip("Larger variant of the prefab with the same cell coordinates. Null when the region cannot be expanded.")]
        [SerializeField] private Region _expandedPrefab;
        [Header("Map")]
        [Tooltip("Key of the region name in the GameText table. Shown on the map card.")]
        [SerializeField] private string _nameKey;
        [Tooltip("Cell of the card on the map layout grid. x grows to the right, y grows upward.")]
        [SerializeField] private Vector2Int _mapCell;
        [Tooltip("Small picture of the region shown on the map card. Painted by the placeholder world builder from the region map.")]
        [SerializeField] private Sprite _mapPicture;
        [Tooltip("Spawn point where the cat stands after jumping to this region from the map (the region entrance).")]
        [SerializeField] private string _mapSpawnId;

        public string Id => _id;

        public string DisplayName => _displayName;

        public Region Prefab => _prefab;

        /// <summary>같은 칸 좌표의 넓힌 프리팹. 넓힐 수 없는 지역이면 null.</summary>
        public Region ExpandedPrefab => _expandedPrefab;

        /// <summary>지역 이름의 표 키 (GameText). 지도의 카드에 쓴다.</summary>
        public string NameKey => _nameKey;

        /// <summary>지도에서 카드가 놓이는 칸. x 는 오른쪽, y 는 위로 는다.</summary>
        public Vector2Int MapCell => _mapCell;

        /// <summary>지도의 카드에 보이는 작은 지역 그림.</summary>
        public Sprite MapPicture => _mapPicture;

        /// <summary>지도로 이 지역에 건너왔을 때 서는 스폰 지점 (지역의 입구).</summary>
        public string MapSpawnId => _mapSpawnId;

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

        /// <summary>
        /// 예전 지도의 흙 칸이 지금 지도의 어느 흙 칸으로 옮겨졌는지. 지도를 넓히기 전의 저장을 읽을 때만 쓴다 (M10b S4g).
        /// 옮겨진 칸이 아니면 false. 할당이 없다.
        /// </summary>
        public bool TryGetMovedSoil(Vector2Int previousCell, out Vector2Int cell)
        {
            int count = Mathf.Min(_movedSoilFrom.Length, _movedSoilTo.Length);
            for (int i = 0; i < count; i++)
            {
                if (_movedSoilFrom[i] == previousCell)
                {
                    cell = _movedSoilTo[i];
                    return true;
                }
            }

            cell = previousCell;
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
