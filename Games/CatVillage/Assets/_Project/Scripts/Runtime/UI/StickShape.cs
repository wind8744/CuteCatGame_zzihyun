using UnityEngine;

namespace CatGames.CatVillage.UI
{
    /// <summary>떠 있는 조이스틱의 모양 계산 (M10d). 데드존과 다시 늘림, 원 밖으로 끌 때 따라오는 중심, 가상 스틱의 데드존을 지우는 역변환. 순수 함수이고 할당이 없다.</summary>
    public static class StickShape
    {
        /// <summary>
        /// 중심에서 손가락까지의 offset 을 스틱 값(길이 0..1)으로. 반지름의 deadZone 비율 안은 0, 밖은 0..1 로 다시 늘린다.
        /// </summary>
        public static Vector2 Shape(Vector2 offset, float radius, float deadZone)
        {
            float length = offset.magnitude;
            float dead = radius * deadZone;
            if (length <= dead || radius <= dead)
            {
                return Vector2.zero;
            }

            float scaled = Mathf.Clamp01((length - dead) / (radius - dead));
            return offset / length * scaled;
        }

        /// <summary>손가락이 중심에서 radius 보다 멀면 손가락 쪽으로 끌려간 새 중심 (손가락과 radius 만큼 떨어진 자리). 아니면 그대로.</summary>
        public static Vector2 FollowCenter(Vector2 center, Vector2 finger, float radius)
        {
            Vector2 offset = finger - center;
            float length = offset.magnitude;
            if (length <= radius)
            {
                return center;
            }

            return finger - offset / length * radius;
        }

        /// <summary>
        /// 모양 계산을 마친 값(shaped, 길이 0..1)을 가상 게임패드 스틱에 쓸 값으로. 게임패드 스틱에는 장치의 데드존(stickDeadzone, min..max)이 늘 걸리므로
        /// 그 역을 미리 씌워, 읽는 쪽(Move 액션)이 shaped 를 그대로 받게 한다. 그래서 데드존은 StickShape 의 것 하나만 걸린다 (화면 조이스틱의 실효 데드존 = SO 값).
        /// 0 은 0 이다. min·max 가 맞지 않으면(max ≤ min) shaped 를 그대로 준다.
        /// </summary>
        public static Vector2 ToStickControl(Vector2 shaped, float deadzoneMin, float deadzoneMax)
        {
            float length = shaped.magnitude;
            if (length <= 0f || deadzoneMax <= deadzoneMin)
            {
                return shaped;
            }

            float raw = deadzoneMin + Mathf.Min(length, 1f) * (deadzoneMax - deadzoneMin);
            return shaped / length * raw;
        }
    }
}
