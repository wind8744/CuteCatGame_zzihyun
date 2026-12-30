using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 집 꾸미기의 수치: 가구의 목록(타일, 밟는가, 쉴 때의 발의 높이, 가게의 값. 이 번호가 가게의 줄의 순서다), 레시피의 목록(이 순서가 작업대의 줄이다),
    /// 집 확장의 값과 확인이 살아 있는 시간, 첫 아침의 선물(날, 가구, 가방이 찼을 때 놓일 칸), 집의 두 지도(처음 집과 넓힌 집)의 바닥과 비워 두는 칸, 문의 칸.
    /// 지도의 칸은 빌더가 지도에서 옮겨 적는다 (지역이 떠 있지 않아도 안다). 찾는 함수는 선형 탐색이고 할당이 없다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_DecorSettings_New", menuName = "CatGames/CatVillage/Decor Settings")]
    public sealed class DecorSettings : ScriptableObject
    {
        /// <summary>처음 집의 단계.</summary>
        public const int BaseLevel = 0;

        /// <summary>넓힌 집의 단계. 가장 높은 단계다.</summary>
        public const int ExpandedLevel = 1;

        private const int NotFound = -1;

        [SerializeField] private ItemDefinition[] _furniture = new ItemDefinition[0];
        [Tooltip("Tile painted on the Decor layer, same index as the furniture.")]
        [SerializeField] private TileBase[] _tiles = new TileBase[0];
        [Tooltip("True when the cat can walk over it, same index as the furniture.")]
        [SerializeField] private bool[] _walkable = new bool[0];
        [Tooltip("Height of the resting cat's feet inside the cell (0 = bottom, 1 = top), same index as the furniture. 0 on furniture that cannot be walked over.")]
        [SerializeField] private float[] _restFeet = new float[0];
        [Tooltip("Coins at the furniture stall, same index as the furniture. 0 = not sold.")]
        [SerializeField] private int[] _prices = new int[0];
        [SerializeField] private RecipeDefinition[] _recipes = new RecipeDefinition[0];
        [SerializeField, Min(1)] private int _expansionPrice = 5000;
        [Tooltip("Real seconds the second tap of the expansion is waited for.")]
        [SerializeField, Min(0f)] private float _expandConfirmSeconds = 3f;
        [SerializeField] private Sprite _coinIcon;
        [SerializeField] private Sprite _expansionIcon;
        [Tooltip("The furniture a neighbor leaves when this day starts. A save past that day never gets it.")]
        [SerializeField, Min(1)] private int _giftDay = 2;
        [SerializeField] private ItemDefinition _gift;
        [Tooltip("Where the gift is laid when the bag is full. The first open cell in this order.")]
        [SerializeField] private Vector2Int[] _giftCells = new Vector2Int[0];
        [Tooltip("Home map before the expansion. Written by the placeholder world builder from the map.")]
        [SerializeField] private int _mapWidth;
        [SerializeField] private int _mapHeight;
        [SerializeField] private Vector2Int[] _floorCells = new Vector2Int[0];
        [SerializeField] private int _expandedMapWidth;
        [SerializeField] private int _expandedMapHeight;
        [SerializeField] private Vector2Int[] _expandedFloorCells = new Vector2Int[0];
        [Tooltip("Floor cells that never take furniture: the door, the spawns and the cell in front of each facility.")]
        [SerializeField] private Vector2Int[] _keepClearCells = new Vector2Int[0];
        [SerializeField] private int _doorCellX;
        [SerializeField] private int _doorCellY;

        /// <summary>가구의 수 (다섯 배열 가운데 가장 짧은 것의 길이).</summary>
        public int FurnitureCount =>
            Mathf.Min(Mathf.Min(_furniture.Length, _tiles.Length), Mathf.Min(_walkable.Length, Mathf.Min(_restFeet.Length, _prices.Length)));

        /// <summary>가게에서 파는 가구의 수 (값이 1 이상인 것).</summary>
        public int ShopCount
        {
            get
            {
                int count = 0;
                int furnitureCount = FurnitureCount;
                for (int i = 0; i < furnitureCount; i++)
                {
                    if (_prices[i] > 0)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int RecipeCount => _recipes.Length;

        /// <summary>집을 넓히는 값.</summary>
        public int ExpansionPrice => _expansionPrice;

        /// <summary>집 확장의 확인이 살아 있는 실제 시간 (초).</summary>
        public float ExpandConfirmSeconds => _expandConfirmSeconds;

        public Sprite CoinIcon => _coinIcon;

        public Sprite ExpansionIcon => _expansionIcon;

        /// <summary>선물이 오는 날. 이 날이 시작될 때 한 번뿐이다 (날짜가 두 번 받지 않게 한다. 저장에 표시가 없다).</summary>
        public int GiftDay => _giftDay;

        /// <summary>선물로 오는 가구. 비어 있으면 선물이 없다.</summary>
        public ItemDefinition Gift => _gift;

        /// <summary>가방이 찼을 때 선물이 놓일 후보 칸의 수.</summary>
        public int GiftCellCount => _giftCells.Length;

        /// <summary>비워 두는 칸의 수. 두 지도에서 같다.</summary>
        public int KeepClearCellCount => _keepClearCells.Length;

        /// <summary>문(포털)의 칸. 두 지도에서 같다.</summary>
        public Vector2Int DoorCell => new Vector2Int(_doorCellX, _doorCellY);

        /// <summary>index 번째 가구의 아이템. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public ItemDefinition GetFurniture(int index)
        {
            RequireFurniture(index);
            return _furniture[index];
        }

        /// <summary>index 번째 가구의 타일. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public TileBase GetTile(int index)
        {
            RequireFurniture(index);
            return _tiles[index];
        }

        /// <summary>index 번째 가구를 밟을 수 있는가. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsWalkable(int index)
        {
            RequireFurniture(index);
            return _walkable[index];
        }

        /// <summary>
        /// index 번째 가구 위에서 쉬는 고양이의 발이 칸의 아랫변에서 떨어진 높이 (칸). 그림마다 고양이가 얹힌 것으로 보이는 자리가 다르다. 밟지 못하는 가구는 0 이다.
        /// 범위 밖이면 ArgumentOutOfRangeException.
        /// </summary>
        public float GetRestFeet(int index)
        {
            RequireFurniture(index);
            return _restFeet[index];
        }

        /// <summary>index 번째 가구의 가게 값. 0 이면 가게에서 팔지 않는다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetPrice(int index)
        {
            RequireFurniture(index);
            return _prices[index];
        }

        /// <summary>그 id 의 가구의 번호. null, 빈 글자, 모르는 id 는 -1.</summary>
        public int IndexOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return NotFound;
            }

            int count = FurnitureCount;
            for (int i = 0; i < count; i++)
            {
                // 비어 있는 자리는 건너뛴다.
                if (_furniture[i] != null && _furniture[i].Id == itemId)
                {
                    return i;
                }
            }

            return NotFound;
        }

        /// <summary>그 id 가 배치에서 무엇인가: DecorLayout.UnknownItem (가구가 아니다), WalkableItem, BlockingItem.</summary>
        public int GetPlacement(string itemId)
        {
            int index = IndexOf(itemId);
            if (index == NotFound)
            {
                return DecorLayout.UnknownItem;
            }

            return _walkable[index] ? DecorLayout.WalkableItem : DecorLayout.BlockingItem;
        }

        /// <summary>값이 있는 가구 가운데 shopRow 번째의 번호 (번호 순서). 범위 밖이면 -1.</summary>
        public int GetShopFurniture(int shopRow)
        {
            if (shopRow < 0)
            {
                return NotFound;
            }

            int row = 0;
            int count = FurnitureCount;
            for (int i = 0; i < count; i++)
            {
                if (_prices[i] <= 0)
                {
                    continue;
                }

                if (row == shopRow)
                {
                    return i;
                }

                row++;
            }

            return NotFound;
        }

        /// <summary>index 번째 레시피. 범위 밖이면 ArgumentOutOfRangeException. 비어 있는 자리면 null.</summary>
        public RecipeDefinition GetRecipe(int index)
        {
            if (index < 0 || index >= _recipes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _recipes[index];
        }

        /// <summary>그 단계의 집의 지도의 너비. level 이 0 이하면 처음 집, 아니면 넓힌 집이다.</summary>
        public int GetMapWidth(int level)
        {
            return level <= BaseLevel ? _mapWidth : _expandedMapWidth;
        }

        /// <summary>그 단계의 집의 지도의 높이.</summary>
        public int GetMapHeight(int level)
        {
            return level <= BaseLevel ? _mapHeight : _expandedMapHeight;
        }

        /// <summary>그 단계의 집의 바닥(걸을 수 있는 칸)의 수.</summary>
        public int GetFloorCellCount(int level)
        {
            return GetFloorCells(level).Length;
        }

        /// <summary>그 단계의 집의 index 번째 바닥. 순서는 빌더가 지도를 훑은 순서다.</summary>
        public Vector2Int GetFloorCell(int level, int index)
        {
            return GetFloorCells(level)[index];
        }

        /// <summary>index 번째 비워 두는 칸.</summary>
        public Vector2Int GetKeepClearCell(int index)
        {
            return _keepClearCells[index];
        }

        /// <summary>선물이 놓일 index 번째 후보 칸. 앞의 것부터 본다.</summary>
        public Vector2Int GetGiftCell(int index)
        {
            return _giftCells[index];
        }

        private Vector2Int[] GetFloorCells(int level)
        {
            return level <= BaseLevel ? _floorCells : _expandedFloorCells;
        }

        private void RequireFurniture(int index)
        {
            if (index < 0 || index >= FurnitureCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
