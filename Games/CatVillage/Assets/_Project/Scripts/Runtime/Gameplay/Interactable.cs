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
        /// <summary>동작 버튼이 이 대상에 할 일의 종류 (M10d). 버튼 그림과 대상 고르기의 우선순위가 이것을 본다. 기본은 시설 열기다.</summary>
        public virtual ActionKind ActionKind => ActionKind.Open;

        /// <summary>
        /// 이 대상을 그리는 그림 (서 있는 고양이·동물). 대상 표시(꺾쇠)가 칸이 아니라 이 그림을 감싼다 (Region.TargetArea).
        /// null 이면 지역의 키 큰 그림 층에서 대상의 칸에 놓인 타일 그림을 쓴다 (좌판, 게시판, 출하 상자).
        /// </summary>
        public virtual SpriteRenderer Picture => null;

        /// <summary>
        /// 그림의 범위를 재는 틀. 그림이 제 Transform 으로 숨 쉬고 통통 튀는 대상(목장 동물)은 트윈이 걸리지 않는 부모를 알려 준다: 대상 표시가 몸을 따라 흔들리지 않는다.
        /// null 이면 그림의 Transform 이다.
        /// </summary>
        public virtual Transform PictureFrame => null;

        /// <summary>
        /// 오늘 이 대상에 할 일이 남지 않았으면 true: 눌러도 반길 뿐 아무것도 바뀌지 않는다 (오늘 손길을 받은 목장 동물).
        /// 동작 버튼은 할 일이 있는 다른 칸을 먼저 고르고, 이것을 고를 때는 옅게 보인다 (ActionPicker). 기본은 false 다.
        /// </summary>
        public virtual bool IsSettled => false;

        /// <summary>동작 버튼으로 쓰는 순간 대상을 고양이 쪽으로 돌린다. 몸이 도는 대상(주민, 목장 동물)만 한다.</summary>
        public virtual void TurnToward(Vector3 worldPosition)
        {
        }

        /// <summary>동작 버튼이 이 대상을 고른 채 눌렸을 때 한 번 불린다 (고양이는 닿는 자리에 서 있다).</summary>
        public abstract void Interact();
    }
}
