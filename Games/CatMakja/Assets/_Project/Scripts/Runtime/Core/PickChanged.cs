using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 온라인 경기의 대진 카드에서 소품 고르기의 모습이 바뀌었다. 혼자 하는 경기에서는 오지 않는다.
    /// 내가 고른 것은 MatchFrame.Item 에, 남은 시간은 MatchFrame.CardLeft 에 있다.
    /// </summary>
    public readonly struct PickChanged
    {
        public PickChanged(bool isOpen, bool isMineLocked, bool isRivalLocked, ItemKind rivalItem)
            : this(isOpen, isMineLocked, true, isRivalLocked, rivalItem, ItemKind.None, false, ItemKind.None)
        {
        }

        public PickChanged(
            bool isOpen, bool isMineLocked, bool hasRival, bool isRivalLocked, ItemKind rivalItem, ItemKind rivalMateItem, bool isAllyLocked, ItemKind allyItem)
        {
            IsOpen = isOpen;
            IsMineLocked = isMineLocked;
            HasRival = hasRival;
            IsRivalLocked = isRivalLocked;
            RivalItem = rivalItem;
            RivalMateItem = rivalMateItem;
            IsAllyLocked = isAllyLocked;
            AllyItem = allyItem;
        }

        /// <summary>고르는 중인가. 모두 골랐거나 시간이 다 되면 닫힌다.</summary>
        public bool IsOpen { get; }

        /// <summary>내가 다 골랐다고 잠갔는가, 상대가 잠갔는가.</summary>
        public bool IsMineLocked { get; }
        public bool IsRivalLocked { get; }

        /// <summary>상대 편에 사람이 있는가. 없으면 (협동) 상대가 고르는 중이라는 표시를 내지 않는다.</summary>
        public bool HasRival { get; }

        /// <summary>상대가 가져갈 소품. 고르는 동안에는 가려 두어 None 이고, 닫히면 드러난다.</summary>
        public ItemKind RivalItem { get; }

        /// <summary>상대 편의 둘째 사람이 가져갈 소품 (2:2). 첫 사람의 것처럼 닫힐 때까지 가린다. 그 자리가 AI 면 늘 None 이다.</summary>
        public ItemKind RivalMateItem { get; }

        /// <summary>같은 편의 다른 사람이 지금 고른 소품과 잠갔는가. 같은 편의 것은 가리지 않는다: 고르는 동안에도 보인다. 그 자리가 AI 면 None 이다.</summary>
        public ItemKind AllyItem { get; }
        public bool IsAllyLocked { get; }
    }
}
