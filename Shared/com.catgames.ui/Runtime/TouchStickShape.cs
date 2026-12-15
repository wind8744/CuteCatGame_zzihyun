using UnityEngine;

namespace CatGames.UI
{
    /// <summary>떠 있는 스틱의 모양 계산: 데드존, 원 밖으로 끌 때 따라오는 중심, 가상 게임패드의 데드존을 지우는 역변환. 순수 함수이고 할당이 없다.</summary>
    internal static class TouchStickShape
    {
        /// <summary>중심에서 손가락까지의 offset 을 스틱 값(길이 0..1)으로. 반지름의 deadZone 비율 안은 0, 밖은 0..1 로 다시 늘린다.</summary>
        public static Vector2 Shape(Vector2 offset, float radius, float deadZone)
        {
            float length = offset.magnitude;
            float dead = radius * deadZone;
            if (length <= dead || radius <= dead) return Vector2.zero;
            return offset / length * Mathf.Clamp01((length - dead) / (radius - dead));
        }

        /// <summary>손가락이 중심에서 radius 보다 멀면 손가락 쪽으로 끌려간 새 중심. 아니면 그대로.</summary>
        public static Vector2 FollowCenter(Vector2 center, Vector2 finger, float radius)
        {
            Vector2 offset = finger - center;
            float length = offset.magnitude;
            return length <= radius ? center : finger - offset / length * radius;
        }

        /// <summary>
        /// 가상 게임패드 스틱에 쓸 값. 게임패드 스틱에는 장치의 데드존(min..max)이 늘 걸리므로 그 역을 미리 씌워, 읽는 액션이 shaped 를 그대로 받게 한다.
        /// </summary>
        public static Vector2 ToStickControl(Vector2 shaped, float deadZoneMin, float deadZoneMax)
        {
            float length = shaped.magnitude;
            if (length <= 0f || deadZoneMax <= deadZoneMin) return shaped;
            return shaped / length * (deadZoneMin + Mathf.Min(length, 1f) * (deadZoneMax - deadZoneMin));
        }
    }
}
