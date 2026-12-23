using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>안내 손이 보일 것: 어디에 대고 어느 쪽으로 당기나 (u).</summary>
    internal readonly struct PullGuide
    {
        public PullGuide(Vector2 from, Vector2 pull)
        {
            IsShown = true;
            From = from;
            Pull = pull;
        }

        public bool IsShown { get; }
        public Vector2 From { get; }
        public Vector2 Pull { get; }
    }
}
