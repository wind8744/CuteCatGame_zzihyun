using System;

namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>깃발 고양이가 소품을 쓰는 때 (허브 §8 의 "AI 가 쓰는 법").</summary>
    public sealed partial class RunnerBrain
    {
        private const float VacuumRunway = 5f;
        private const float VacuumLane = 0.1f;
        private const float VacuumAlign = 2.2f;
        private const float StraightUp = 0.2f;

        // 앞의 상대에게 오이를 굴릴 때: 오이가 상대를 반지름의 이 몫만큼 지나쳐 서야 굴린다. 상대는 오이의 반대쪽, 곧 내 뒤로 뛴다.
        private const float CucumberPastMin = 0.15f;
        private const float CucumberPastMax = 0.85f;

        protected override bool WantItem(World world, CatBody me)
        {
            // 털이 서 있으면 아무도 못 막는다: 아껴 둔다
            if (world.ArmorActive) return false;
            switch (me.Item)
            {
                case ItemKind.Yarn:
                    return WantYarn(world, me);
                case ItemKind.Box:
                    return WantBox(world, me);
                case ItemKind.Spring:
                    return WantSpring(world, me);
                case ItemKind.Cucumber:
                    return WantCucumber(world, me);
                case ItemKind.Vacuum:
                    return WantVacuum(world, me);
                default:
                    return false;
            }
        }

        protected override void SteerVacuum(World world, CatBody me)
        {
            int choke = world.NextChokeIndex(me.Y - world.Tuning.CatRadius);
            if (choke < 0)
            {
                Move(0f, 1f);
                return;
            }

            if (choke != _choke || _gap >= world.GapCount(choke))
            {
                _gap = ChooseGap(world, me, choke, Profile.DelayTicks);
                _choke = choke;
            }

            // 회전이 둔하니 벽보다 먼저 틈에 줄을 맞춘다
            GapData gap = world.GetGap(choke, _gap);
            float lineUp = world.ChokeY(choke) - VacuumAlign;
            if (me.Y < lineUp) Move(gap.Center - me.X, MathF.Max(lineUp - me.Y, 1f));
            else Move((gap.Center - me.X) * 2f, 1f);
        }

        // 앞에 선 상대에게, 벽에 걸리지 않을 때
        private bool WantYarn(World world, CatBody me)
        {
            int foe = NearestAhead(world, me, Ai.YarnThrowMin, Ai.YarnThrowMax, Ai.YarnThrowMax, out CatSnapshot seen);
            if (foe < 0) return false;
            float dx = seen.X - me.X;
            float dy = seen.Y - me.Y;
            float lead = world.Items.YarnThrowSeconds + MathF.Sqrt(dx * dx + dy * dy) / world.Items.YarnSpeed;
            float tx = seen.X + seen.Vx * lead * Profile.Persona.Predict;
            float ty = seen.Y + seen.Vy * lead * Profile.Persona.Predict;
            if (!world.IsLaneClear(me.X, me.Y, tx, ty, world.Items.YarnRadius, false)) return false;
            AimAt(tx - me.X, ty - me.Y);
            return true;
        }

        // 막는 둘이 다 앞에 섰거나, 틈을 막고 선 상대에게 다가갈 때
        private bool WantBox(World world, CatBody me)
        {
            int ahead = 0;
            for (int i = 1; i < world.CatCount; i++)
            {
                CatSnapshot b = world.Observe(i, Profile.DelayTicks);
                float dx = b.X - me.X;
                float dy = b.Y - me.Y;
                if (dy > 0f && Standing(b.State) && dx * dx + dy * dy < Ai.BoxWearRange * Ai.BoxWearRange) ahead++;
            }

            if (ahead == 0) return false;
            bool nearChoke = _choke >= 0 && world.ChokeY(_choke) - me.Y < Ai.BoxWearRange;
            if (ahead < 2 && !nearChoke) return false;
            AimAt(0f, 1f);
            return true;
        }

        // 바로 앞을 막은 상대를 넘는다. 벽에 걸리지 않고 끝까지 날 수 있을 때만.
        private bool WantSpring(World world, CatBody me)
        {
            ItemTuning t = world.Items;
            int foe = NearestAhead(world, me, Ai.SpringJumpMin, Ai.SpringJumpMax, 1.5f, out _);
            if (foe < 0) return false;
            float end = me.Y + t.SpringPlaceAhead + t.SpringDistance;
            if (!world.IsLaneClear(me.X, me.Y, me.X, end, world.Tuning.CatRadius, true)) return false;
            AimAt(0f, 1f);
            return true;
        }

        // 앞을 막고 선 상대의 바로 뒤로 굴려 놀라 내 뒤로 뛰게 하거나, 틈을 막 지나서 뒤로 굴려 뒤쫓는 쪽을 끊는다
        private bool WantCucumber(World world, CatBody me)
        {
            ItemTuning t = world.Items;
            float near = t.CucumberRollAhead - t.CucumberRadius * CucumberPastMax;
            float far = t.CucumberRollAhead - t.CucumberRadius * CucumberPastMin;
            int foe = NearestAhead(world, me, near, far, t.CucumberRollAhead, out CatSnapshot seen);
            if (foe >= 0 && !seen.Boxed && world.IsLaneClear(me.X, me.Y, seen.X, seen.Y, t.CucumberBody, false))
            {
                AimAt(seen.X - me.X, seen.Y - me.Y);
                return true;
            }

            int passed = world.ChokesPassed - 1;
            if (passed < 0 || me.Y - world.ChokeY(passed) > Ai.CucumberDropAfter) return false;
            if (IsTaken(world, me.X, me.Y - t.CucumberRollAhead, t.CucumberRadius)) return false;
            for (int i = 1; i < world.CatCount; i++)
            {
                CatSnapshot b = world.Observe(i, Profile.DelayTicks);
                float back = me.Y - b.Y;
                if (back <= Ai.CucumberChaseMin || back >= Ai.CucumberChaseMax) continue;
                AimAt(0f, -1f);
                return true;
            }

            return false;
        }

        // 앞이 길게 비었고 막을 상대가 있을 때 탄다
        private bool WantVacuum(World world, CatBody me)
        {
            if (!world.IsLaneClear(me.X, me.Y, me.X, me.Y + VacuumRunway, world.Tuning.CatRadius + VacuumLane, false)) return false;
            if (NearestAhead(world, me, 0f, Ai.VacuumRideRange, Ai.VacuumRideRange, out _) < 0) return false;
            AimAt(0f, 1f);
            return true;
        }

        private int NearestAhead(World world, CatBody me, float min, float max, float width, out CatSnapshot seen)
        {
            int pick = -1;
            float best = max;
            seen = default;
            for (int i = 1; i < world.CatCount; i++)
            {
                CatSnapshot b = world.Observe(i, Profile.DelayTicks);
                if (!Standing(b.State) || b.Y - me.Y < StraightUp || MathF.Abs(b.X - me.X) > width) continue;
                float d = Distance(b.X - me.X, b.Y - me.Y);
                if (d < min || d >= best) continue;
                best = d;
                pick = i;
                seen = b;
            }

            return pick;
        }

        private static bool Standing(CatState state)
        {
            return state == CatState.Free || state == CatState.Windup || state == CatState.Charge || state == CatState.Recover || state == CatState.Use;
        }

        private void AimAt(float dx, float dy)
        {
            Move(dx, dy);
        }
    }
}
