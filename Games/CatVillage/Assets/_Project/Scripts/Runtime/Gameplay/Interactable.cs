using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 칸 하나를 차지하는 상호작용 대상. 오브젝트의 위치가 곧 칸이다.
    /// 지역 프리팹 안의 것(침대, 출하 상자, 가게 좌판)은 지역을 떠나면 파괴되므로 저장할 상태를 갖지 않는다.
    /// Game 씬의 주민도 상태 없이 요청만 낸다.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>
        /// true 면 창을 여는 대상이다: 탭한 그 프레임에 Interact 가 불리고, 고양이는 창 뒤에서 옆 칸까지 걸어와 대상을 본다.
        /// false 면 몸으로 하는 대상이다 (침대, 출하 상자, 동물): 고양이가 옆 칸에 도착했을 때 Interact 가 불린다.
        /// </summary>
        public virtual bool OpensOnTap => false;

        /// <summary>동작 버튼이 이 대상에 할 일의 종류 (M10d). 버튼 그림과 대상 고르기의 우선순위가 이것을 본다. 기본은 시설 열기다.</summary>
        public virtual ActionKind ActionKind => ActionKind.Open;

        /// <summary>
        /// 이 대상을 그리는 그림 (서 있는 고양이·동물). 탭이 칸이 아니라 이 그림 위에 떨어져도 이 대상을 고른다 (Region.PickTapCell).
        /// null 이면 지역의 키 큰 그림 층에서 대상의 칸에 놓인 타일 그림을 쓴다 (좌판, 게시판, 출하 상자).
        /// </summary>
        public virtual SpriteRenderer Picture => null;

        /// <summary>창을 여는 순간 대상을 고양이 쪽으로 돌린다. 몸이 도는 대상(주민)만 한다.</summary>
        public virtual void TurnToward(Vector3 worldPosition)
        {
        }

        /// <summary>창을 여는 대상은 탭한 프레임에, 몸으로 하는 대상은 고양이가 옆 칸이나 같은 칸에 도착했을 때 한 번 불린다.</summary>
        public abstract void Interact();
    }
}
