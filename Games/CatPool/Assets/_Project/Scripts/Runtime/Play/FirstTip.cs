namespace CatGames.CatPool.Play
{
    /// <summary>처음 한 번만 하는 말. 저장에 들어갈 번호라 바꾸지 않는다.</summary>
    public enum FirstTip
    {
        /// <summary>파란 점선이 상대의 다음 샷이고, 거기 앉으면 막힌다.</summary>
        WhySit = 0,

        /// <summary>자리를 누르고 있으면 상대의 다음 샷이 보인다.</summary>
        HoldToSee = 1,

        /// <summary>창으로 들어오는 첫 장면. 말이 아니라 그림이지만 한 번뿐인 것은 같다.</summary>
        CameIn = 2,

        /// <summary>몇 점을 먼저 얻으면 이기나.</summary>
        FillSlots = 3,

        /// <summary>앉은 고양이가 무엇을 하나: 막고 먹는다.</summary>
        SitRule = 4,

        /// <summary>같은 말을 10시의 첫 자리 고르기에서 한 번 더. 9시는 어디 앉아도 이길 수 있어 그 말이 쓰인 적이 없다.</summary>
        SitRuleAtTen = 5,

        /// <summary>바로 넣으면 한 번 더 치고, 상대도 그렇다. 상대의 이어진 샷에 당하기 전에 안다.</summary>
        ShootAgain = 6,

        /// <summary>내 고양이도 센 공은 튕겨 낸다. 내 공이 내 고양이에 맞고 앞발 밖으로 나간 뒤에 말한다.</summary>
        HardBall = 7,
    }
}
