using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>트윈의 한 순간: 그림의 자식 Transform 에 줄 자리(유닛), 크기, z 회전(도). 쉬는 자세는 (0,0), (1,1), 0 이다.</summary>
    public readonly struct CatTweenFrame
    {
        public CatTweenFrame(Vector2 offset, Vector2 scale, float angle)
        {
            Offset = offset;
            Scale = scale;
            Angle = angle;
        }

        /// <summary>쉬는 자세.</summary>
        public static CatTweenFrame Rest => new CatTweenFrame(Vector2.zero, Vector2.one, 0f);

        /// <summary>발바닥에서 그림을 옮기는 거리 (유닛).</summary>
        public Vector2 Offset { get; }

        /// <summary>발바닥을 중심으로 한 크기.</summary>
        public Vector2 Scale { get; }

        /// <summary>발바닥을 중심으로 한 z 회전 (도).</summary>
        public float Angle { get; }
    }
}
