using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 밭 한 칸의 일이 됐다 (갈기, 심기, 물, 거두기. M10d R2). 동작 버튼 한 번과 누른 채 반복의 칸마다 한 번씩 온다.
    /// 플레이어의 작은 반응(통 튐, 흙·물 조각)이 듣는다. 비가 온 밭처럼 손이 닿지 않은 변화는 오지 않는다.
    /// </summary>
    public readonly struct FieldWorked
    {
        public FieldWorked(ActionKind kind, Vector3 position)
        {
            Kind = kind;
            Position = position;
        }

        /// <summary>한 일의 종류 (Till, Plant, Water, Harvest).</summary>
        public ActionKind Kind { get; }

        /// <summary>그 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }
    }
}
