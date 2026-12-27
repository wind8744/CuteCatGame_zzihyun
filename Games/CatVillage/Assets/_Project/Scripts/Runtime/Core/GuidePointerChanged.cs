using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 안내가 가리킬 곳이 바뀌었다 (M10f S3). 움직이는 대상(이웃)은 설정의 거리만큼 옮겨 갔을 때마다 다시 온다.
    /// 언제 보일지(처음 몇 초, 막혔을 때)와 화면의 어디에 그릴지는 듣는 쪽이 정한다.
    /// </summary>
    public readonly struct GuidePointerChanged
    {
        public GuidePointerChanged(bool hasTarget, Vector3 position, float top, bool isExit, bool isMuted, int step)
        {
            HasTarget = hasTarget;
            Position = position;
            Top = top;
            IsExit = isExit;
            IsMuted = isMuted;
            Step = step;
        }

        /// <summary>가리킬 곳이 있으면 true.</summary>
        public bool HasTarget { get; }

        /// <summary>가리킬 곳의 월드 자리: 칸의 가운데이거나 이웃이 선 자리다.</summary>
        public Vector3 Position { get; }

        /// <summary>대상의 그림이 끝나는 윗변의 월드 y (S4). 그림이 없는 칸이면 칸의 윗변이다. 표시가 대상을 덮지 않고 그 위에 뜬다.</summary>
        public float Top { get; }

        /// <summary>대상이 다른 지역에 있어 그쪽으로 가는 문을 가리키면 true.</summary>
        public bool IsExit { get; }

        /// <summary>지금은 가리킬 까닭이 없으면 true (S4): 동작 버튼이 이미 그 일을 하겠다고 하거나 낚싯줄을 드리우고 있다. 꺾쇠가 둘 뜨지 않게 한다.</summary>
        public bool IsMuted { get; }

        /// <summary>할 일의 번호. 목표나 가리킬 것의 종류가 바뀔 때마다 는다: 같은 목표 안에서도 심기가 물 주기로 바뀌면 가리킴이 다시 잠깐 보인다 (S6).</summary>
        public int Step { get; }
    }
}
