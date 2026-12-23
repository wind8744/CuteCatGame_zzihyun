namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 안내의 목표 판에 보일 것이 바뀌었다 (M10f S3). 목표가 바뀌었을 때와, 같은 목표의 수만 바뀌었을 때 온다. 보일 것이 없으면 Goal 이 None 이다.
    /// 조작이 풀려 있을 때만 온다: 창이나 정산이 떠 있는 동안의 변화는 닫힌 뒤에 한 번으로 온다. 문구의 키는 TextKeys.GuideGoal(Goal) 이다.
    /// </summary>
    public readonly struct GuideGoalChanged
    {
        public GuideGoalChanged(GuideGoalKind goal, string itemId, int count, int total, ActionKind picture, bool isPreviousReached, int questDone = 0, int questTotal = 0)
        {
            Goal = goal;
            ItemId = itemId;
            Count = count;
            Total = total;
            Picture = picture;
            IsPreviousReached = isPreviousReached;
            QuestDone = questDone;
            QuestTotal = questTotal;
        }

        /// <summary>지금 보일 목표.</summary>
        public GuideGoalKind Goal { get; }

        /// <summary>줍고 낚고 살 아이템의 id. 글의 이름이 이것에서 나온다. 다른 목표면 빈 문자열이다.</summary>
        public string ItemId { get; }

        /// <summary>지금까지의 수. Total 이 0 이면 뜻이 없다.</summary>
        public int Count { get; }

        /// <summary>채울 수. 0 이면 수를 세지 않는 목표다.</summary>
        public int Total { get; }

        /// <summary>목표의 그림: 그 일을 할 때 동작 버튼에 뜨는 그림의 종류. 그림이 없으면 None.</summary>
        public ActionKind Picture { get; }

        /// <summary>바로 앞에 보이던 목표가 이뤄져서 바뀐 것이면 true (도장을 찍는다). 건너뛰었거나 할 수 없게 되어 바뀐 것이면 false.</summary>
        public bool IsPreviousReached { get; }

        /// <summary>판의 꼬리에 보일, 의뢰에서 끝난 줄의 수.</summary>
        public int QuestDone { get; }

        /// <summary>의뢰의 줄의 수. 0 이면 꼬리가 없다 (게시판을 아직 모르거나 의뢰를 마쳤다).</summary>
        public int QuestTotal { get; }
    }
}
