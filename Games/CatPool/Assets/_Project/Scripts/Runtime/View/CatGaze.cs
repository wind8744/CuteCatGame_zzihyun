using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>앉은 고양이가 지금 보는 데와 고개를 뺀 만큼 (1 이면 다 뺐고, 음수면 구멍 속을 내려다본다).</summary>
    internal readonly struct CatGaze
    {
        public CatGaze(Vector2 target, float crane)
        {
            Target = target;
            Crane = crane;
            HasTarget = true;
        }

        public Vector2 Target { get; }
        public float Crane { get; }
        public bool HasTarget { get; }
    }
}
