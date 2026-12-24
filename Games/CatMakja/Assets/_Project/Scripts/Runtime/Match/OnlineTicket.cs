using System;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기로 Game 씬에 들어갈 때 쥐고 가는 것: 경기의 조건, 방의 링크, 롤백의 수치, 시계.
    /// 서비스로 올라와 있으면 Game 씬이 온라인 경기를 차린다. 올리는 것은 방 (S6) 의 일이고 아직 런타임에는 올리는 코드가 없다:
    /// 지금은 시험과 개발만 올린다 (배포 빌드에는 이 경기로 들어가는 길이 없다. SourceRulesTests 가 지킨다).
    /// 링크는 방의 것이라 경기가 닫지 않는다.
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
    }
}
