namespace CatGames.CatGolf.Audio
{
    /// <summary>이 게임의 효과음. 번호가 SoundSetAsset 의 자리이고 씬에도 저장되므로, 더할 때는 끝에 더한다. 이름에서 밑줄을 뺀 것이 소리 표의 cue 다.</summary>
    public enum GolfSoundId
    {
        TapSoft,
        TapMid,
        TapHard,
        AimTick,
        RollWood,
        RollFoil,
        BellSlow,
        BellMid,
        BellFast,
        WallBounce,
        BooksBounce,
        PounceReady,
        PouncePurr,
        PounceLeap,
        PounceHit,
        PounceCatch,
        PounceDunk,
        CupIn,
        CupLip,
        JingleAce,
        StampIn,
        StampPar,
        StampBest,
        ShotRewind,
        UiTap,
        UiBack,
        BellyIn,
        BellyOut,
        MochiSleepTalk,
    }
}
