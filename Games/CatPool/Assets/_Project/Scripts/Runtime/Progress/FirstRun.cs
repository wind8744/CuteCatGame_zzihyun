using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.Core;

namespace CatGames.CatPool.Progress
{
    /// <summary>처음 켠 앱인가 (허브 §10.3): 그러면 타이틀을 거치지 않고 고양이가 창으로 들어온다.</summary>
    public static class FirstRun
    {
        /// <summary>아직 들어오는 장면을 보지 않았고 아무것도 한 적이 없다. 서비스가 등록된 뒤에 묻는다.</summary>
        public static bool IsPending
        {
            get
            {
                var night = Services.Get<NightBook>();
                return !Services.Get<FirstTips>().IsTold(FirstTip.CameIn)
                    && !Services.Get<MatchBook>().HasMatch
                    && night.Now == NightHours.First
                    && night.MarkOf(NightHours.First).Losses == 0;
            }
        }
    }
}
