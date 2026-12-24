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

        // 결정 장면의 조건은 온라인의 넷 스텝과 한 벌이다 (FeelRules). 값은 감독이 턴마다 에셋에서 옮겨 적는다.
        private readonly FeelTuning _tuning;
        private float _left;
        private float _rest;
        private int _used;

        // 걷는 고양이의 속도 값은 0 이라, 올라가는 중인지는 앞 틱의 자리와 견주어 안다
        private float _lastY;
        private bool _isRising;

        public SlowMotion(FeelSettingsAsset feel, FeelTuning tuning)
        {
            _feel = feel;
            _tuning = tuning;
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
            if (!FeelRules.IsDecisive(world, _tuning, secondsLeft, _isRising)) return;
            _left = _feel.SlowSeconds;
            _rest = _feel.SlowRestSeconds;
            _used++;
        }
    }
}
