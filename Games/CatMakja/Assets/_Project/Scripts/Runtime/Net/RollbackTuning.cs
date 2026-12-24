using System;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 롤백 세션의 수치 (M2 §3.1). 시뮬이 모르는 값이라 기기마다 달라도 판은 같지만, D 는 공정 때문에 방 전체가 같아야 해서 TurnSetup 에 실린다.
    /// S5 에서 SO 로 옮기고 흉내 지연으로 맞춘다.
    /// </summary>
    public sealed class RollbackTuning
    {
        private const double FramesPerSecond = 60.0;

        /// <summary>창 W: 예측 세계가 확정 세계보다 앞설 수 있는 프레임 수. 0 이면 지연 락스텝이다 (예측하지 않는다).</summary>
        public int Window { get; set; } = 8;

        /// <summary>멎었던 기기가 한 갱신에 따라잡는 프레임의 상한. 방장은 넘는 시간을 버린다 (함께 잃는다).</summary>
        public int MaxCatchUp { get; set; } = 8;

        /// <summary>손님이 방장의 프레임과 이만큼 (프레임) 넘게 어긋나면 한꺼번에 맞춘다. 그 안이면 SlewRate 로 조금씩.</summary>
        public double SnapFrames { get; set; } = 1.0;

        /// <summary>손님이 방장의 프레임을 따라가는 빠르기 (흐른 시간의 몫). 0.02 면 50 프레임에 한 프레임이다.</summary>
        public double SlewRate { get; set; } = 0.02;

        /// <summary>유예 (초): 이만큼 아무 묶음도 없으면 끊긴 것으로, 한 번의 갱신에 이만큼 넘게 흘렀으면 자리를 비운 것으로 본다.</summary>
        public double GraceSeconds { get; set; } = 3.0;

        /// <summary>자리를 비웠다 돌아온 손님이 걷지 않고 방장의 말을 기다리는 시간 (초).</summary>
        public double VerdictWaitSeconds { get; set; } = 0.5;

        /// <summary>방장이 시작 순간을 지금에서 이만큼 뒤로 잡는다 (초). 게임에서는 카메라 훑기가 이 시간이다.</summary>
        public double StartLeadSeconds { get; set; } = 0.25;

        /// <summary>장벽에서 준비가 이만큼 (초) 넘게 안 된 손님은 두고 시작한다.</summary>
        public double BarrierSeconds { get; set; } = 6.0;

        /// <summary>확정 해시를 견주는 프레임 간격. 시험과 개발 빌드는 1 (어긋난 첫 프레임이 나온다), 배포는 촘촘히. 끝 프레임은 늘 견준다.</summary>
        public int HashEvery { get; set; } = 10;

        /// <summary>시작 순간을 받기 전에 시계의 차를 이만큼은 재 둔다.</summary>
        public int MinClockSamples { get; set; } = 8;

        /// <summary>묶음 하나에 싣는 자리별 입력의 최대 프레임 수. 넘는 것은 다음 묶음에 간다.</summary>
        public int MaxRunFrames { get; set; } = 40;

        /// <summary>입력 기록이 처음 잡는 프레임 수 (턴 하나: 준비 + 45 초 + 멈춘 프레임).</summary>
        public int LogFrames { get; set; } = 6000;

        /// <summary>
        /// 늘 다시 돌기 (M2 검토 1.8): 갱신마다 예측 세계를 "확정 세계를 복사해 지금까지 다시 돈 것" 으로 만든다.
        /// 끄면 예측이 틀렸을 때만 다시 돈다. 켜면 예측 세계가 프레임 사이에 간직하는 것이 없다.
        /// </summary>
        public bool AlwaysResimulate { get; set; }

        /// <summary>D 를 고르는 범위와, 남기려는 되감기 깊이 (프레임).</summary>
        public int MinDelay { get; set; } = 1;
        public int MaxDelay { get; set; } = 3;
        public int TargetRollback { get; set; } = 3;

        /// <summary>
        /// 방의 D: 가장 먼 쌍의 한쪽 지연 (초) 에서 되감기 깊이가 TargetRollback 안팎이 되게 고른다. 2:2 의 손님끼리는 방장을 두 번 건넌 값을 넣는다.
        /// </summary>
        public int DelayFor(double farthestOneWaySeconds)
        {
            int frames = (int)Math.Ceiling(farthestOneWaySeconds * FramesPerSecond) - TargetRollback;
            return frames < MinDelay ? MinDelay : (frames > MaxDelay ? MaxDelay : frames);
        }
    }
}
