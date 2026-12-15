using UnityEngine;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Data
{
    /// <summary>지역 하나의 정의. 지역의 실제 내용은 프리팹에 있다.</summary>
    [CreateAssetMenu(fileName = "SO_Region_New", menuName = "CatGames/CatVillage/Region Definition")]
    public sealed class RegionDefinition : ScriptableObject
    {
        /// <summary>GetSoilLevel 이 흙이 아닌 칸에 답하는 값.</summary>
        public const int NotSoil = -1;

        /// <summary>처음부터 열려 있는 흙의 단계. 넓히면 열리는 칸은 이 다음 단계부터다.</summary>
        public const int BaseSoilLevel = 0;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Region _prefab;
        [SerializeField] private bool _isIndoor;
        [Tooltip("Cells that can be farmed from the start (field level 0). Written by the placeholder world builder from the soil tiles of the map.")]
        [SerializeField] private Vector2Int[] _soilCells = new Vector2Int[0];
        [Tooltip("Cells that become soil when the field is expanded. Sorted by the level that opens them. Written by the placeholder world builder.")]
        [SerializeField] private Vector2Int[] _expansionSoilCells = new Vector2Int[0];
        [Tooltip("Field level (1 or more) that opens each cell of Expansion Soil Cells. Same length, ascending.")]
        [SerializeField] private int[] _expansionSoilLevels = new int[0];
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

        /// <summary>이 지역에서 낚시할 수 있는 물 칸의 수.</summary>
        public int WaterCellCount => _waterCells.Length;

        /// <summary>밭을 끝까지 넓혔을 때의 단계. 넓어지는 흙이 없는 지역이면 0.</summary>
        public int MaxSoilLevel
        {
            get
            {
                // 넓어지는 칸은 단계의 오름차순이라 마지막 것이 가장 높다.
                int count = ExpansionSoilCount;
                return count == 0 ? BaseSoilLevel : _expansionSoilLevels[count - 1];
            }
        }

        // 나란한 두 배열 가운데 짧은 쪽까지만 읽는다 (손으로 고친 에셋이 어긋나도 범위를 넘지 않는다).
        private int ExpansionSoilCount => Mathf.Min(_expansionSoilCells.Length, _expansionSoilLevels.Length);

        /// <summary>
        /// 밭이 그 단계일 때 이 지역에서 농사를 지을 수 있는 칸의 수. GetSoilCell 의 앞에서부터 이 수만큼이 그 단계에 열린 칸이다.
        /// 끝 단계(MaxSoilLevel) 이상을 주면 모든 단계의 칸이다. 할당이 없다.
        /// </summary>
        public int GetSoilCellCount(int level)
        {
            int count = _soilCells.Length;
            int expansionCount = ExpansionSoilCount;
            for (int i = 0; i < expansionCount && _expansionSoilLevels[i] <= level; i++)
            {
                count++;
            }

            return count;
        }

        /// <summary>
        /// index 번째 흙 칸 (모든 단계). 처음부터 열린 칸이 빌더가 지도를 훑은 순서로 먼저 오고, 넓어지는 칸이 열리는 단계의 오름차순으로 뒤따른다.
        /// </summary>
        public Vector2Int GetSoilCell(int index)
        {
            int baseCount = _soilCells.Length;
            return index < baseCount ? _soilCells[index] : _expansionSoilCells[index - baseCount];
        }

        /// <summary>
        /// 그 칸이 흙으로 열리는 밭의 단계: 처음부터 흙이면 0, 넓히면 열리는 칸이면 1 이상, 어느 단계에도 흙이 아니면 NotSoil.
        /// 흙은 지역마다 40칸 이하라 선형 탐색으로 충분하다. 할당이 없다.
        /// </summary>
        public int GetSoilLevel(Vector2Int cell)
        {
            for (int i = 0; i < _soilCells.Length; i++)
            {
                if (_soilCells[i] == cell)
                {
                    return BaseSoilLevel;
                }
            }

            int expansionCount = ExpansionSoilCount;
            for (int i = 0; i < expansionCount; i++)
            {
                if (_expansionSoilCells[i] == cell)
                {
                    return _expansionSoilLevels[i];
                }
            }

            return NotSoil;
        }

        /// <summary>밭이 그 단계일 때 이 지역에서 농사를 지을 수 있는 칸이면 true. 아직 열리지 않은 칸은 흙이 아니다.</summary>
        public bool IsSoil(Vector2Int cell, int level)
        {
            int required = GetSoilLevel(cell);
            return required != NotSoil && required <= level;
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
