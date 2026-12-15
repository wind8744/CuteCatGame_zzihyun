using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 공방의 설비에 손이 닿아 일이 됐다 (M11b): 재료 하나를 넣었거나 (Load), 다 된 것을 꺼냈다 (Collect). 동작 버튼 한 번에 한 번 온다.
    /// 플레이어의 작은 반응 (통 튐) 이 듣는다. 일꾼이 한 일과 날이 바뀌어 다 된 것은 오지 않는다.
    /// </summary>
    public readonly struct StationUsed
    {
        public StationUsed(ActionKind kind, Vector3 position)
        {
            Kind = kind;
            Position = position;
        }

        /// <summary>한 일의 종류 (Load, Collect).</summary>
        public ActionKind Kind { get; }

        /// <summary>그 설비가 선 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }
    }
}
