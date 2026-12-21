using System;

namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>
    /// 맵의 장치 앞의 두뇌 (허브 §9, §10.2): 장화와 순찰 청소기에 부딪치지 않게 걸음을 고치고, 장치에 딸린 버릇을 부린다.
    /// 난수 흐름을 따로 둔다: 장치가 없는 맵의 판단은 이 파일이 있으나 없으나 같다.
    /// </summary>
    public abstract partial class BrainBase
    {
        private const uint HazardStream = 0x3A7Du;
        private const int LookSteps = 4;
        private const float NoHit = 1e9f;
        private const float AsideMix = 0.35f;

        // 비키는 길 후보: 멈춤, 옆, 물러남, 앞, 비스듬히 (가던 길 다음으로 본다)
        private readonly float[] _tryX = { 0f, 1f, -1f, 0f, 0f, 0.7f, -0.7f, 0.7f, -0.7f };
        private readonly float[] _tryY = { 0f, 0f, 0f, -1f, 1f, 0.7f, 0.7f, -0.7f, -0.7f };

        private int[] _knownMover = Array.Empty<int>();
        private bool[] _missesMover = Array.Empty<bool>();
        private bool[] _shiesMover = Array.Empty<bool>();
        private bool[] _gazed = Array.Empty<bool>();
        private SimRandom _hazardRng;
        private int _gazeUntil;
        private int _gazeStall;

        /// <summary>생선 좌판에 한눈을 팔고 있는가 (모찌의 버릇. 뷰가 그린다).</summary>
        public bool Gazing { get; private set; }

        private void ResetHazards(World world, uint seed)
        {
            _hazardRng = new SimRandom(SimRandom.Mix(seed ^ HazardStream, (uint)Me + 1u));
            _gazeUntil = 0;
            _gazeStall = 0;
            Gazing = false;

            // 장치가 없는 턴에도 이 턴의 길이로 맞추고 비운다: 앞 턴의 기억이 상태 한 벌에 남지 않게 (M2 §3.1). 판단은 그대로다.
            int movers = world.HasHazards ? world.MoverCount : 0;
            if (_knownMover.Length != movers)
            {
                _knownMover = movers == 0 ? Array.Empty<int>() : new int[movers];
                _missesMover = movers == 0 ? Array.Empty<bool>() : new bool[movers];
                _shiesMover = movers == 0 ? Array.Empty<bool>() : new bool[movers];
            }

            int stalls = world.HasHazards ? world.Course.Stalls.Length : 0;
            if (_gazed.Length != stalls) _gazed = stalls == 0 ? Array.Empty<bool>() : new bool[stalls];
            Array.Clear(_knownMover, 0, _knownMover.Length);
            Array.Clear(_missesMover, 0, _missesMover.Length);
            Array.Clear(_shiesMover, 0, _shiesMover.Length);
            Array.Clear(_gazed, 0, _gazed.Length);
        }

        // 길이는 Reset 이 이 턴의 장치 수로 맞춘다 (차림이라 견주기만 한다)
        private void VisitHazards<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            v.Check((uint)_knownMover.Length);
            v.Check((uint)_gazed.Length);
            for (int i = 0; i < _knownMover.Length; i++)
            {
                _knownMover[i] = v.Int(_knownMover[i]);
                _missesMover[i] = v.Bool(_missesMover[i]);
                _shiesMover[i] = v.Bool(_shiesMover[i]);
            }

            for (int i = 0; i < _gazed.Length; i++)
            {
                _gazed[i] = v.Bool(_gazed[i]);
            }

            _hazardRng.Visit(ref v);
            _gazeUntil = v.Int(_gazeUntil);
            _gazeStall = v.Int(_gazeStall);
            Gazing = v.Bool(Gazing);
        }

        // 나비는 젖은 바닥이 깔린 틈을 꺼린다
        private float WetHazard(World world, int choke, int gap)
        {
            float shy = Profile.Persona.WetShy;
            if (shy <= 0f) return 0f;
            GapData g = world.GetGap(choke, gap);
            float y = world.ChokeY(choke);
            return world.IsWet(g.Center, y) || world.IsWet(g.Center, y - world.Tuning.CatRadius * 2f) ? shy : 0f;
        }

        // 모찌는 생선 좌판 앞에서 한눈을 판다 (좌판마다 한 번). 막을 때는 깃발 고양이가 다가오는 때라 공략할 틈이 된다.
        private bool GazeAtStall(World world, CatBody me)
        {
            float seconds = Profile.Persona.StallGaze;
            if (seconds <= 0f || me.State != CatState.Free) return Gazing = false;
            PointData[] stalls = world.Course.Stalls;
            if (world.Tick < _gazeUntil)
            {
                float gx = stalls[_gazeStall].X - me.X;
                float gy = stalls[_gazeStall].Y - me.Y;
                Face(gx, gy);
                return Gazing = true;
            }

            Gazing = false;
            for (int i = 0; i < stalls.Length; i++)
            {
                if (_gazed[i]) continue;
                float dx = stalls[i].X - me.X;
                float dy = stalls[i].Y - me.Y;
                if (dx * dx + dy * dy > Ai.StallRange * Ai.StallRange) continue;
                if (!me.IsRunner)
                {
                    float rx = world.Runner.X - me.X;
                    float ry = world.Runner.Y - me.Y;
                    if (rx * rx + ry * ry > Ai.StallNotice * Ai.StallNotice) continue;
                }

                _gazed[i] = true;
                if (_hazardRng.Next() >= Profile.HabitScale) continue;
                _gazeStall = i;
                _gazeUntil = world.Tick + SimTuning.Ticks(seconds);
                Face(dx, dy);
                return Gazing = true;
            }

            return false;
        }

        // 정한 걸음대로 가면 지나다니는 것에 부딪칠까. 그러면 가장 덜 부딪치는 걸음으로 바꾼다.
        private void AvoidMovers(World world, CatBody me)
        {
            if (me.State != CatState.Free && me.State != CatState.Charge) return;
            if (me.IsRunner && world.ArmorActive) return;
            for (int i = 0; i < world.MoverCount; i++)
            {
                Mover mover = world.GetMover(i);
                if (mover.Phase == HazardPhase.Idle || !Sees(world, mover)) continue;
                float reach = mover.Radius + world.Tuning.CatRadius + Ai.MoverMargin;
                float shy = _shiesMover[i] ? ShyOf(mover) : 0f;
                if (shy > reach) reach = shy;
                float now = TimeToHit(world, me, mover, _out.MoveX, _out.MoveY, reach);
                if (now >= NoHit) continue;

                float best = now;
                float bx = _out.MoveX;
                float by = _out.MoveY;
                for (int k = 0; k < _tryX.Length; k++)
                {
                    float tx = _tryX[k] + _out.MoveX * AsideMix;
                    float ty = _tryY[k] + _out.MoveY * AsideMix;
                    if (k == 0) tx = ty = 0f;
                    float time = TimeToHit(world, me, mover, tx, ty, reach);
                    if (time <= best) continue;
                    best = time;
                    bx = tx;
                    by = ty;
                    if (time >= NoHit) break;
                }

                bool hold = _out.Shove && me.State == CatState.Charge;
                _out.MoveX = 0f;
                _out.MoveY = 0f;
                Move(bx, by);
                _out.Shove = hold;
                return;
            }
        }

        // 나타난 것마다 한 번 정한다: 놓칠지, 유난히 피할지. 본 지 반응 시간만큼 지나야 안다.
        private bool Sees(World world, Mover mover)
        {
            int i = mover.Index;
            if (_knownMover[i] != mover.Serial)
            {
                _knownMover[i] = mover.Serial;
                _missesMover[i] = _hazardRng.Next() < Profile.Mistake;
                _shiesMover[i] = _hazardRng.Next() < Profile.HabitScale;
            }

            return !_missesMover[i] && world.Tick >= LapseUntil;
        }

        private float ShyOf(Mover mover)
        {
            return mover.Kind == MoverKind.Boot ? Profile.Persona.BootShy : (mover.Kind == MoverKind.Patrol ? Profile.Persona.VacuumShy : 0f);
        }

        // 그 걸음으로 갈 때 reach 안에 드는 첫 때 (초). 안 들면 NoHit. 이미 안이면 멀어지는 걸음일수록 크다.
        private float TimeToHit(World world, CatBody me, Mover mover, float mx, float my, float reach)
        {
            float speed = world.Tuning.WalkSpeed * me.Spec.SpeedScale;
            float m = MathF.Sqrt(mx * mx + my * my);
            float scale = m > 1f ? speed / m : speed;
            float hw = world.Course.Width * 0.5f - world.Tuning.CatRadius;
            float nearest = NoHit;
            float first = NoHit;
            for (int s = 0; s <= LookSteps; s++)
            {
                float t = Ai.MoverLook * s / LookSteps;
                World.PredictMover(mover, t, out float ox, out float oy);
                float x = me.X + mx * scale * t;
                x = x < -hw ? -hw : (x > hw ? hw : x);
                float dx = x - ox;
                float dy = me.Y + my * scale * t - oy;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (s > 0 && d < nearest) nearest = d;
                if (first >= NoHit && d < reach) first = t;
            }

            if (first >= NoHit) return NoHit;
            return first + nearest / reach;
        }
    }
}
