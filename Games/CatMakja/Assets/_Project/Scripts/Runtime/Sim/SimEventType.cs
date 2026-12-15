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

        // 소품 (허브 §8). Value 는 따로 적지 않으면 소품의 종류(ItemKind)다.
        /// <summary>소품 단추가 들었다: 횟수가 하나 준다.</summary>
        ItemUsed,

        /// <summary>털실이 손을 떠났다.</summary>
        YarnThrown,

        /// <summary>털실이 벽에 튕겼다. Value 는 튕긴 횟수.</summary>
        YarnBounce,

        /// <summary>밀치기로 털실을 되돌려 보냈다. Target 은 앞 주인.</summary>
        YarnReturned,

        /// <summary>털실에 맞았다. Actor 는 주인, Value 는 힘.</summary>
        YarnHit,

        /// <summary>정면의 밀치기가 튕겨 나갔다. Actor 는 친 쪽, Target 은 상자나 청소기.</summary>
        ItemBlocked,

        /// <summary>상자가 끝났다. FlagTorn 이면 벗겨졌고, FlagPopped 면 밀치며 튀어나왔다.</summary>
        BoxOff,

        /// <summary>발판이 튀었다. Target 은 나는 고양이.</summary>
        SpringLaunch,

        /// <summary>날던 고양이가 내렸다.</summary>
        SpringLand,

        /// <summary>내리는 고양이가 밀어냈다. Value 는 힘.</summary>
        SpringBump,

        /// <summary>오이에 놀랐다. Target 은 놀란 고양이.</summary>
        CucumberScare,

        /// <summary>청소기가 밀어냈다. Value 는 힘.</summary>
        VacuumBump,

        /// <summary>청소기로 벽이나 다른 청소기에 박았다.</summary>
        VacuumCrash,

        /// <summary>청소기에서 내렸다.</summary>
        VacuumOff,

        /// <summary>놓이거나 구르던 소품이 사라졌다. FlagCleared 면 다른 소품이 치웠다.</summary>
        ItemGone,

        // 맵의 장치 (허브 §9). Actor 는 −1 이다 (누구의 편도 아니다).
        /// <summary>바람의 예고. Target 은 바람 번호, Value 는 부는 쪽.</summary>
        WindWarn,
        WindBlow,

        /// <summary>장화의 그림자와 종. Target 은 장치 번호, Value 는 가는 쪽.</summary>
        BootWarn,
        BootStart,

        /// <summary>순찰 청소기가 길 끝에서 돌아선다. Target 은 장치 번호.</summary>
        PatrolTurn,

        /// <summary>거대 털실이 결승선에서 굴러 나온다. Target 은 장치 번호.</summary>
        GiantYarnStart,

        /// <summary>지나다니는 것에 밀렸다. Target 은 밀린 고양이, Value 는 힘, Flags 는 MoverKind 다.</summary>
        HazardBump,

        /// <summary>빈 곳으로 떨어졌다. Actor 가 떨어진 고양이.</summary>
        Fall,

        /// <summary>떨어진 고양이가 안전한 자리 위에 다시 나타났다.</summary>
        FallReturn,

        /// <summary>소품 잔치: 소품이 다시 찼다.</summary>
        ItemRefill,
    }
}
