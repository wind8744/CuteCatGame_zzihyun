using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 공이 고양이의 얼굴을 가리지 않게 그림만 비킨다 (허브 §12). 규칙의 자리는 그대로다.
    /// 얼굴과 공을 동그라미로 보고, 겹치는 만큼 얼굴을 공에서 밀어낸다.
    /// </summary>
    internal static class FaceGuard
    {
        /// <summary>얼굴의 반지름 (u). 귀는 빼고 뺨까지다. 그림을 줄이기 전의 값이다.</summary>
        public const float FaceRadius = 0.5f;

        /// <summary>공의 그림의 반지름 (u). 겉선까지다.</summary>
        public const float BallRadius = 0.27f;

        /// <summary>덮칠 수 있을 때 공을 두르는 고리의 반지름 (u).</summary>
        public const float RingRadius = 0.42f;

        /// <summary>그림이 규칙의 자리에서 벗어날 수 있는 가장 먼 거리 (u).</summary>
        public const float MostShift = 0.95f;

        /// <param name="face">비키지 않았을 때의 얼굴 가운데.</param>
        /// <param name="ballRadius">공과 그것을 두른 표시의 반지름.</param>
        /// <param name="scale">고양이 그림의 배율.</param>
        /// <returns>그림을 옮길 거리.</returns>
        public static Vector2 ShiftFor(Vector2 face, Vector2 ball, float ballRadius, float scale)
        {
            float room = FaceRadius * scale + ballRadius;
            Vector2 away = face - ball;
            float distance = away.magnitude;
            if (distance >= room) return Vector2.zero;
            Vector2 toward = distance > Mathf.Epsilon ? away / distance : Vector2.up;
            return toward * Mathf.Min(room - distance, MostShift);
        }

        /// <summary>공을 뛰어넘는 동안 위(이미 아래면 아래)로 더 비킬 거리. 옆으로 밀면 넘어가던 길이 끊긴다.</summary>
        public static Vector2 HopOver(Vector2 face, Vector2 ball, float scale)
        {
            float room = FaceRadius * scale + BallRadius;
            Vector2 away = face - ball;
            if (away.sqrMagnitude >= room * room) return Vector2.zero;
            float height = Mathf.Sqrt(room * room - away.x * away.x);
            return new Vector2(0f, (away.y >= 0f ? height : -height) - away.y);
        }
    }
}
