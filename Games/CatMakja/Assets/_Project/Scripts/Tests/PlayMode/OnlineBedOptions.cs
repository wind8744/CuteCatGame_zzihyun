using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>온라인 경기 시험 한 판의 조건.</summary>
    internal sealed class OnlineBedOptions
    {
        /// <summary>경기의 씨앗.</summary>
        public uint Seed { get; set; } = 7u;

        /// <summary>이 기기가 방장인가.</summary>
        public bool IsHost { get; set; } = true;

        /// <summary>왕복 지연 (ms). 가짜 링크에는 한쪽 지연으로 그 반을 준다.</summary>
        public int RoundTripMs { get; set; }

        /// <summary>묶음마다 더해지는 흔들림 (초) 과 비신뢰 묶음이 사라지는 몫.</summary>
        public double Jitter { get; set; }
        public double Loss { get; set; }

        /// <summary>전반에 이 기기의 사람이 달리는가.</summary>
        public bool RunsFirst { get; set; } = true;

        /// <summary>코스와 AI 수준의 번호 (MatchMenuAsset 의 차례).</summary>
        public int Course { get; set; }
        public int Level { get; set; } = 1;

        /// <summary>두 사람이 고른 털 (HeroFursAsset 의 차례). 같으면 중계가 번호로 가른다.</summary>
        public int HostFur { get; set; }
        public int GuestFur { get; set; } = 1;

        /// <summary>두 사람의 소품.</summary>
        public ItemKind Item { get; set; } = ItemKind.Yarn;

        /// <summary>이 기기의 예측 세계를 프레임마다 확정 세계에서 다시 돌리는가.</summary>
        public bool AlwaysResimulates { get; set; }

        /// <summary>한쪽 지연 (초).</summary>
        public double OneWaySeconds => RoundTripMs / 2000.0;
    }
}
