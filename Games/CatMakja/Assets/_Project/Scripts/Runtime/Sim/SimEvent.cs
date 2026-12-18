namespace CatGames.CatMakja.Sim
{
    /// <summary>시뮬레이션 사건 하나. Actor/Target 은 고양이 번호 (없으면 −1), Value 는 종류마다 뜻이 다르다.</summary>
    public struct SimEvent
    {
        public const int FlagCharged = 1;
        public const int FlagCounter = 2;
        public const int FlagOwnGoal = 4;
        public const int FlagStuck = 8;

        /// <summary>제 소품에 당했다.</summary>
        public const int FlagOwnItem = 16;
        public const int FlagTorn = 32;
        public const int FlagPopped = 64;
        public const int FlagCleared = 128;

        /// <summary>누군가 되돌려 보낸 털실이 맞혔다 (YarnHit).</summary>
        public const int FlagReturned = 256;

        public SimEventType Type { get; set; }
        public int Actor { get; set; }
        public int Target { get; set; }
        public float X { get; set; }
        public float Y { get; set; }

        /// <summary>Hit·Clash·Bowl·ArmorBounce: 힘. WallBounce: 속도. GritGain·ChokePassed: 칸 수 또는 멈춘 횟수. BoxTilt·BoxCollapse·ChokePassed 의 Target: 길목 번호.</summary>
        public float Value { get; set; }
        public int Flags { get; set; }

        /// <summary>
        /// Target 이 고양이인 사건인가. 길목 번호(BoxTilt·BoxCollapse·ChokePassed)나 장치 번호(바람, 장화, 순찰 청소기, 거대 털실)를 적는 사건은 아니다:
        /// 그 번호가 어느 고양이의 번호와 같아도 그 고양이의 일이 아니다.
        /// </summary>
        public bool HasCatTarget
        {
            get
            {
                switch (Type)
                {
                    case SimEventType.BoxTilt:
                    case SimEventType.BoxCollapse:
                    case SimEventType.ChokePassed:
                    case SimEventType.WindWarn:
                    case SimEventType.WindBlow:
                    case SimEventType.BootWarn:
                    case SimEventType.BootStart:
                    case SimEventType.PatrolTurn:
                    case SimEventType.GiantYarnStart:
                        return false;
                    default:
                        return Target >= 0;
                }
            }
        }
    }
}
