namespace CatGames.CatMakja.Sim
{
    /// <summary>한 틱에 일어난 일의 종류. 뷰, 통계, 중계가 듣는다.</summary>
    public enum SimEventType : byte
    {
        None = 0,
        TurnStart,
        ShoveStart,
        ChargeStart,
        LungeStart,
        Hit,
        Whiff,
        Clash,
        Bowl,
        WallBounce,
        ArmorBounce,
        GritGain,
        ArmorOn,
        ArmorOff,
        ChokePassed,
        GetUp,
        BoxTilt,
        BoxCollapse,
        Watchdog,
        Finish,
        TimeUp,
        Decided,
    }
}
