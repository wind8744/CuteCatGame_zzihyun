using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 조이스틱 값에서 걷는 방향과 바라보는 방향을 정하는 순수 함수 (M10d). 할당이 없다.
    /// 걷는 방향은 여덟 방향의 단위 벡터(속도 한 가지), 바라보는 방향은 넷이고 둘 다 지금 방향을 히스테리시스로 붙든다.
    /// </summary>
    public static class SteerRules
    {
        // 여덟 방향 한 칸의 각 (도).
        private const float EighthDegrees = 45f;

        // 사분면의 반 (도). 히스테리시스가 0 이면 가까운 축을 고른다.
        private const float QuarterHalfDegrees = 45f;

        // 삼각함수의 찌꺼기를 0 으로 보는 한도. 축 방향의 다른 성분을 정확히 0 으로 만든다.
        private const float AxisEpsilon = 0.001f;

        /// <summary>입력을 가장 가까운 여덟 방향의 단위 벡터로. 0 이면 0.</summary>
        public static Vector2 ToEightWay(Vector2 input)
        {
            if (input.sqrMagnitude <= 0f)
            {
                return Vector2.zero;
            }

            float angle = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg;
            float snapped = Mathf.Round(angle / EighthDegrees) * EighthDegrees * Mathf.Deg2Rad;
            float x = Mathf.Cos(snapped);
            float y = Mathf.Sin(snapped);

            // 축 방향은 정확히 0 이 되게 한다 (줄 맞춤과 모서리 넘기기가 "곧게"를 0 으로 판정한다).
            return new Vector2(Mathf.Abs(x) < AxisEpsilon ? 0f : x, Mathf.Abs(y) < AxisEpsilon ? 0f : y);
        }

        /// <summary>
        /// 다음 걷는 방향 (여덟 방향의 단위 벡터). 입력이 0 이면 0. 지금 방향(current, 0 이면 없음)에서 22.5° + hysteresis 안이면 그대로,
        /// 아니면 입력에 가장 가까운 여덟 방향이다. 경계 근처에서 엄지가 떨려도 걷는 방향이 지그재그로 바뀌지 않는다.
        /// </summary>
        public static Vector2 NextEightWay(Vector2 current, Vector2 input, float hysteresisDegrees)
        {
            if (input.sqrMagnitude <= 0f)
            {
                return Vector2.zero;
            }

            if (current.sqrMagnitude > 0f && Vector2.Angle(current, input) <= EighthDegrees * 0.5f + hysteresisDegrees)
            {
                return current;
            }

            return ToEightWay(input);
        }

        /// <summary>
        /// 다음 바라보는 방향 (넷 가운데 하나). 입력이 0 이면 그대로다. 입력이 지금 방향에서 45° + hysteresis 안이면 그대로, 아니면 입력에 가까운 축이다.
        /// </summary>
        public static Vector2Int NextFacing(Vector2Int current, Vector2 input, float hysteresisDegrees)
        {
            if (input.sqrMagnitude <= 0f)
            {
                return current;
            }

            if (current != Vector2Int.zero
                && Vector2.Angle(current, input) <= QuarterHalfDegrees + hysteresisDegrees)
            {
                return current;
            }

            if (Mathf.Abs(input.x) >= Mathf.Abs(input.y))
            {
                return input.x > 0f ? Vector2Int.right : Vector2Int.left;
            }

            return input.y > 0f ? Vector2Int.up : Vector2Int.down;
        }
    }
}
