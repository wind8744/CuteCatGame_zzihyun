namespace CatGames.CatPool.Audio
{
    /// <summary>게임의 소리들 (허브 §13, §15). 이름은 소리 표의 cue 에서 밑줄을 뺀 것이고, 번호가 SO_SoundSet_Main 의 자리다. 단추의 두 소리는 SoundCueAsset 이라 여기 없다.</summary>
    public enum PoolSoundId
    {
        BallSoft = 0,
        BallMid = 1,
        BallHard = 2,
        PawStrike = 3,
        Cushion = 4,
        Belly = 5,

        /// <summary>달그락: 공이 구멍의 테를 친다.</summary>
        Rattle = 6,
        RollDown = 7,

        /// <summary>툭: 앞발이 공을 민다.</summary>
        Tap = 8,

        /// <summary>앞발이 허공을 두 번 젓는다.</summary>
        Brush = 9,
        HopOff = 10,
        HopOn = 11,
        Step = 12,
        AimTick = 13,
        ChalkRub = 14,

        /// <summary>상대의 차례에 내 앞발이 먹었다.</summary>
        Catch = 15,
        ClockTick = 16,
        ClockWind = 17,
        ChalkMark = 18,
        ChalkLine = 19,
        ChalkWrite = 20,
        Key = 21,
        LampCord = 22,
        JingleWon = 23,
        JingleLost = 24,
        JingleSolved = 25,
        Rain = 26,

        /// <summary>옆 당구대: 쿠션을 셀 때마다 한 음씩 오른다. 셋을 넘으면 셋째가 되풀이된다.</summary>
        CountOne = 27,
        CountTwo = 28,
        CountThree = 29,

        /// <summary>옆 당구대의 득점.</summary>
        Bell = 30,

        /// <summary>옆 당구대: 앞발이 공을 제 앞으로 끈다.</summary>
        PawDrag = 31,

        /// <summary>당점이 한가운데에 붙는다.</summary>
        TipCentre = 32,
    }
}
