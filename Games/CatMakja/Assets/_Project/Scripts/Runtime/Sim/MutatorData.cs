namespace CatGames.CatMakja.Sim
{
    /// <summary>변형 규칙 하나 (허브 §11.2). 쓰지 않는 칸은 0 이다. SO_Mutator_* 에서 복사해 온다.</summary>
    public sealed class MutatorData
    {
        public string Name { get; set; }

        /// <summary>풍선 날: 날아가는 빠르기에 곱한다 (0 이면 그대로). 1.3 이면 거리가 1.5배다.</summary>
        public float LaunchScale { get; set; }

        /// <summary>오이 풍년: 길목과 길목 사이마다 미리 놓이는 오이의 수.</summary>
        public int CucumbersPerSection { get; set; }

        /// <summary>미리 놓인 오이가 가운데에서 벗어난 거리.</summary>
        public float CucumberAside { get; set; }

        /// <summary>소품 잔치: 이 시간마다 소품이 다시 찬다 (초).</summary>
        public float ItemRefillSeconds { get; set; }

        // 거대 털실: 이 시간마다 결승선에서 굴러 내려온다
        public float YarnEverySeconds { get; set; }
        public float YarnRadius { get; set; }
        public float YarnSpeed { get; set; }
        public float YarnPower { get; set; }

        /// <summary>가운데와 양옆을 번갈아 구르는 줄의 거리.</summary>
        public float YarnLane { get; set; }
    }
}
