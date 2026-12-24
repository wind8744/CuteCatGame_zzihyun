using System;

namespace CatGames.CatMakja.Net
{
    /// <summary>세션 하나의 통계 (M2 §4 S3: 되감기 깊이, 멈춤, 창 끝, 시계). 화면에 닿지 않는다.</summary>
    public sealed class SessionStats
    {
        private const int MaxDepth = 32;

        private readonly int[] _depths = new int[MaxDepth + 1];

        /// <summary>프레임이 흐르는 동안의 갱신 수와 만든 프레임 수.</summary>
        public int Updates { get; internal set; }
        public int Frames { get; internal set; }

        /// <summary>되감아 다시 돈 횟수와 그때 다시 돈 프레임의 합.</summary>
        public int Rollbacks { get; internal set; }
        public long ResimulatedFrames { get; internal set; }
        public int DeepestRollback { get; internal set; }

        /// <summary>
        /// 창이 차서 프레임을 하나도 못 만든 갱신의 수, 멈춤의 횟수, 가장 긴 멈춤과 멈춘 시간의 합 (초).
        /// 멈춤은 "밀린 프레임을 다 못 만든 갱신이 이어진 구간" 이다: 아주 선 것뿐 아니라 창에 막혀 느리게 가는 것도 든다.
        /// </summary>
        public int StalledUpdates { get; internal set; }
        public int Stalls { get; internal set; }
        public double LongestStall { get; internal set; }
        public double StalledSeconds { get; internal set; }

        /// <summary>갱신을 마쳤을 때 예측 세계가 창 끝 (C + W) 에 붙어 있던 갱신의 수.</summary>
        public int WindowEndUpdates { get; internal set; }

        /// <summary>시계: 한꺼번에 맞춘 횟수 (손님), 버린 프레임의 수 (방장이 창에 막히거나 따라잡기 상한을 넘겨서).</summary>
        public int ClockSnaps { get; internal set; }
        public double DroppedFrames { get; internal set; }

        /// <summary>보낸 묶음과 바이트, 확인받지 못한 내 입력이 가장 길었던 프레임 수.</summary>
        public int PacketsSent { get; internal set; }
        public long BytesSent { get; internal set; }
        public int LongestUnacked { get; internal set; }

        /// <summary>버린 메시지: 망가졌거나 규약의 범위를 벗어난 것. 견주지 못하고 넘어간 해시 보고. (다른 턴의 메시지는 링크가 가른다: LinkStats.)</summary>
        public int Broken { get; internal set; }

        /// <summary>너무 먼 앞이라 이번에는 받지 않은 입력 프레임의 수 (보낸 쪽이 다시 보낸다).</summary>
        public int InputsDeferred { get; internal set; }
        public int HashesChecked { get; internal set; }
        public int HashesSkipped { get; internal set; }

        /// <summary>사건 장부: 예측에서 낸 것, 다시 돈 뒤에도 같은 것으로 본 것, 예측에 없어 확정 때 낸 것, 물린 것.</summary>
        public int EventsFelt { get; internal set; }
        public int EventsMatched { get; internal set; }
        public int EventsLate { get; internal set; }
        public int EventsRetracted { get; internal set; }

        /// <summary>깊이가 depth 프레임이던 되감기의 횟수 (마지막 칸은 그 이상).</summary>
        public int RollbacksOfDepth(int depth)
        {
            if (depth < 0) throw new ArgumentOutOfRangeException(nameof(depth));
            return _depths[depth > MaxDepth ? MaxDepth : depth];
        }

        internal void AddRollback(int depth, int resimulated)
        {
            Rollbacks++;
            ResimulatedFrames += resimulated;
            if (depth > DeepestRollback) DeepestRollback = depth;
            _depths[depth > MaxDepth ? MaxDepth : (depth < 0 ? 0 : depth)]++;
        }
    }
}
