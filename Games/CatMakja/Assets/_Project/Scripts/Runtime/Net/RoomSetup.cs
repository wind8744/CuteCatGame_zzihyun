using System;

namespace CatGames.CatMakja.Net
{
    /// <summary>방 하나를 차리는 값: 이 빌드의 목록과 지문, 규칙, 그리고 기다리는 시간들. 수치는 판에 닿지 않아 기기마다 달라도 된다.</summary>
    public sealed class RoomSetup
    {
        public RoomSetup(RoomLimits limits, RoomIdentity identity)
        {
            Limits = limits ?? throw new ArgumentNullException(nameof(limits));
            Identity = identity;
        }

        public RoomLimits Limits { get; }
        public RoomIdentity Identity { get; }

        /// <summary>시작할 수 있는 모양과 사람 수의 규칙.</summary>
        public RoomRules Rules { get; set; } = new RoomRules();

        /// <summary>방장이 입력 지연 D 를 고를 때 쓰는 롤백 수치 (RollbackTuning.DelayFor).</summary>
        public RollbackTuning Rollback { get; set; } = new RollbackTuning();

        /// <summary>
        /// 방의 씨앗 (방장만 쓴다). 경기마다의 씨앗이 여기서 나온다. 방을 만드는 쪽이 앱의 씨앗 흐름 (MatchSeeds) 에서 하나 꺼내 준다:
        /// 방장이 0 인 채로 방을 열면 던진다 (모든 방의 첫 판이 같은 판이 되지 않게). 손님의 것은 쓰이지 않는다.
        /// </summary>
        public uint Seed { get; set; }

        /// <summary>들어갈 때의 내 털.</summary>
        public int Fur { get; set; }

        /// <summary>손님이 인사의 답을 이만큼 (초) 기다린다. 넘으면 닫는다 (RoomEnd.NoAnswer).</summary>
        public double GreetSeconds { get; set; } = 8.0;

        /// <summary>
        /// 상대에게서 이만큼 (초) 아무것도 못 들으면 잃은 것으로 본다: 방장은 그 손님의 자리를 비우고, 손님은 방을 닫는다.
        /// 이 기기가 멎어 있던 시간은 세지 않는다. 링크의 살아 있음 (0.25 초마다) 보다 넉넉히 길고 전송의 끊김 기한 (30 초) 보다 짧다.
        /// </summary>
        public double SilenceSeconds { get; set; } = 10.0;

        /// <summary>
        /// 시작한 경기를 모두가 열 때까지 기다리는 시간의 상한 (초). 그동안은 아직 열지 못한 기기의 침묵을 잃은 것으로 보지 않는다 (씬을 읽는 기기는
        /// 말이 없다). 넘으면 방장이 못 연 손님의 자리를 비우고 (RoomEnd.SlowLoad) 경기를 거둔다 (Room.MatchCanceled). 전송의 끊김 기한 (30 초) 보다 짧다.
        /// 0 이하면 기다리지 않는다: 시작한 경기가 곧바로 흐른다 (씬이 없는 시험).
        /// </summary>
        public double LoadSeconds { get; set; } = 25.0;

        /// <summary>
        /// 방장이 받지 않거나 내보낸 기기의 연결을 끊기 전에 기다리는 시간 (초): 거절의 까닭이 줄을 떠난 뒤로 잰다 (끊으면 가던 말이 닿는다는 보장이 없다).
        /// 끊어야 그 기기의 번호가 빈다: 꽉 찬 방에서 죽은 손님의 자리가 전송의 끊김 기한 (30 초) 을 기다리지 않는다.
        /// </summary>
        public double KickSeconds { get; set; } = 1.0;

        /// <summary>거절의 까닭이 이만큼 (초) 줄을 떠나지 못하면 (그 기기가 받지 않는다) 기다리지 않고 끊는다.</summary>
        public double KickGiveUpSeconds { get; set; } = 5.0;

        /// <summary>
        /// 방장이 이어진 기기의 인사를 이만큼 (초) 기다린다. 그때까지 방에 받지도 거절하지도 못한 연결 (인사가 없다, 읽을 수 없는 인사만 왔다) 은 끊는다:
        /// 말 없는 연결이 번호를 쥐고 있지 않는다. 손님이 인사의 답을 기다리는 시간 (GreetSeconds) 의 두 배쯤이라 느린 망의 손님이 인사 전에 끊기지 않고,
        /// 전송의 끊김 기한 (30 초) 보다 짧다. 0 이하면 끊지 않는다.
        /// </summary>
        public double HelloSeconds { get; set; } = 15.0;

        /// <summary>
        /// 한 손님의 청을 한꺼번에 이만큼까지 받고, 그 뒤로는 AskRefillPerSecond 로 다시 찬다. 넘는 청은 넣지 않고 그 손님에게만 Busy 로 답한다.
        /// 경기를 열었다는 말 (Loaded) 과 결과 뒤의 첫 뜻 (Vote) 은 이 몫을 쓰지 않는다.
        /// </summary>
        public int AskBurst { get; set; } = 12;

        /// <summary>한 손님이 꾸준히 낼 수 있는 청의 수 (초마다). 사람의 손보다 넉넉하다: 넘는 것은 고장 났거나 못된 기기다.</summary>
        public double AskRefillPerSecond { get; set; } = 6.0;
    }
}
