using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>뷰가 그리는 한 장면: 세계와 그것을 어떻게 보일지. 지금 도는 경기 (IMatchState) 와 다시 보기 (ReplayScene) 가 같은 모습으로 낸다.</summary>
    public interface IMatchScene
    {
        World World { get; }

        /// <summary>0 = 전반, 1 = 후반.</summary>
        int Half { get; }

        /// <summary>이번 턴에 우리 팀이 달리는가.</summary>
        bool PlayerRuns { get; }

        /// <summary>세계 안에서 내 고양이의 번호. 내가 이번 턴의 판에 없으면 MatchSeat.Absent 다 (온라인에서 같은 편의 사람이 달리는 턴).</summary>
        int PlayerCat { get; }

        /// <summary>화면과 귀가 따라가는 고양이: 내 고양이, 내가 판에 없으면 우리 편의 달리는 고양이다. 늘 판 위의 번호다.</summary>
        int FocusCat { get; }

        /// <summary>이번 턴의 세계에서 내 팀의 번호. 턴마다 다를 수 있다 (혼자 하는 경기는 늘 0 이고, 온라인은 달리는 쪽이 0 이다).</summary>
        int PlayerTeam { get; }

        /// <summary>함께 막는 짝꿍의 번호와 그가 지키러 가는 자리. 없으면 −1 이다.</summary>
        int PartnerCat { get; }
        float PartnerPostX { get; }
        float PartnerPostY { get; }

        /// <summary>전반의 기록과 승패. 정해진 뒤에만 뜻이 있다.</summary>
        TurnRecord FirstRecord { get; }
        bool PlayerWon { get; }

        /// <summary>
        /// 이 턴이 끝난 것이 확정됐는가. 판정의 그림 (기쁨과 시무룩, 색종이, 관중) 은 세계의 Phase 가 아니라 이것을 따른다:
        /// 온라인의 보이는 세계는 먼저 끝났다가 되돌아올 수 있다.
        /// </summary>
        bool IsTurnOver { get; }

        /// <summary>이 장면에 들어선 뒤의 시간 (초).</summary>
        float StageTime { get; }

        /// <summary>판의 시간이 흐르는 배율 (슬로모션과 다시 보기는 1 보다 작다).</summary>
        float TimeScale { get; }

        /// <summary>맞은 순간이라 판이 멈춰 있는가.</summary>
        bool HitStopActive { get; }

        /// <summary>그릴 자리가 마지막 틱보다 얼마나 뒤인가 (초, 0..1/60).</summary>
        float DrawLag { get; }

        /// <summary>그 고양이를 그릴 자리 (앞 틱과 마지막 틱 사이).</summary>
        float DrawX(int cat);
        float DrawY(int cat);

        /// <summary>그 고양이가 졸고 있는가, 한눈을 파는가.</summary>
        bool IsDozing(int cat);
        bool IsGazing(int cat);

        /// <summary>
        /// 그 고양이가 미리 보이는 시동 중인가: 세계에서는 아직 서 있지만 그림과 소리는 시동을 건 것으로 친다.
        /// 온라인에서 내 누름이 입력 지연만큼 뒤에 세계에 드는 동안이다. 그 밖에는 늘 거짓이다.
        /// </summary>
        bool IsStarting(int cat);
    }
}
