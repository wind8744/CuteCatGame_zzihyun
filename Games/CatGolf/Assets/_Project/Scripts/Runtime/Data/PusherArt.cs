using System;
using UnityEngine;

namespace CatGames.CatGolf.Data
{
    /// <summary>공을 보내는 고양이(나비, 까미) 하나의 둘레에 그리는 것.</summary>
    [Serializable]
    public struct PusherArt
    {
        [Tooltip("Points up. The marks on the floor where the ball is sent.")]
        [SerializeField] private Sprite _print;
        [Tooltip("A ring of radius 0.5 u. Scaled to where the paw reaches.")]
        [SerializeField] private Sprite _ring;
        [Tooltip("Under the feet.")]
        [SerializeField] private Sprite _cushion;

        public Sprite Print => _print;
        public Sprite Ring => _ring;
        public Sprite Cushion => _cushion;
    }
}
