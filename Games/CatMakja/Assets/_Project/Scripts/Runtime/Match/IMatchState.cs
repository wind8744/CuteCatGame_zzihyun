using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 지금 도는 경기를 읽는 창: 구간, 기록, 배역, 두 세계. 소리, 진동, 중계, HUD 의 프레임, 임시 판의 HUD 가 이것만 읽는다.
    /// 혼자 하는 경기는 MatchDirector 가, 온라인 경기는 그쪽의 감독이 채운다. 읽기만 한다: 경기를 움직이는 일은 여기에 없다.
    /// 세계는 둘이다. World (IMatchScene) 는 화면에 보이는 세계이고 Confirmed 는 되돌아가지 않는 세계다.
    /// 느낌 (자리, 자세, 이어지는 소리) 은 보이는 세계를, 기록 (중계, 시계의 소리, 판정) 은 확정된 세계와 IsTurnOver 를 읽는다.
    /// 혼자 하는 경기에서는 두 세계가 같은 것이다.
    /// </summary>
    public interface IMatchState : IMatchScene
    {
        MatchStage Stage { get; }

        /// <summary>지금 구간을 눌러 넘길 수 있는가.</summary>
        bool CanSkip { get; }

        /// <summary>지금 이모트를 보낼 수 있는가. 온라인 경기의 카드와 결과에서만 참이다.</summary>
        bool CanEmote { get; }

        /// <summary>남을 기다리느라 경기가 서 있는가. 혼자 하는 경기에서는 늘 거짓이다.</summary>
        bool IsWaiting { get; }

        /// <summary>시뮬레이션이 선 구간(카드)이 저절로 넘어가기까지 남은 몫 (0..1).</summary>
        float CardLeft { get; }

        /// <summary>결정 장면을 늦추고 있는가.</summary>
        bool IsSlow { get; }

        /// <summary>내 고양이의 기 모음이 준비됐는가 (모아 치기가 되는 문턱을 넘었다). 그 순간의 소리와 진동이 이 가장자리를 듣는다.</summary>
        bool IsChargeReady { get; }

        /// <summary>확정된 세계. 온라인에서는 보이는 세계보다 몇 프레임 뒤에 있고 되돌아가지 않는다.</summary>
        World Confirmed { get; }

        /// <summary>전반에 우리 팀이 달렸는가.</summary>
        bool PlayerRunsFirst { get; }

        /// <summary>전반과 후반의 기록이 정해졌는가.</summary>
        bool HasFirstRecord { get; }
        bool HasSecondRecord { get; }
        TurnRecord SecondRecord { get; }

        /// <summary>후반에, 전반 기록이 같은 시각에 있던 자리 (0..1).</summary>
        float GhostProgress { get; }

        /// <summary>내가 가져온 소품. 없으면 None 이다.</summary>
        ItemKind PlayerItem { get; }

        /// <summary>우리 팀과 상대 팀이 달린 길. 결과 카드가 나란히 다시 달린다.</summary>
        RunTrack PlayerTrack { get; }
        RunTrack EnemyTrack { get; }

        /// <summary>이번 턴의 가장 큰 장면. 없으면 점수가 0 이다.</summary>
        Highlight BestMoment { get; }

        /// <summary>다시 보기의 장면. 다시 보기가 없는 경기면 null 이다.</summary>
        ReplayScene Replay { get; }
    }
}
