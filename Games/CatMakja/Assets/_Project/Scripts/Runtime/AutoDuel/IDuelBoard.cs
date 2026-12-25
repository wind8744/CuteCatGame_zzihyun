using System;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 자동 대전이 경기를 올리는 판: 이 빌드의 목록과 지문을 읽어 주고, 방이 낸 차림으로 경기를 열고, 한 프레임씩 걷는다.
    /// 앱에서는 진짜 씬이다 (SceneBoard). 시험은 화면 없는 판을 끼워 한 프로세스 안에서 두 기기를 돌린다.
    /// </summary>
    public interface IDuelBoard
    {
        /// <summary>방을 열 수 있는가: Limits 와 Identity 가 읽혔다. 그 전에는 Poll 을 프레임마다 부른다.</summary>
        bool IsReady { get; }

        /// <summary>이 빌드에서 고를 수 있는 것 (방의 한도).</summary>
        RoomLimits Limits { get; }

        /// <summary>이 기기가 어떤 판을 내는가 (방장이 견준다).</summary>
        RoomIdentity Identity { get; }

        /// <summary>경기의 판이 차려졌는가. Open 뒤에 Poll 을 프레임마다 부르면 참이 된다. 아직 시작하지 않았다: 방의 모두가 차리면 Begin 을 부른다.</summary>
        bool IsOpen { get; }

        /// <summary>열린 경기. 열리기 전에는 null 이다.</summary>
        OnlineDirector Match { get; }

        /// <summary>준비와 여는 일을 한 프레임 나아가게 한다 (씬이 열리기를 기다린다).</summary>
        void Poll();

        /// <summary>그 차림의 경기를 열기 시작한다. 링크는 방의 것이고, clock 은 이 기기의 단조 시계다.</summary>
        void Open(OnlinePlan plan, NetLink link, RollbackTuning tuning, Func<double> clock);

        /// <summary>차려 둔 경기를 시작시킨다: 방의 모두가 판을 차렸다 (RoomState.IsLive). 그 전에는 Step 을 부르지 않는다.</summary>
        void Begin();

        /// <summary>열린 경기를 한 프레임 걷는다: 손이 입력을 내고 경기가 받는다. 링크는 경기가 돌린다.</summary>
        void Step(float deltaTime, double now);
    }
}
