using System;
using UnityEngine;

namespace CatGames.CatGolf.Data
{
    /// <summary>상자 하나의 그림 세 장. 피벗과 크기가 같아 같은 자리에 겹친다.</summary>
    [Serializable]
    public struct BoxArt
    {
        [SerializeField] private Sprite _still;
        [Tooltip("One frame while something goes in or out.")]
        [SerializeField] private Sprite _bump;
        [Tooltip("The front side only. Drawn over the cat and the ball so that they look like they are inside.")]
        [SerializeField] private Sprite _front;

        public Sprite Still => _still;
        public Sprite Bump => _bump;
        public Sprite Front => _front;
    }
}
