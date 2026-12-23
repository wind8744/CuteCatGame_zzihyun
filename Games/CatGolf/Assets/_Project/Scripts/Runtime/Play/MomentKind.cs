namespace CatGames.CatGolf.Play
{
    /// <summary>한 홀에서 일어나는 일. 그림, 소리, 진동이 같은 것을 듣는다 (허브 §12 의 표의 줄).</summary>
    public enum MomentKind
    {
        /// <summary>당김이 한 눈금(10 %) 세지거나 약해졌다. 크기는 당긴 정도다.</summary>
        AimTicked,

        /// <summary>앞발이 톡 쳤다. 크기는 당긴 정도다.</summary>
        Tapped,

        /// <summary>이 타에서 처음 덮칠 수 있게 되었다.</summary>
        PounceReady,

        /// <summary>손을 떼어 뛰었다.</summary>
        Leaped,

        /// <summary>친 발이 닿았다. 크기는 나가는 빠르기다.</summary>
        BallHit,

        /// <summary>모찌가 품은 공을 덮쳐 쳤다.</summary>
        BellyHit,

        /// <summary>두 발로 잡았다.</summary>
        BallCaught,

        /// <summary>컵 위에서 잡아 그대로 넣었다.</summary>
        Dunked,

        /// <summary>높은 벽에 튕겼다. 크기는 부딪친 빠르기다.</summary>
        WallBounced,

        /// <summary>책 더미 같은 낮은 것에 튕겼다.</summary>
        BooksBounced,

        /// <summary>모찌의 배에 폭 들어갔다.</summary>
        BellyEntered,

        /// <summary>모찌의 배에서 통 나왔다.</summary>
        BellyLeft,

        /// <summary>빨라서 컵을 스쳐 지나갔다.</summary>
        LippedOut,

        /// <summary>컵에 떨어졌다. 덩크는 Dunked 하나로 알린다.</summary>
        Holed,

        /// <summary>들어가지 않고 섰다. 물에 빠진 것은 Splashed 하나로 알린다.</summary>
        Stopped,

        /// <summary>물에 빠졌다. 공은 친 자리로 돌아간다.</summary>
        Splashed,

        /// <summary>모래에 들어섰다. 크기는 들어선 빠르기다.</summary>
        SandEntered,

        /// <summary>나비가 지나가는 공을 쳤다. 크기는 나가는 빠르기다.</summary>
        NabiBatted,

        /// <summary>까미가 멈춘 공을 밀었다. 크기는 나가는 빠르기다.</summary>
        KkamiPushed,

        /// <summary>공이 상자로 들어갔다. 자리는 들어간 상자다.</summary>
        BoxEntered,

        /// <summary>공이 다른 상자에서 나왔다.</summary>
        BoxLeft,

        /// <summary>고양이가 공을 따라 상자로 들어갔다. 자리는 들어간 상자의 곁이다.</summary>
        CatBoxed,

        /// <summary>고양이가 다른 상자에서 나왔다.</summary>
        CatUnboxed,

        /// <summary>고양이가 캣닢을 밟았다. 자리는 고양이다.</summary>
        CatnipStepped,

        /// <summary>고양이가 볕에 누웠다. 자리는 고양이다.</summary>
        SunNapped,

        /// <summary>첫 타로 되돌렸다. 자리는 되돌리기 앞의 공이고, 크기는 버린 타수다.</summary>
        Restarted,
    }
}
