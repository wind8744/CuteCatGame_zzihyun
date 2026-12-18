using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>담장 위의 관중(참새)이 들썩일 만한 일인가. 그림과 소리가 같은 답을 쓴다.</summary>
    internal static class CrowdMoment
    {
        public static bool IsBig(in SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Hit:
                    return (e.Flags & (SimEvent.FlagCharged | SimEvent.FlagOwnGoal)) != 0;
                case SimEventType.Bowl:
                case SimEventType.ArmorOn:
                case SimEventType.ArmorBounce:
                case SimEventType.BoxCollapse:
                case SimEventType.CucumberScare:
                case SimEventType.SpringLaunch:
                case SimEventType.HazardBump:
                case SimEventType.Fall:
                    return true;
                default:
                    return false;
            }
        }
    }
}
