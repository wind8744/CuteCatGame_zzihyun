namespace CatGames.CatMakja.Core
{
    /// <summary>중계가 말할 만한 사건 (허브 §12.1). 표의 키에 이름이 그대로 들어간다 (`talk.Block.1`).</summary>
    public enum CommentaryKind
    {
        /// <summary>전반의 시작과 후반의 시작.</summary>
        Opening,
        SecondHalf,

        /// <summary>막는 쪽이 깃발 고양이를 되돌려 보냈다.</summary>
        Block,

        /// <summary>깃발 고양이가 막는 쪽을 밀어냈다.</summary>
        Shove,
        Charged,
        Whiff,
        Clash,

        /// <summary>막는 쪽이 깃발 고양이를 앞으로 날려 주었다.</summary>
        OwnGoal,

        /// <summary>날아간 몸이 제 동료를 맞혔다.</summary>
        Bowl,
        Grit,
        Cucumber,
        OwnCucumber,
        BoxCollapse,
        Fall,
        Vacuum,
        Spring,
        Yarn,

        /// <summary>맵의 장치(거대 털실, 장화, 순찰 청소기)에 치였다.</summary>
        Hazard,
        Nap,

        /// <summary>막판 10초.</summary>
        Rush,

        /// <summary>한동안 아무 일도 없다.</summary>
        Quiet,
        Finish,
        Held,

        /// <summary>우리가 상대의 완주하지 못한 기록을 넘었다.</summary>
        Overtake,
        CloseCall,
        Lost,
        Tie,

        /// <summary>상대가 우리의 완주하지 못한 기록을 넘었다.</summary>
        Overtaken,

        /// <summary>온라인: 상대가 자리를 비워 AI 가 이어 뛴다.</summary>
        RivalGone,

        /// <summary>온라인: 방장과 끊겨 남은 경기를 혼자 치른다.</summary>
        HostGone,

        /// <summary>온라인: 같은 편의 사람이 자리를 비워 AI 가 이어 뛴다.</summary>
        AllyGone,
    }
}
