using UnityEngine;

namespace CatGames.CatMakja.View
{
    /// <summary>지나쳤다가 돌아오는 값 하나 (감쇠 스프링). 할당이 없다.</summary>
    internal struct Spring
    {
        // 프레임이 길어도 튀어 나가지 않게 잘게 나눠 센다
        private const float MaxStep = 1f / 120f;
        private const int MaxSteps = 12;

        private float _velocity;

        public float Value { get; private set; }

        public void Reset()
        {
            Value = 0f;
            _velocity = 0f;
        }

        /// <summary>순간의 힘을 준다 (값의 빠르기, 초당).</summary>
        public void Kick(float velocity)
        {
            _velocity += velocity;
        }

        /// <summary>target 으로 나아간다. frequency 는 빠르기(rad/s), damping 은 1 이면 지나치지 않는다.</summary>
        public void Step(float target, float frequency, float damping, float limit, float deltaTime)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(deltaTime / MaxStep), 0, MaxSteps);
            float dt = steps > 0 ? deltaTime / steps : 0f;
            for (int i = 0; i < steps; i++)
            {
                _velocity += (frequency * frequency * (target - Value) - 2f * damping * frequency * _velocity) * dt;
                Value += _velocity * dt;
            }

            if (Mathf.Abs(Value) <= limit) return;
            Value = Mathf.Clamp(Value, -limit, limit);
            _velocity = 0f;
        }
    }
}
