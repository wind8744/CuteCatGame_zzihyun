using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 칸 하나를 차지하는 상호작용 대상. 오브젝트의 위치가 곧 칸이다.
    /// 지역 프리팹 안의 것(침대, 출하 상자, 가게 좌판)은 지역을 떠나면 파괴되므로 저장할 상태를 갖지 않는다.
    /// Game 씬의 주민도 상태 없이 요청만 낸다.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>고양이가 옆 칸이나 같은 칸에 도착했을 때 한 번 불린다.</summary>
        public abstract void Interact();
    }
}
