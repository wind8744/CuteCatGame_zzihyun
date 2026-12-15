namespace CatGames.CatMakja.Sim.Stickers
{
    /// <summary>
    /// 스티커 스물네 장 (허브 §11.2). 이름이 저장 파일에 그대로 적히므로 바꾸지 않는다. 번호는 저장하지 않지만 StickerSet 의 비트 자리다.
    /// </summary>
    public enum StickerId
    {
        // 솜씨: 한 경기 안에서, 노려야 나오는 것
        /// <summary>한 번도 날아가거나 놀라지 않고 완주.</summary>
        Untouched = 0,

        /// <summary>상대의 기록을 0.1초 안쪽으로 깨고 이김.</summary>
        PhotoFinish = 1,

        /// <summary>결승선을 코앞에 둔 상대를 세우고 이김.</summary>
        LastInch = 2,

        /// <summary>모아 친 한 방으로 상대의 빈틈을 받아침.</summary>
        HeavyCounter = 3,

        /// <summary>한 번 달리는 동안, 날린 상대로 남은 상대를 세 번 쓰러뜨림.</summary>
        TripleStrike = 4,

        /// <summary>날아온 털실을 쳐 돌려보내 상대를 맞힘.</summary>
        YarnReturn = 5,

        /// <summary>쓴 상자 하나로 정면의 밀치기를 두 번 막음.</summary>
        BoxWall = 6,

        /// <summary>용수철로 한 번 날아 상대 둘의 머리 위를 다 지남.</summary>
        SpringOver = 7,

        /// <summary>내 오이에 놀라 굳은 상대를 밀침.</summary>
        CucumberCombo = 8,

        /// <summary>청소기를 한 번 타고 상대 둘을 다 밀어냄.</summary>
        VacuumSweep = 9,

        /// <summary>상자 더미를 무너뜨리고 바로 그 자리로 지나감.</summary>
        NewGap = 10,

        // 사고: 일부러 해 보고 싶은 실수
        /// <summary>막다가 깃발 고양이를 앞으로 날려 길목을 통과시켜 줌.</summary>
        OwnGoal = 11,

        /// <summary>내가 놓은 오이에 내가 놀람.</summary>
        OwnCucumber = 12,

        /// <summary>내가 날린 상대가 짝꿍을 쓰러뜨림.</summary>
        BowledPartner = 13,

        /// <summary>청소기를 타고 벽에 박음.</summary>
        VacuumCrash = 14,

        /// <summary>내 용수철을 상대가 밟고 날아감.</summary>
        LentSpring = 15,

        /// <summary>지붕에서 두 번 떨어지고도 완주.</summary>
        FellAndFinished = 16,

        /// <summary>내가 날린 상대를 지나가던 것(장화, 청소기, 거대 털실)이 또 밀어냄.</summary>
        PassingHelp = 17,

        // 진행: 경기 하나가 아니라 지금까지 한 일로 정해지는 것
        /// <summary>골목대장배를 다 이김.</summary>
        Champion = 18,

        /// <summary>골목대장배의 모든 판을 순한 맛 없이 이김.</summary>
        NoGentle = 19,

        /// <summary>매운맛 리그를 다 이김.</summary>
        SpicyCrown = 20,

        /// <summary>오늘의 골목을 이김.</summary>
        DailyWin = 21,

        /// <summary>소품 다섯을 하나씩 들고 다 이겨 봄.</summary>
        EveryItem = 22,

        /// <summary>여덟 코스 모두에 뚫은 기록을 남김.</summary>
        EveryCourse = 23,
    }
}
