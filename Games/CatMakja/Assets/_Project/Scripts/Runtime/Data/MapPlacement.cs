using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>맵에 놓인 그림 하나 (장식. 충돌이 없으므로 벽에 붙이거나 바닥에 깐다).</summary>
    [Serializable]
    public struct MapPlacement
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private Vector2 _position;
        [SerializeField] private PlacementLayer _layer;

        // OnWall 만 쓴다: 붙은 벽의 밑동 y
        [SerializeField] private float _wallY;

        public Sprite Sprite => _sprite;
        public Vector2 Position => _position;
        public PlacementLayer Layer => _layer;
        public float WallY => _wallY;
    }
}
