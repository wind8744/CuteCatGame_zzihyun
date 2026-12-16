namespace CatGames.CatMakja.Core
{
    /// <summary>연습의 지금 모습이 바뀌었다. 연습 화면이 글과 손가락을 바꾼다.</summary>
    public readonly struct PracticeStep
    {
        public PracticeStep(int index, int count, PracticeGoal goal, bool isDone, bool isArmored, bool isPassed = false, PracticeHelp help = PracticeHelp.None)
        {
            Index = index;
            Count = count;
            Goal = goal;
            IsDone = isDone;
            IsArmored = isArmored;
            IsPassed = isPassed;
            Help = help;
        }

        /// <summary>몇째 장면인가 (0 부터)와 장면의 수.</summary>
        public int Index { get; }
        public int Count { get; }
        public PracticeGoal Goal { get; }

        /// <summary>방금 해냈다. 잠깐 칭찬하고 다음 장면으로 넘어간다.</summary>
        public bool IsDone { get; }

        /// <summary>막는 장면에서 깃발 고양이의 털이 섰는가.</summary>
        public bool IsArmored { get; }

        /// <summary>여러 번 해도 안 되어 그냥 넘어간다. 해낸 것이 아니라서 칭찬하지 않는다.</summary>
        public bool IsPassed { get; }

        /// <summary>놓친 뒤에 때를 짚어 주는 말.</summary>
        public PracticeHelp Help { get; }
    }
}
