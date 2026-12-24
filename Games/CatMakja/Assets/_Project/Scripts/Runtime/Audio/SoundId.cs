namespace CatGames.CatMakja.Audio
{
    /// <summary>이 게임의 효과음. 번호가 `SO_AudioSet_Main` 의 자리다. 고양이의 목소리는 고양이 패키지의 CatVoice 에 따로 있다.</summary>
    public enum SoundId
    {
        ShoveDash,
        ShoveWhiff,
        HitLight,
        HitHeavy,
        HitCharge,
        Clash,
        WallBounce,
        WallSlam,
        GritDeflect,
        GritStep1,
        GritStep2,
        GritStep3,
        GritBurst,
        CatGetUp,

        /// <summary>구르는 동안의 고리. 속도가 음량과 높이를 정한다.</summary>
        CatRoll,
        CatReturn,

        /// <summary>모으는 동안 차오르는 소리. 떼면 끊는다.</summary>
        ChargeBuild,
        ChargeReady,
        BoxTilt,
        BoxCollapse,
        MatchReady,
        MatchGo,
        MatchTick,
        MatchFinish,
        MatchTimeUp,

        /// <summary>턴을 이겼거나 졌다. 경기의 결과는 음악(Win, Lose)이 알린다.</summary>
        MatchWin,
        MatchLose,
        Confetti,
        UiTap,
        UiBack,
        UiStart,
        UiCard,

        // 소품 (허브 §8). 새 소리는 끝에만 더한다.
        YarnThrow,
        YarnBounce,
        YarnHit,
        BoxPutOn,
        BoxBlock,
        BoxBurst,
        SpringPlace,
        SpringLaunch,
        SpringLand,
        CucumberPlace,
        CucumberScare,
        VacuumStart,

        /// <summary>청소기를 타는 동안의 고리.</summary>
        VacuumLoop,
        VacuumStop,
        VacuumBump,

        // 맵의 장치 (허브 §9)
        WindWarn,
        WindBlow,

        /// <summary>장화가 온다는 종.</summary>
        BootWarn,
        BootStep,
        PatrolWarn,

        /// <summary>지붕에서 떨어지는 고양이.</summary>
        CatFall,

        // 경기의 나머지 사건
        Bowl,
        GritOff,
        YarnReturn,
        PropGone,

        /// <summary>청소기가 놓인 소품을 삼킨다.</summary>
        PropSucked,
        ItemRefill,

        /// <summary>풍선 날: 세게 맞은 고양이가 바람 빠진 풍선처럼 난다.</summary>
        BalloonFly,
        GiantYarnWarn,
        GiantYarnRoll,
        GiantYarnBump,
        BootBump,

        /// <summary>담장 위의 참새가 폴짝 뛴다.</summary>
        Sparrow,

        // 느린 순간, 막판, 다시 보기
        RushStart,

        /// <summary>전반의 기록을 넘어 이겼다.</summary>
        RecordBroken,
        SlowIn,
        ReplayIn,
        ReplayLoop,
        ReplayHit,
        ReplayOut,

        // 화면
        UiDeny,
        UiPage,
        UiCaption,

        /// <summary>이어 하기의 3·2·1.</summary>
        UiCount,
        PracticeNext,
        PracticeRetry,
        PracticeGood,
        PracticeDone,

        /// <summary>결과 카드에서 두 기록이 다시 달리는 동안의 북소리 고리.</summary>
        RaceRoll,
        ItemGet,
        NewsCrown,
        NewsSticker,
        NewsStamp,
        NewsRecord,

        /// <summary>두 기록이 다 달려 찍히는 순간.</summary>
        RaceEnd,
    }
}
