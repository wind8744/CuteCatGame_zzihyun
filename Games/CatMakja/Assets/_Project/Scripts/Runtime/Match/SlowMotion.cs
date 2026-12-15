using System;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 결정 장면의 슬로모션 (허브 §7.3): 간발의 완주와 마지막 순간의 막기에서 판의 시간을 잠깐 늦춘다.
    /// 늦추는 것은 화면의 시간이 틱으로 바뀌는 빠르기뿐이다. 틱의 수와 순서, 기록, 입력이 먹는 틱은 그대로다.
    /// </summary>
    internal sealed class SlowMotion
    {
        private readonly FeelSettingsAsset _feel;
        private float _left;
        private float _rest;
        private int _used;

        // 걷는 고양이의 속도 값은 0 이라, 올라가는 중인지는 앞 틱의 자리와 견주어 안다
        private float _lastY;
        private bool _isRising;

        public SlowMotion(FeelSettingsAsset feel)
        {
            _feel = feel;
        }

        public bool IsActive => _left > 0f;

        /// <summary>판의 시간이 흐르는 배율.</summary>
        public float Scale => IsActive ? _feel.SlowScale : 1f;

        public void BeginTurn()
        {
            _left = 0f;
            _rest = 0f;
            _used = 0;
            _lastY = float.MaxValue;
        }

        /// <summary>화면의 시간이 흘렀다 (히트스톱 동안에는 부르지 않는다).</summary>
        public void Pass(float deltaTime)
        {
            _left = Math.Max(0f, _left - deltaTime);
            if (!IsActive) _rest = Math.Max(0f, _rest - deltaTime);
        }

        /// <summary>한 틱이 끝났다. 결정 장면이면 늦추기 시작한다.</summary>
        public void Observe(World world, float secondsLeft)
        {
            _isRising = world.Runner.Y > _lastY;
            _lastY = world.Runner.Y;
            if (IsActive || _rest > 0f || _used >= _feel.SlowPerTurn || world.Phase != TurnPhase.Run) return;
            if (!IsPhotoFinish(world, secondsLeft) && !IsLastStop(world, secondsLeft)) return;
            _left = _feel.SlowSeconds;
            _rest = _feel.SlowRestSeconds;
            _used++;
        }

        // 선(결승선이나 넘어야 할 기록)이 코앞인데, 시간이 다 됐거나 막는 고양이가 바로 곁이다
        private bool IsPhotoFinish(World world, float secondsLeft)
        {
            CatBody runner = world.Runner;
            float left = LineY(world) - runner.Y;
            if (left <= 0f || left > _feel.SlowFinishRange || !_isRising) return false;
            return secondsLeft <= _feel.SlowClockSeconds || HasRivalNear(world, runner);
        }

        // 선을 조금 남기고 깃발 고양이가 막혔다
        private bool IsLastStop(World world, float secondsLeft)
        {
            CatBody runner = world.Runner;
            float left = LineY(world) - runner.Y;
            bool isLate = secondsLeft <= _feel.SlowClockSeconds && left <= _feel.SlowBlockRange * 2f;
            if (left > _feel.SlowBlockRange && !isLate) return false;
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

        private bool HasRivalNear(World world, CatBody runner)
        {
            for (int i = 1; i < world.CatCount; i++)
            {
                CatBody rival = world.GetCat(i);
                if (rival.Tumbling) continue;
                float dx = rival.X - runner.X;
                float dy = rival.Y - runner.Y;
                if (dx * dx + dy * dy <= _feel.SlowRivalRange * _feel.SlowRivalRange) return true;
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
