using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>몸무게에 따라 다른 느낌 수치 하나: 가장 가벼운 고양이의 값과 가장 무거운 고양이의 값. 사이는 고르게 섞는다.</summary>
    [Serializable]
    public struct WeightRange
    {
        [SerializeField] private float _light;
        [SerializeField] private float _heavy;

        public WeightRange(float light, float heavy)
        {
            _light = light;
            _heavy = heavy;
        }

        /// <summary>heaviness 는 0(가벼움)..1(무거움)이다.</summary>
        public float At(float heaviness)
        {
            return _light + (_heavy - _light) * heaviness;
        }
    }
}
