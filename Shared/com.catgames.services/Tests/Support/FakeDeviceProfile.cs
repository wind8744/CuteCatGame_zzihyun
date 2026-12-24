namespace CatGames.Net.TestSupport
{
    /// <summary>가짜 기기 하나의 사정: 언제 시작하고, 얼마나 자주 그리고, 얼마나 멎는가.</summary>
    public struct FakeDeviceProfile
    {
        /// <summary>첫 갱신이 이만큼 늦다 (초).</summary>
        public double StartSkew { get; set; }

        /// <summary>렌더 주기 (Hz): 30, 60, 120.</summary>
        public double Hz { get; set; }

        /// <summary>주기가 들쭉날쭉한 정도 (0..1): 갱신마다 주기의 ±이만큼.</summary>
        public double PeriodJitter { get; set; }

        /// <summary>갱신마다 멎을 확률과 그 길이 (초). 50–800 ms 의 걸림.</summary>
        public double HiccupChance { get; set; }
        public double HiccupMin { get; set; }
        public double HiccupMax { get; set; }

        /// <summary>갱신마다 뒤로 갈 확률과 그 길이 (초). 1–5 초의 자리 비움.</summary>
        public double AwayChance { get; set; }
        public double AwayMin { get; set; }
        public double AwayMax { get; set; }

        /// <summary>60 Hz 로 고르게 도는 기기.</summary>
        public static FakeDeviceProfile Steady => new FakeDeviceProfile { Hz = 60.0 };
    }
}
