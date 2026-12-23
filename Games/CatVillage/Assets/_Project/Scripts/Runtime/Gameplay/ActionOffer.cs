using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동작 버튼이 지금 누르면 할 일 하나 (M10d): 종류, 칸, 대상. ActionPicker 가 정하고 대상 표시(꺾쇠)·버튼 그림·실행이 이 값 하나를 함께 쓴다 ("표시 = 실행").
    /// 값만 갖는 구조체라 할당이 없다.
    /// </summary>
    public readonly struct ActionOffer
    {
        private readonly bool _isSettled;

        public ActionOffer(ActionKind kind, Vector2Int cell, ActionSlot slot, Interactable target, bool isSettled = false)
        {
            Kind = kind;
            Cell = cell;
            Slot = slot;
            Target = target;
            _isSettled = isSettled;
        }

        /// <summary>할 일이 없다.</summary>
        public static ActionOffer None => default;

        /// <summary>할 일의 종류. 없으면 None.</summary>
        public ActionKind Kind { get; }

        /// <summary>할 일의 칸. Slot 이 Self 면 뜻이 없다 (고양이 자신).</summary>
        public Vector2Int Cell { get; }

        /// <summary>그 칸이 고양이에게서 어디인가.</summary>
        public ActionSlot Slot { get; }

        /// <summary>상호작용 대상 (주민, 시설). 대상이 아닌 일(밭, 낚시, 채집, 애완동물, 가구, 먹기)이면 null.</summary>
        public Interactable Target { get; }

        /// <summary>할 일이 있으면 true.</summary>
        public bool HasAction => Kind != ActionKind.None;

        /// <summary>
        /// 다른 할 일이 없어 뜬, 눌러도 아무것도 쓰지 않는 제안이면 true (멈춰 서 있어 올라온 곁의 동반, 곁의 설비로 돌아서기. S18. 오늘 손길을 받은 목장 동물. M11c S22.
        /// 물 앞에서 낚싯대 들기, 넣을 수확물이 없는 출하 상자. M10f).
        /// 대상 표시와 버튼의 그림이 보통의 제안보다 한 단계 옅다.
        /// </summary>
        public bool IsSoft => Slot == ActionSlot.Companion || Kind == ActionKind.Turn || Kind == ActionKind.HoldRod || _isSettled;

        /// <summary>종류·칸·대상이 같으면 true (자리나 옅기만 달라진 같은 일은 같다). 할 일이 없는 둘도 같다.</summary>
        public bool SameAs(in ActionOffer other)
        {
            if (Kind != other.Kind)
            {
                return false;
            }

            if (Kind == ActionKind.None)
            {
                return true;
            }

            // Unity 객체의 == 는 파괴된 것도 null 로 본다. 참조 그대로 견준다 (할당이 없다).
            return Slot == ActionSlot.Self
                ? other.Slot == ActionSlot.Self
                : Cell == other.Cell && other.Slot != ActionSlot.Self && ReferenceEquals(Target, other.Target);
        }
    }
}
