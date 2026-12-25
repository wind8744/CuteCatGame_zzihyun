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
        {
            IsOpen = isOpen;
            IsMineLocked = isMineLocked;
            IsRivalLocked = isRivalLocked;
            RivalItem = rivalItem;
        }

        /// <summary>고르는 중인가. 모두 골랐거나 시간이 다 되면 닫힌다.</summary>
        public bool IsOpen { get; }

        /// <summary>내가 다 골랐다고 잠갔는가, 상대가 잠갔는가.</summary>
        public bool IsMineLocked { get; }
        public bool IsRivalLocked { get; }

        /// <summary>상대가 가져갈 소품. 고르는 동안에는 가려 두어 None 이고, 닫히면 드러난다.</summary>
        public ItemKind RivalItem { get; }
    }
}
