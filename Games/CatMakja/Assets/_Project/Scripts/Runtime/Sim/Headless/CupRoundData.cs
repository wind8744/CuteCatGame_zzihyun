namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 대회나 매운맛 리그의 판 하나 (허브 §11.1, §11.2). SO_CupRound_* 에서 복사해 온다. 게임과 승률 보고(MapReport)가 같은 것을 읽어, 잰 조건과 실제 조건이 갈라지지 않는다.
    /// 고양이와 난이도와 코스는 이름으로 가리킨다.
    /// </summary>
    public sealed class CupRoundData
    {
        /// <summary>판의 id. 저장 파일에 적히므로 바꾸지 않는다.</summary>
        public string Name { get; set; }
        public string Course { get; set; }
        public string Partner { get; set; }

        /// <summary>상대의 달리는 쪽. 여러 판짜리에서는 둘째 판에 짝과 바꾼다.</summary>
        public string EnemyRunner { get; set; }
        public string EnemyMate { get; set; }
        public string Level { get; set; }

        /// <summary>"순한 맛으로 다시" 의 상대 난이도. 짝꿍은 Level 그대로다: 도와주는 쪽까지 서툴러지지 않게.</summary>
        public string GentleLevel { get; set; }

        /// <summary>그 판에 거는 변형 규칙의 이름. 비어 있으면 없다 (대회의 판들).</summary>
        public string Mutator { get; set; }
        public bool PlayerRunsFirst { get; set; }
        public bool EnemiesBringItems { get; set; }

        /// <summary>상대가 한 턴에 소품을 쓰는 횟수. 0 이면 그 소품의 표준값이다.</summary>
        public int EnemyItemUses { get; set; }

        /// <summary>몇 판인가 (1, 또는 3판 2선승의 3).</summary>
        public int Games { get; set; } = 1;

        /// <summary>이기면 얻는 소품.</summary>
        public ItemKind Reward { get; set; }

        /// <summary>먼저 이겨야 하는 판 수.</summary>
        public int WinsNeeded => Games / 2 + 1;

        /// <summary>그 판(0 부터)에 우리가 먼저 달리는가. 여러 판짜리의 둘째 판부터는 먼저 막는다: 마지막 달리기가 "N초 안에 뚫어라" 가 된다.</summary>
        public bool RunsFirstIn(int game)
        {
            return game == 0 && PlayerRunsFirst;
        }

        /// <summary>그 판에 상대의 달리는 쪽이 짝과 바뀌는가.</summary>
        public static bool SwapsEnemiesIn(int game)
        {
            return game % 2 == 1;
        }
    }
}
