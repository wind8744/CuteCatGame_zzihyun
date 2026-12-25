using System;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기로 Game 씬에 들어갈 때 쥐고 가는 것: 경기의 조건, 방의 링크, 롤백의 수치, 시계.
    /// 서비스로 올라와 있으면 Game 씬이 온라인 경기를 차린다. 런타임에서 올리는 것은 방의 주인 (RoomDesk) 하나뿐이고, 그 밖에는 시험과 개발용 자동 대전이
    /// 올린다 (SourceRulesTests 가 지킨다). 링크는 방의 것이라 경기가 닫지 않는다.
    /// <para>
    /// 함께 시작하기 (M2 S6b): 올린 쪽이 IsHeld 를 켜 두면 경기는 판을 차린 뒤 (IsBuilt) 시작하지 않고 기다린다. 방의 사람이 모두 열었을 때
    /// 올린 쪽이 IsHeld 를 끄면 그 프레임에 시작한다 (IsRunning). 시작한 뒤로는 감독이 링크를 돌린다.
    /// </para>
    /// </summary>
    public sealed class OnlineTicket
    {
        /// <summary>clock 은 이 기기의 단조 시계 (초) 다. 없으면 앱이 켜진 뒤의 실제 시간을 쓴다. 시험은 가짜 방의 시계를 준다.</summary>
        public OnlineTicket(OnlinePlan plan, NetLink link, RollbackTuning tuning, Func<double> clock = null)
        {
            Plan = plan ?? throw new ArgumentNullException(nameof(plan));
            Link = link ?? throw new ArgumentNullException(nameof(link));
            Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Clock = clock;
        }

        public OnlinePlan Plan { get; }
        public NetLink Link { get; }
        public RollbackTuning Tuning { get; }
        public Func<double> Clock { get; }

        /// <summary>경기의 시작을 붙들어 둔다. 올린 쪽이 켜고 끈다. 끈 채로 올리면 씬이 열리는 대로 시작한다 (시험).</summary>
        public bool IsHeld { get; set; }

        /// <summary>Game 씬이 이 표로 판을 다 차렸다.</summary>
        public bool IsBuilt { get; internal set; }

        /// <summary>경기가 돌고 있다: 감독이 링크를 돌린다 (방의 주인은 그동안 링크를 돌리지 않는다). 씬이 내려가면 꺼진다.</summary>
        public bool IsRunning { get; internal set; }
    }
}
