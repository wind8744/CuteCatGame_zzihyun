using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 자세 그림 하나의 자리 (u, 발바닥 피벗 기준, 그림이 뒤집히지 않았을 때). 자세마다 키와 머리의 자리가 달라 깃발과 표시를 여기에 맞춘다.
    /// 빌더(MakjaViewBuilder)가 그림의 픽셀에서 잰다.
    /// </summary>
    [Serializable]
    public struct PoseAnchor
    {
        [SerializeField] private Vector2 _crown;
        [SerializeField] private Vector2 _center;

        public PoseAnchor(Vector2 crown, Vector2 center)
        {
            _crown = crown;
            _center = center;
        }

        /// <summary>정수리: x 는 머리의 가운데, y 는 그림의 맨 위 (귀 끝).</summary>
        public Vector2 Crown => _crown;

        /// <summary>보이는 그림의 가운데. 구를 때 여기를 축으로 돈다.</summary>
        public Vector2 Center => _center;
    }
}
