namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 판의 시간을 만지는 규칙의 한 벌 (M2 §3.4): 어떤 사건이 판을 얼마나 멈추는지, 어떤 순간이 결정 장면인지.
    /// 오프라인 (MatchDirector, SlowMotion: 초의 시계) 과 온라인 (NetStep: 프레임 일정) 이 함께 쓴다. 시계는 부르는 쪽의 것이다.
    /// </summary>
    public static class FeelRules
    {
        /// <summary>
        /// 그 사건이 판을 멈추는가. 멈추면 그 길이 (초). isRepeat 은 앞의 멈춤에서 HitStopRepeatWindow 가 지나지 않았는가다.
        /// </summary>
        public static bool TryHitStop(SimEvent e, SimTuning t, FeelTuning feel, bool isRepeat, out float seconds)
        {
            if (e.Type == SimEventType.Hit)
            {
                if ((e.Flags & SimEvent.FlagCharged) != 0)
                {
                    float span = t.ChargePowerMax - t.ChargePowerMin;
                    float k = span > 0f ? (e.Value - t.ChargePowerMin) / span : 1f;
                    k = k < 0f ? 0f : (k > 1f ? 1f : k);
                    seconds = feel.HitStopChargeMin + (feel.HitStopChargeMax - feel.HitStopChargeMin) * k;
                }
                else
                {
                    seconds = feel.HitStopShove;
                }
            }
            else if (IsShock(e.Type))
            {
                seconds = feel.HitStopShove;
            }
            else
            {
                seconds = 0f;
                return false;
            }

            if (isRepeat) seconds *= feel.HitStopRepeatScale;
            if (seconds > feel.HitStopCap) seconds = feel.HitStopCap;
            return true;
        }

        /// <summary>이 턴이 끝날 때까지 남은 시간 (초). 후반에 앞 팀이 완주했으면 그 기록까지다.</summary>
        public static float SecondsLeft(World world)
        {
            int ticks = world.HasChallenge && world.Challenge.Finished ? world.Challenge.Ticks : world.LimitTicks;
            int left = ticks - world.ClockTicks;
            return (left < 0 ? 0 : left) * SimTuning.Dt;
        }

        /// <summary>
        /// 방금 걸은 틱이 결정 장면인가: 간발의 완주이거나 마지막 순간의 막기. world.Events 는 그 걸음의 사건이어야 한다.
        /// isRising 은 깃발 고양이가 앞 틱보다 올라갔는가다 (걷는 고양이의 속도 값은 0 이라 부르는 쪽이 자리로 안다).
        /// </summary>
        public static bool IsDecisive(World world, FeelTuning feel, float secondsLeft, bool isRising)
        {
            return IsPhotoFinish(world, feel, secondsLeft, isRising) || IsLastStop(world, feel, secondsLeft);
        }

        // 모아 치기가 아니어도 판이 한 번 움찔하는 부딪침
        private static bool IsShock(SimEventType type)
        {
            switch (type)
            {
                case SimEventType.Clash:
                case SimEventType.ArmorBounce:
                case SimEventType.YarnHit:
                case SimEventType.YarnReturned:
                case SimEventType.ItemBlocked:
                case SimEventType.SpringBump:
                case SimEventType.CucumberScare:
                case SimEventType.VacuumBump:
                case SimEventType.VacuumCrash:
                case SimEventType.HazardBump:
                    return true;
                default:
                    return false;
            }
        }

        // 선(결승선이나 넘어야 할 기록)이 코앞인데, 시간이 다 됐거나 막는 고양이가 바로 곁이다
        private static bool IsPhotoFinish(World world, FeelTuning feel, float secondsLeft, bool isRising)
        {
            CatBody runner = world.Runner;
            float left = LineY(world) - runner.Y;
            if (left <= 0f || left > feel.SlowFinishRange || !isRising) return false;
            return secondsLeft <= feel.SlowClockSeconds || HasRivalNear(world, feel, runner);
        }

        // 선을 조금 남기고 깃발 고양이가 막혔다
        private static bool IsLastStop(World world, FeelTuning feel, float secondsLeft)
        {
            CatBody runner = world.Runner;
            float left = LineY(world) - runner.Y;
            bool isLate = secondsLeft <= feel.SlowClockSeconds && left <= feel.SlowBlockRange * 2f;
            if (left > feel.SlowBlockRange && !isLate) return false;
            SimEventBuffer events = world.Events;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Target == World.RunnerIndex && IsStop(events[i].Type)) return true;
            }

            return false;
        }

        private static float LineY(World world)
        {
            bool isRecord = world.HasChallenge && !world.Challenge.Finished;
            return isRecord ? world.Challenge.Progress * world.Course.Length : world.Course.Length;
        }

        private static bool HasRivalNear(World world, FeelTuning feel, CatBody runner)
        {
            for (int i = 1; i < world.CatCount; i++)
            {
                CatBody rival = world.GetCat(i);
                if (rival.Tumbling) continue;
                float dx = rival.X - runner.X;
                float dy = rival.Y - runner.Y;
                if (dx * dx + dy * dy <= feel.SlowRivalRange * feel.SlowRivalRange) return true;
            }

            return false;
        }

        private static bool IsStop(SimEventType type)
        {
            switch (type)
            {
                case SimEventType.Hit:
                case SimEventType.YarnHit:
                case SimEventType.SpringBump:
                case SimEventType.VacuumBump:
                case SimEventType.CucumberScare:
                case SimEventType.HazardBump:
                    return true;
                default:
                    return false;
            }
        }
    }
}
