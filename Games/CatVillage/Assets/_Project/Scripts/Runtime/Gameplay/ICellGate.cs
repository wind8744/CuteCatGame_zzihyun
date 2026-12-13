using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>걷는 것이 다음 경유지로 가는 선분을 시작하기 전에 묻는 문. 막으면 그 경유지에 선 채로 다음 프레임에 다시 묻는다.</summary>
    public interface ICellGate
    {
        /// <summary>walker 가 from(지금 선 경유지)에서 to 로 가도 되면 true. 허락하는 쪽이 그 순간 칸을 예약한다.</summary>
        bool CanEnter(int walker, Vector3 from, Vector3 to);
    }
}
