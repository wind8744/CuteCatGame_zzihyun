using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Core
{
    /// <summary>새 경기가 차려졌다. 대진 카드와 결과 카드가 누구의 얼굴을 그릴지 안다. MatchBegan 보다 먼저 온다.</summary>
    public struct LineupReady
    {
        public MatchMode Mode { get; set; }

        /// <summary>내 고양이의 그림 (고른 털).</summary>
        public CatLookAsset HeroLook { get; set; }
        public PersonaAsset Partner { get; set; }
        public PersonaAsset EnemyRunner { get; set; }
        public PersonaAsset EnemyMate { get; set; }

        /// <summary>
        /// 사람이 모는 다른 고양이들의 그림 (그 사람이 고른 털): 같은 편의 사람, 상대 편의 첫째와 둘째. AI 의 자리와 혼자 하는 경기에는 null 이고 그 고양이의 그림을 쓴다.
        /// </summary>
        public CatLookAsset PartnerLook { get; set; }
        public CatLookAsset EnemyLook { get; set; }
        public CatLookAsset EnemyMateLook { get; set; }

        /// <summary>사람이 모는 고양이들의 이름이 든 키 (중계가 부르는 것과 같다). null 이면 그 고양이의 제 이름을 쓴다 (혼자 하는 경기에서는 늘 null).</summary>
        public string HeroNameKey { get; set; }
        public string PartnerNameKey { get; set; }
        public string EnemyNameKey { get; set; }
        public string EnemyMateNameKey { get; set; }
        public bool PlayerRunsFirst { get; set; }

        /// <summary>이 경기의 변형 규칙. 없으면 null.</summary>
        public MutatorAsset Mutator { get; set; }
        public bool EnemiesHaveItems { get; set; }

        /// <summary>아직 못 얻은 소품들 (ItemKind 의 번호가 비트의 자리).</summary>
        public int LockedItems { get; set; }

        /// <summary>대회나 매운맛 리그의 판 (그 밖에는 null), 그 가운데 몇째 경기인지 (0 부터), 몇 경기짜리인지.</summary>
        public CupRoundAsset Round { get; set; }
        public int Game { get; set; }
        public int OurWins { get; set; }
        public int TheirWins { get; set; }
        public bool IsGentle { get; set; }

        /// <summary>이 경기로 판이 갈린다 (두 팀 다 한 번만 더 이기면 된다).</summary>
        public bool IsDecider { get; set; }

        /// <summary>
        /// 방에서 온 경기의 시리즈 길이 (M2 D5). 0 이면 방의 경기가 아니고, 1 은 한 판이다. 그보다 크면 (3판 2선승) Game 과 OurWins·TheirWins 가
        /// 그 시리즈의 몇째 판 (0 부터) 과 지금까지의 승수다.
        /// </summary>
        public int RoomGames { get; set; }

        /// <summary>
        /// 이 판에 달리는 자리들 (LineupRole 번호의 비트). 사람이 둘이라 달리는 사람이 판마다 바뀌는 팀만 표시한다: 그 밖의 팀과 혼자 하는 경기에서는 0 이다.
        /// </summary>
        public int RunnerMask { get; set; }

        /// <summary>이 판에는 같은 편의 다른 사람이 달린다: 나는 막기만 하고, 우리가 달리는 턴에는 쉬며 응원한다.</summary>
        public bool PlayerRests { get; set; }
    }
}
