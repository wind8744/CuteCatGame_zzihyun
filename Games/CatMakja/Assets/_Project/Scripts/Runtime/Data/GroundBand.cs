using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>바닥 한 구간: 이 y 부터 다음 구간까지 같은 바닥을 깐다.</summary>
    [Serializable]
    public struct GroundBand
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private float _fromY;

        public Sprite Sprite => _sprite;
        public float FromY => _fromY;
    }
}
