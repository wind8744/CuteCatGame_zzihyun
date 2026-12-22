using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CatGames.CatVillage.Audio
{
    /// <summary>바닥 타일 하나를 밟을 때의 걸음 소리.</summary>
    [Serializable]
    public struct FloorSound
    {
        [SerializeField] private TileBase _tile;
        [SerializeField] private SoundId _step;

        public TileBase Tile => _tile;

        public SoundId Step => _step;
    }
}
