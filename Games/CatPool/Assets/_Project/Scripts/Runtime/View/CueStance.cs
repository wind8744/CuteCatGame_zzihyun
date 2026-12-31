using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 흰 공을 치는 고양이가 설 데와 뻗을 앞다리. 발끝은 늘 흰 공의 바로 뒤이고, 몸은 곧장 뒤가 비었으면 거기에, 아니면 발끝을 축으로 옆으로 돌아 선다:
    /// 앉은 고양이에 포개지지 않고, 먼 난간을 넘어 창가에 서지 않고, 화면 밖으로 나가지 않는다. 당기는 동안에는 도는 각도가 바뀌지 않는다.
    /// </summary>
    internal readonly struct CueStance
    {
        /// <summary>다 뻗은 앞다리의 길이.</summary>
        public const float FullLeg = 0.17f;

        private const float Gap = 0.05f;
        private const float MostPull = 0.11f;

        // 몸의 한가운데는 앞다리의 뿌리에서 이만큼 뒤다
        private const float Behind = 0.045f;

        // 온몸의 폭의 반은 많아야 0.157 이고 난간 밖의 여백은 0.12 다: 이만큼 안쪽에 서면 화면 밖으로 잘리지 않는다
        private const float Inset = 0.04f;
        private const float NearEnd = 0.05f;
        private const float FarEnd = 0.03f;

        // 이보다 돌면 팔꿈치를 꺾고, 많아야 이만큼 꺾는다
        private const float StraightDegrees = 10f;
        private const float MostBend = 80f;
        private const float ForeShare = 0.72f;

        private const float StepDegrees = 15f;
        private const int Turns = 12;

        private CueStance(Vector2 tip, Vector2 way, float length, Vector2 body, Vector2 shot)
        {
            Shot = shot;
            Tip = tip;
            Way = way;
            Length = length;
            Body = body;
        }

        /// <summary>발끝.</summary>
        public Vector2 Tip { get; }

        /// <summary>치는 쪽. 옆으로 돌아 섰으면 앞다리의 쪽과 다르다.</summary>
        public Vector2 Shot { get; }

        /// <summary>앞다리가 뻗은 쪽.</summary>
        public Vector2 Way { get; }
        public float Length { get; }

        /// <summary>앞다리의 뿌리.</summary>
        public Vector2 Root => Tip - Way * Length;

        /// <summary>팔꿈치를 꺾어야 할 만큼 옆으로 돌아 섰나.</summary>
        public bool IsBent => Vector2.Angle(Way, Shot) > StraightDegrees;

        /// <summary>발이 가리키는 쪽. 치는 쪽이되, 팔이 꺾일 만큼만 꺾는다.</summary>
        public Vector2 Paw => IsBent ? (Vector2)Vector3.RotateTowards(Way, Shot, MostBend * Mathf.Deg2Rad, 0f) : Way;

        /// <summary>발이 달린 다리의 뒤끝. 곧게 뻗었으면 뿌리다.</summary>
        public Vector2 Elbow => IsBent ? Tip - Paw * (Length * ForeShare) : Root;

        /// <summary>몸의 한가운데.</summary>
        public Vector2 Body { get; }

        /// <summary>몸이 차지하는 네모. 꼬리 끝과 수염은 뺀다.</summary>
        public static Rect BodyAt(Vector2 middle)
        {
            const float Half = 0.105f;
            const float Under = 0.075f;
            const float Over = 0.105f;
            return new Rect(middle.x - Half, middle.y - Under, Half * 2f, Under + Over);
        }

        /// <param name="toward">치는 쪽 (길이 1).</param>
        /// <param name="power">당긴 세기 0–1.</param>
        /// <param name="other">비켜 설 고양이가 차지하는 네모 (SeatSpot.Body).</param>
        public static CueStance Find(PoolTable table, Vector2 cue, Vector2 toward, float power, Rect other)
        {
            float most = PullRoom(table, cue, toward, other);
            Vector2 near = cue - toward * Gap;
            Vector2 far = near - toward * most;
            Vector2 tip = near - toward * Mathf.Min(most, MostPull * power);

            // 모자라면 다리를 덜 뻗고 선다
            const float Shorter = 0.75f;
            for (float length = FullLeg; length > FullLeg * 0.5f; length *= Shorter)
            {
                for (int i = 0; i <= Turns * 2; i++)
                {
                    float degrees = (i + 1) / 2 * StepDegrees * (i % 2 == 0 ? 1f : -1f);
                    Vector2 way = Quaternion.Euler(0f, 0f, degrees) * toward;
                    if (IsFree(table, near, way, length, other) && IsFree(table, far, way, length, other)) return new CueStance(tip, way, length, tip - way * (length + Behind), toward);
                }
            }

            // 어디에도 틈이 없으면 곧장 뒤에 서되 당구대를 벗어나지 않는다
            Vector2 body = tip - toward * (FullLeg + Behind);
            body.x = Mathf.Clamp(body.x, Inset, (float)table.Width - Inset);
            body.y = Mathf.Clamp(body.y, -NearEnd, (float)table.Length - FarEnd);
            Vector2 reach = tip - body;
            return new CueStance(tip, reach.normalized, Mathf.Max(FullLeg * 0.5f, reach.magnitude - Behind), body, toward);
        }

        // 발끝이 화면 밖이나 앉은 고양이의 몸까지 물러나지 않게 당기는 길이
        private static float PullRoom(PoolTable table, Vector2 cue, Vector2 toward, Rect other)
        {
            const float Outside = 0.075f;
            const float Step = 0.01f;
            float room = Mathf.Min(RoomBehind(cue.x, toward.x, (float)table.Width, Outside), RoomBehind(cue.y, toward.y, (float)table.Length, Outside)) - Gap;
            float most = Mathf.Clamp(room, 0f, MostPull);
            for (float pull = 0f; pull < most; pull += Step)
            {
                if (other.Contains(cue - toward * (Gap + pull))) return Mathf.Max(0f, pull - Step);
            }

            return most;
        }

        private static float RoomBehind(float at, float toward, float size, float outside)
        {
            const float Still = 1e-3f;
            if (Mathf.Abs(toward) < Still) return float.PositiveInfinity;
            return toward > 0f ? (at + outside) / toward : (at - size - outside) / toward;
        }

        private static bool IsFree(PoolTable table, Vector2 tip, Vector2 way, float length, Rect other)
        {
            Vector2 body = tip - way * (length + Behind);
            if (body.x < Inset || body.x > table.Width - Inset || body.y < -NearEnd || body.y > table.Length - FarEnd) return false;
            return !BodyAt(body).Overlaps(other) && !other.Contains(tip - way * (length * 0.5f));
        }
    }
}
