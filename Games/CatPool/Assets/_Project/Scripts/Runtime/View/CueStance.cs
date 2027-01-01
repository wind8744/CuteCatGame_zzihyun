using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 흰 공을 치는 고양이의 자세와 자리. 앞발은 늘 흰 공의 바로 뒤에 있고, 몸은 앞발에서 이어진 그림이 차지하는 원들로 잰다:
    /// 화면 밖으로 나가지 않고, 먼 난간을 넘어 창가에 서지 않고, 앉은 고양이와 자는 고양이에 포개지지 않고, 겨눔선을 가리지 않는다. 구멍 위에는 되도록 서지 않는다.
    /// 곧장 뒤가 좁으면 앞발을 축으로 옆으로 돌아 서거나 덜 물러난다. 당기는 동안에는 자세가 바뀌지 않는다.
    /// </summary>
    internal readonly struct CueStance
    {
        /// <summary>그림 속의 앞다리가 뻗은 쪽 (도, 오른쪽이 0). ShoveBack 과 ShoveSide.</summary>
        public const float BackDegrees = 64f;
        public const float SideDegrees = -6f;

        // 그림의 한 픽셀 (주인공의 뛰는 배율). 고양이마다 조금 다른 몸은 아래의 원들이 모두 덮는다.
        private const float Dot = 0.00124f;

        // 앞발의 한가운데와 흰 공의 한가운데의 사이. 발끝이 공에 닿을 듯 말 듯 하다.
        private const float Gap = 0.073f;
        private const float MostPull = 0.11f;

        // 앞모습의 앞다리: 다 뻗은 길이와 좁을 때의 길이 (어깨에서 앞발의 한가운데까지)
        private const float FullReach = 0.112f;
        private const float ShortReach = 0.08f;

        // 난간 밖의 여백 (허브 §12): 옆 0.12, 위아래 0.15
        private const float SideRoom = 0.125f;
        private const float EndRoom = 0.15f;

        private const float StepDegrees = 10f;
        private const int Turns = 18;
        private const int Pulls = 3;

        private CueStance(CuePose pose, bool isFlipped, Vector2 paw, Vector2 shot, float armDegrees, float reach, float pull)
        {
            Pose = pose;
            IsFlipped = isFlipped;
            Paw = paw;
            Shot = shot;
            ArmDegrees = armDegrees;
            Reach = reach;
            Pull = pull;
        }

        public CuePose Pose { get; }

        /// <summary>그림을 좌우로 뒤집는다. 앞모습은 왼쪽 어깨로 뻗는다.</summary>
        public bool IsFlipped { get; }

        /// <summary>앞발의 한가운데.</summary>
        public Vector2 Paw { get; }

        /// <summary>치는 쪽. 옆으로 돌아 섰으면 앞다리의 쪽과 다르다.</summary>
        public Vector2 Shot { get; }

        /// <summary>앞다리가 뻗은 쪽 (도).</summary>
        public float ArmDegrees { get; }
        public Vector2 Arm => new Vector2(Mathf.Cos(ArmDegrees * Mathf.Deg2Rad), Mathf.Sin(ArmDegrees * Mathf.Deg2Rad));

        /// <summary>어깨에서 앞발의 한가운데까지. 앞모습에서만 쓴다.</summary>
        public float Reach { get; }

        /// <summary>앞모습의 어깨.</summary>
        public Vector2 Shoulder => Paw - Arm * Reach;

        /// <summary>끝까지 당겼을 때 물러나는 길이.</summary>
        public float Pull { get; }

        /// <summary>그림을 돌리는 각도. 앞모습은 돌리지 않는다.</summary>
        public float Degrees
        {
            get
            {
                if (Pose == CuePose.Front) return 0f;
                float drawn = Pose == CuePose.Back ? BackDegrees : SideDegrees;
                return IsFlipped ? Mathf.DeltaAngle(180f - drawn, ArmDegrees) : Mathf.DeltaAngle(drawn, ArmDegrees);
            }
        }

        /// <summary>몸의 한가운데. 뛰어온 고양이가 여기서 멈춘다.</summary>
        public Vector2 Body => CircleAt(1, out _);

        /// <summary>몸을 덮는 원의 수. 첫째가 머리, 둘째가 몸이고 나머지는 발과 꼬리다.</summary>
        public const int Circles = 5;

        /// <summary>몸을 덮는 원 하나.</summary>
        public Vector2 CircleAt(int index, out float radius)
        {
            Vector3 circle = Pose == CuePose.Back ? BackCircle(index) : Pose == CuePose.Side ? SideCircle(index) : FrontCircle(index);
            radius = circle.z * Dot;
            Vector2 off = new Vector2(IsFlipped ? -circle.x : circle.x, circle.y) * Dot;
            return Pose == CuePose.Front ? Shoulder + off : Paw + (Vector2)(Quaternion.Euler(0f, 0f, Degrees) * off);
        }

        /// <summary>그 세기만큼 물러난 자세.</summary>
        public CueStance PulledTo(Vector2 cue, float power) => new CueStance(Pose, IsFlipped, PawAt(cue, Shot, Pull * power), Shot, ArmDegrees, Reach, Pull);

        /// <param name="toward">치는 쪽 (길이 1).</param>
        /// <param name="other">비켜 설 고양이가 차지하는 네모 (SeatSpot.Body).</param>
        public static CueStance Find(PoolTable table, Vector2 cue, Vector2 toward, Rect other)
        {
            const float ShorterCost = 12f;
            const float ReachCost = 6f;
            float room = PullRoom(table, cue, toward, other);
            float shot = Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg;
            float least = float.PositiveInfinity;
            CueStance best = default;
            for (int p = 0; p < Pulls; p++)
            {
                float pull = room * (1f - p / (float)Pulls);
                Vector2 near = PawAt(cue, toward, 0f);
                for (int i = 0; i <= Turns * 2; i++)
                {
                    float turned = (i + 1) / 2 * StepDegrees;
                    if (turned + p * ShorterCost >= least) break;
                    float arm = Mathf.DeltaAngle(0f, shot + turned * (i % 2 == 0 ? 1f : -1f));
                    for (int kind = 0; kind < 8; kind++)
                    {
                        // 자세 셋을 좌우로, 앞모습은 짧은 다리로도
                        CuePose pose = kind < 2 ? CuePose.Back : kind < 4 ? CuePose.Side : CuePose.Front;
                        bool isFlipped = kind % 2 == 1;
                        bool isShort = kind >= 6;
                        var stance = new CueStance(pose, isFlipped, near, toward, arm, isShort ? ShortReach : FullReach, pull);
                        if (!stance.TryGetStrain(out float cost)) continue;
                        cost += turned + p * ShorterCost + (isShort ? ReachCost : 0f);
                        if (cost >= least) continue;
                        cost += stance.CostAt(table, cue, other);
                        if (cost >= least) continue;
                        cost += stance.PulledTo(cue, 1f).CostAt(table, cue, other);
                        if (cost >= least) continue;
                        least = cost;
                        best = stance;
                    }
                }
            }

            return best;
        }

        // 그 자세로 그쪽에 뻗을 수 있나. 그림을 많이 돌릴수록 어색하다.
        private bool TryGetStrain(out float cost)
        {
            const float MostTurn = 48f;
            const float TurnShare = 0.25f;
            const float FrontCost = 5f;
            const float FrontLow = 25f;
            cost = 0f;
            if (Pose != CuePose.Front)
            {
                float turn = Mathf.Abs(Degrees);
                cost = turn * TurnShare;
                return turn <= MostTurn;
            }

            // 앞모습은 아래로만 뻗는다. 오른쪽으로 뻗으면 오른쪽 어깨다.
            float side = Arm.x * (IsFlipped ? -1f : 1f);
            cost = FrontCost;
            return side >= -0.05f && ArmDegrees < -FrontLow && ArmDegrees > FrontLow - 180f;
        }

        private float CostAt(PoolTable table, Vector2 cue, Rect other)
        {
            const float Blocked = 4000f;
            const float OnHole = 45f;
            const float OnLine = 420f;
            const float WindowRoom = 0.02f;
            const float LineLength = 0.6f;
            float cost = 0f;
            for (int i = 0; i < Circles; i++)
            {
                Vector2 middle = CircleAt(i, out float radius);
                float out0 = Mathf.Max(-SideRoom - (middle.x - radius), middle.x + radius - (float)table.Width - SideRoom);
                float out1 = Mathf.Max(-EndRoom - (middle.y - radius), middle.y + radius - (float)table.Length - EndRoom);
                float over = i == 1 ? middle.y - (float)table.Length + WindowRoom : 0f;
                float into = radius - (new Vector2(Mathf.Clamp(middle.x, other.xMin, other.xMax), Mathf.Clamp(middle.y, other.yMin, other.yMax)) - middle).magnitude;
                float worst = Mathf.Max(Mathf.Max(out0, out1), Mathf.Max(over, into));
                for (int k = 0; k < table.SleeperCount; k++)
                {
                    ref readonly SoftBody sleeper = ref table.SleeperAt(k);
                    worst = Mathf.Max(worst, (float)sleeper.Radius + radius - (new Vector2((float)sleeper.X, (float)sleeper.Y) - middle).magnitude);
                }

                if (worst > 0f) cost += Blocked * (1f + worst);

                // 겨눔선과 흰 공을 덮지 않는다
                float along = Mathf.Clamp(Vector2.Dot(middle - cue, Shot), 0f, LineLength);
                float line = radius - (cue + Shot * along - middle).magnitude;
                if (line > 0f) cost += OnLine * (0.2f + line / radius);
                for (int k = 0; k < table.PocketCount; k++)
                {
                    ref readonly Pocket hole = ref table.PocketAt(k);
                    float hidden = radius + (float)hole.Radius - (new Vector2((float)hole.X, (float)hole.Y) - middle).magnitude;
                    if (hidden > 0f) cost += OnHole * Mathf.Min(1f, hidden / radius);
                }
            }

            return cost;
        }

        private static Vector2 PawAt(Vector2 cue, Vector2 toward, float pull) => cue - toward * (Gap + pull);

        // 앞발이 화면 밖이나 앉은 고양이의 몸까지 물러나지 않게 당기는 길이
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

        // 고양이 넷의 그림에서 잰 것 (픽셀): 앞발의 한가운데에서 원의 한가운데까지와 반지름
        private static Vector3 BackCircle(int index)
        {
            switch (index)
            {
                case 0: return new Vector3(-98f, -50f, 68f);
                case 1: return new Vector3(-112f, -115f, 45f);
                case 2: return new Vector3(-148f, -160f, 24f);
                case 3: return new Vector3(-86f, -172f, 18f);
                default: return new Vector3(-34f, -106f, 24f);
            }
        }

        private static Vector3 SideCircle(int index)
        {
            switch (index)
            {
                case 0: return new Vector3(-43f, 68f, 68f);
                case 1: return new Vector3(-100f, 6f, 46f);
                case 2: return new Vector3(-164f, -25f, 22f);
                case 3: return new Vector3(-155f, 40f, 20f);
                default: return new Vector3(-176f, 86f, 24f);
            }
        }

        // 앞모습은 오른쪽 어깨에서 잰다
        private static Vector3 FrontCircle(int index)
        {
            switch (index)
            {
                case 0: return new Vector3(-24f, 56f, 70f);
                case 1: return new Vector3(-24f, -12f, 45f);
                case 2: return new Vector3(-80f, -20f, 24f);
                case 3: return new Vector3(38f, -20f, 24f);
                default: return new Vector3(-24f, 90f, 30f);
            }
        }
    }
}
