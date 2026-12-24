namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 판의 시간을 만지는 느낌 값 (허브 §7.3): 히트스톱과 결정 장면의 슬로모션. SO_FeelSettings_Main 에서 복사해 온다 (Sim 은 SO 를 모른다).
    /// 오프라인의 감독과 온라인의 넷 스텝이 같은 값과 같은 규칙 (FeelRules) 을 쓴다 (M2 §3.4).
    /// </summary>
    public sealed class FeelTuning
    {
        // 히트스톱 (초)
        public float HitStopShove { get; set; }
        public float HitStopChargeMin { get; set; }
        public float HitStopChargeMax { get; set; }
        public float HitStopCap { get; set; }
        public float HitStopRepeatWindow { get; set; }
        public float HitStopRepeatScale { get; set; }

        // 슬로모션
        public float SlowScale { get; set; }
        public float SlowSeconds { get; set; }
        public int SlowPerTurn { get; set; }
        public float SlowRestSeconds { get; set; }
        public float SlowFinishRange { get; set; }
        public float SlowClockSeconds { get; set; }
        public float SlowRivalRange { get; set; }
        public float SlowBlockRange { get; set; }
    }
}
