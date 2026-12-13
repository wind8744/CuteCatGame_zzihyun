using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>
    /// CatStateMotion 의 값과 시각으로 트윈의 한 순간을 계산하는 순수 함수. 상태도 할당도 없다.
    /// 통통 튀기는 반 사인(|sin|)이고 발이 닿는 순간에 눌린다. 숨쉬기·흔들기·떨기는 사인이다. 세로로 늘이면 가로가 그 반만큼 준다.
    /// </summary>
    public static class CatTween
    {
        // 발이 닿는 순간에만 눌리게 하는 지수. 클수록 눌림이 닿는 순간에 몰린다. 그리는 모양의 값이고 밸런스 값이 아니다.
        private const float ContactSharpness = 4f;

        // 세로로 늘인 만큼 가로를 줄이는 비율. 부피가 대략 유지되어 보이게 한다.
        private const float WidthCompensation = 0.5f;

        private const float TwoPi = 2f * Mathf.PI;

        /// <summary>
        /// time 초째의 모양. envelope(0..1)는 모든 트윈의 세기에 곱한다 (1 이 원래 세기, 0 이 쉬는 자세).
        /// </summary>
        public static CatTweenFrame Evaluate(in CatStateMotion motion, float time, float envelope)
        {
            float strength = Mathf.Clamp01(envelope);

            float hop = 0f;
            float contact = 0f;
            if (motion.HopsPerSecond > 0f)
            {
                hop = Mathf.Abs(Mathf.Sin(Mathf.PI * motion.HopsPerSecond * time));
                contact = Mathf.Pow(1f - hop, ContactSharpness);
            }

            float y = (motion.Lift + motion.HopHeight * hop) * strength;
            float x = motion.Shake * Wave(motion.ShakesPerSecond, time) * strength;

            float stretch = (motion.Stretch - motion.Squash * contact) * strength;
            float breath = motion.Breath * Wave(motion.BreathsPerSecond, time) * strength;
            float height = (1f + stretch) * (1f + breath);
            float width = (1f - stretch * WidthCompensation) * (1f - breath * WidthCompensation);

            float angle = motion.SwayDegrees * Wave(motion.SwaysPerSecond, time) * strength;
            return new CatTweenFrame(new Vector2(x, y), new Vector2(width, height), angle);
        }

        // 초당 rate 번 되풀이하는 사인. rate 가 0 이면 0 이다.
        private static float Wave(float rate, float time)
        {
            return rate > 0f ? Mathf.Sin(TwoPi * rate * time) : 0f;
        }
    }
}
