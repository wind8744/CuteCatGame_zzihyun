using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 타이틀에서 시작한 새 게임의 첫 자리와, 전에 살던 고양이가 밭에 남긴 작물 (M10f S2). 이어하기와 게임 씬을 바로 여는 길에는 쓰이지 않는다.
    /// 시작 지역을 비우면 월드의 시작 지점(WorldDefinition)에서 시작하고, 작물이나 그 지역을 비우면 남은 작물이 없다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_NewGameSettings_New", menuName = "CatGames/CatVillage/New Game Settings")]
    public sealed class NewGameSettings : ScriptableObject
    {
        [Tooltip("Region where a new game from the title starts. Leave empty to use the world's start region and spawn.")]
        [SerializeField] private RegionDefinition _startRegion;
        [Tooltip("Cell of that region where the cat stands. If it cannot be walked, the nearest walkable cell is used.")]
        [SerializeField] private Vector2Int _startCell;
        [Tooltip("Region of the leftover crops. Leave empty for a bare field.")]
        [SerializeField] private RegionDefinition _cropRegion;
        [Tooltip("The leftover crop. It is fully grown on the first morning.")]
        [SerializeField] private CropDefinition _crop;
        [Tooltip("Cells of the leftover crops. Each must be soil that is open from the start.")]
        [SerializeField] private Vector2Int[] _cropCells = Array.Empty<Vector2Int>();

        /// <summary>새 게임이 시작하는 지역. null 이면 월드의 시작 지점이다.</summary>
        public RegionDefinition StartRegion => _startRegion;

        /// <summary>그 지역에서 고양이가 서는 칸.</summary>
        public Vector2Int StartCell => _startCell;

        /// <summary>남은 작물이 있는 지역. null 이면 남은 작물이 없다.</summary>
        public RegionDefinition CropRegion => _cropRegion;

        /// <summary>남은 작물. 다 자라 있다. null 이면 남은 작물이 없다.</summary>
        public CropDefinition Crop => _crop;

        /// <summary>남은 작물의 칸 수.</summary>
        public int CropCellCount => _cropCells.Length;

        /// <summary>index 번째 남은 작물의 칸.</summary>
        public Vector2Int GetCropCell(int index)
        {
            return _cropCells[index];
        }
    }
}
