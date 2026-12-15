namespace CatGames.CatMakja.Data
{
    /// <summary>자유 대전에서 고른 것. 전부 MatchMenuAsset 의 목록 번호다. 저장하지 않는다.</summary>
    public struct FreeChoice
    {
        public int Course { get; set; }
        public int Partner { get; set; }

        /// <summary>상대의 달리는 쪽이 둘 가운데 뒤의 고양이인가.</summary>
        public bool SwapsEnemies { get; set; }
        public int Level { get; set; }

        /// <summary>0 은 "없음" 이고 1 부터 첫 규칙이다.</summary>
        public int Mutator { get; set; }

        /// <summary>먼저 막는가. 막은 기록은 먼저 막을 때 끝까지 재어진다 (나중이면 승패가 갈린 순간 끝난다).</summary>
        public bool BlocksFirst { get; set; }
    }
}
