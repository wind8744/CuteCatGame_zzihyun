using System;

namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>막는 고양이가 소품을 쓰는 때와 버릇 (허브 §8, §10.2).</summary>
    public sealed partial class BlockerBrain
    {
        private const float PlanReached = 0.35f;
        private const float BoxStayTime = 0.6f;
        private const float MateLane = 1.1f;

        // 다가오는 깃발 고양이에게 오이를 굴릴 때: 오이가 설 자리와 그때 깃발 고양이가 있을 자리가 반지름의 이 몫 안에 들어야 굴린다
        private const float RollSlack = 0.5f;

        private bool _planning;
        private int _planUntil;
        private float _planX;
        private float _planY;
        private float _dropX;
        private int _wakeAt;

        /// <summary>졸고 있는가 (모찌의 버릇. 뷰가 졸음을 그린다).</summary>
        public bool Dozing { get; private set; }

        private void VisitPlans<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _planning = v.Bool(_planning);
            _planUntil = v.Int(_planUntil);
            _planX = v.Float(_planX);
            _planY = v.Float(_planY);
            _dropX = v.Float(_dropX);
            _wakeAt = v.Int(_wakeAt);
            Dozing = v.Bool(Dozing);
        }

        protected override void SteerVacuum(World world, CatBody me)
        {
            // 깃발 고양이를 향해 내려가며 밀고, 밀었거나 지나쳤으면 자리를 비우지 않게 바로 내린다
            CatSnapshot seen = world.Observe(World.RunnerIndex, Profile.DelayTicks);
            bool down = seen.State == CatState.Air || seen.State == CatState.Roll || seen.State == CatState.GetUp || seen.State == CatState.Fall;
            if (down || world.ArmorActive || seen.Y > me.Y - world.Tuning.CatRadius) PressItem();
            float ahead = Profile.Persona.React * Profile.Persona.Predict;
            SteerTo(world, me, seen.X + seen.Vx * ahead, seen.Y, -1);
        }

        protected override bool WantItem(World world, CatBody me)
        {
            // 털이 선 깃발 고양이에게는 아무것도 듣지 않는다
            if (world.ArmorActive) return false;
            CatSnapshot seen = world.Observe(World.RunnerIndex, Profile.DelayTicks);
            float dx = seen.X - me.X;
            float dy = seen.Y - me.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            bool coming = dy < 0f && (seen.State == CatState.Free || seen.State == CatState.Charge);
            switch (me.Item)
            {
                case ItemKind.Yarn:
                    return coming && WantYarn(world, me, seen, d);
                case ItemKind.Box:
                    return coming && d > Ai.BoxWearMin && d < Ai.BoxWearRange && AtNarrowPost(world, me) && FaceRunner(dx, dy);
                case ItemKind.Spring:
                    return coming && d > Ai.PadPlaceMin && d < Ai.PadPlaceMax && AtPost(me) && WantPad(world, me);
                case ItemKind.Cucumber:
                    // 놓으러 간 자리에 닿았으면 빈 틈 앞으로 굴리고, 아니면 다가오는 깃발 고양이의 발치로 굴린다
                    if (_planning) return AtPlan(me) && FaceDrop(me);
                    return coming && WantRoll(world, me, seen);
                case ItemKind.Vacuum:
                    // 올라타는 데 시간이 걸린다: 다가오기 전에, 깃발 고양이가 다른 틈으로 샐 수 없을 때 탄다
                    if (!coming || d < Ai.VacuumChargeMin || d > Ai.VacuumChargeMax || !AtNarrowPost(world, me)) return false;
                    if (!world.IsLaneClear(me.X, me.Y, seen.X, seen.Y, world.Tuning.CatRadius, false)) return false;
                    Move(dx, dy);
                    return true;
                default:
                    return false;
            }
        }

        // 소품을 놓으러 가는 길과 상자를 쓰고 버티는 자리. 이번 틱을 정했으면 참이다.
        private bool ThinkWithItems(World world, CatBody me, int postChoke)
        {
            if (me.Boxed) return HoldTheGap(world, me, postChoke);
            return PlanCucumber(world, me, postChoke);
        }

        // 상자를 쓴 동안은 틈에서 깃발 고양이를 마주 본다. 한 번 막았거나 시간이 다 되면 보통 때처럼 튀어나오며 친다.
        private bool HoldTheGap(World world, CatBody me, int postChoke)
        {
            CatSnapshot seen = world.Observe(World.RunnerIndex, Profile.DelayTicks);
            if (me.BoxHits > 0 || me.BoxTime < BoxStayTime || seen.State == CatState.Recover || postChoke < 0) return false;
            float dx = _postX - me.X;
            float dy = world.ChokeY(postChoke) - me.Y;
            if (dx * dx + dy * dy > PostReached * PostReached && seen.Y < me.Y - Ai.CloseRange) SteerTo(world, me, _postX, world.ChokeY(postChoke), -1);
            else Face(seen.X - me.X, seen.Y - me.Y);
            return true;
        }

        // 오이가 굴러가 설 때 깃발 고양이가 그 자리를 지나도록 굴린다. 벽이 가리면 굴리지 않는다.
        private bool WantRoll(World world, CatBody me, CatSnapshot seen)
        {
            ItemTuning t = world.Items;
            float lead = t.CucumberArmSeconds * Profile.Persona.Predict;
            float dx = seen.X + seen.Vx * lead - me.X;
            float dy = seen.Y + seen.Vy * lead - me.Y;
            float reach = MathF.Sqrt(dx * dx + dy * dy);
            if (MathF.Abs(reach - t.CucumberRollAhead) > t.CucumberRadius * RollSlack) return false;
            if (!world.IsLaneClear(me.X, me.Y, me.X + dx, me.Y + dy, t.CucumberBody, false)) return false;
            Face(dx, dy);
            return true;
        }

        private bool FaceDrop(CatBody me)
        {
            Face(_dropX - me.X, 0f);
            return true;
        }

        // 모찌의 대표 소품: 자기가 서지 않는 틈 앞으로 굴려 놓고 제 틈으로 돌아온다
        private bool PlanCucumber(World world, CatBody me, int postChoke)
        {
            if (me.Item != ItemKind.Cucumber || !me.ItemReady || postChoke < 0)
            {
                _planning = false;
                return false;
            }

            float wallY = world.ChokeY(postChoke);
            float runnerY = world.Observe(World.RunnerIndex, Profile.DelayTicks).Y;
            if (_planning)
            {
                bool late = wallY - runnerY < Ai.CucumberPlanStop || world.Tick > _planUntil;
                if (late || IsTaken(world, _dropX, _planY, world.Items.CucumberRadius))
                {
                    _planning = false;
                    return false;
                }

                if (!AtPlan(me)) SteerTo(world, me, _planX, _planY, -1);
                return true;
            }

            if (wallY - runnerY < Ai.CucumberPlanStart || MathF.Abs(me.Y - wallY) > Ai.GapCoverRange) return false;
            int count = world.GapCount(postChoke);
            int gap = 0;
            float best = -1f;
            for (int g = 0; g < count; g++)
            {
                // 내 자리에서 가장 먼 틈
                float off = MathF.Abs(world.GetGap(postChoke, g).Center - _postX);
                if (off <= best) continue;
                best = off;
                gap = g;
            }

            float x = world.GetGap(postChoke, gap).Center;
            float y = wallY - Ai.CucumberPlanBelow;
            if (IsTaken(world, x, y, world.Items.CucumberRadius) || ItemRandom() > Profile.ItemLike * Ai.ThinkInterval) return false;

            // 그 자리까지 가지 않고, 굴러가는 거리만큼 떨어진 옆에서 벽을 따라 굴린다. 한 틈 길목이면 넓은 쪽 옆에 선다.
            float side = _postX > x + PlanReached ? 1f : _postX < x - PlanReached ? -1f : x < 0f ? 1f : -1f;
            float room = world.Course.Width * 0.5f - world.Tuning.CatRadius;
            if (MathF.Abs(x + side * world.Items.CucumberRollAhead) > room) side = -side;
            _planning = true;
            _planUntil = world.Tick + SimTuning.Ticks(Ai.CucumberPlanSeconds);
            _dropX = x;
            _planX = x + side * world.Items.CucumberRollAhead;
            _planY = y;
            return true;
        }

        private bool AtPlan(CatBody me)
        {
            float dx = _planX - me.X;
            float dy = _planY - me.Y;
            return dx * dx + dy * dy < PlanReached * PlanReached;
        }

        private bool AtPost(CatBody me)
        {
            float dx = _postX - me.X;
            float dy = _postY - me.Y;
            return dx * dx + dy * dy < ChargePostSlack * ChargePostSlack;
        }

        // 한 틈 길목이거나, 깃발 고양이가 내 틈으로 오고 있다
        private bool AtNarrowPost(World world, CatBody me)
        {
            if (!AtPost(me)) return false;
            int choke = world.NextChokeIndex(me.Y - world.Tuning.CatRadius - world.Course.ChokeThickness - Ai.PostBehind);
            if (choke < 0) return false;
            if (world.GapCount(choke) == 1) return true;
            CatSnapshot seen = world.Observe(World.RunnerIndex, Profile.DelayTicks);
            return MathF.Abs(seen.X - _postX) < Ai.CloseRange;
        }

        private bool FaceRunner(float dx, float dy)
        {
            Face(dx, dy);
            return true;
        }

        // 틈에 뒤쪽(출발선)을 향해 놓는다
        private bool WantPad(World world, CatBody me)
        {
            if (IsTaken(world, me.X, me.Y - world.Items.SpringPlaceAhead, world.Items.CucumberRadius)) return false;
            Face(0f, -1f);
            return true;
        }

        private bool WantYarn(World world, CatBody me, CatSnapshot seen, float d)
        {
            if (d < Ai.YarnThrowMin || d > Ai.YarnThrowMax) return false;
            float lead = (world.Items.YarnThrowSeconds + d / world.Items.YarnSpeed) * Profile.Persona.Predict * 0.5f;
            float tx = seen.X + seen.Vx * lead;
            float ty = seen.Y + seen.Vy * lead;
            if (!world.IsLaneClear(me.X, me.Y, tx, ty, world.Items.YarnRadius, false)) return false;
            int mate = _board.Mate(world, Me);
            if (mate >= 0 && InLane(me, world.GetCat(mate), tx, ty)) return false;
            Move(tx - me.X, ty - me.Y);
            return true;
        }

        private static bool InLane(CatBody me, CatBody mate, float tx, float ty)
        {
            float dx = tx - me.X;
            float dy = ty - me.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            float mx = mate.X - me.X;
            float my = mate.Y - me.Y;
            float along = (mx * dx + my * dy) / d;
            return along > 0f && along < d + MateLane && MathF.Abs(mx * dy - my * dx) / d < MateLane;
        }

        // 모찌의 버릇 (예선): 깃발 고양이가 멀면 존다. 다가오면 깨지만 조금 걸린다.
        private bool Doze(World world, CatBody me, float runnerDistance)
        {
            float range = Profile.DozeRange;
            if (range <= 0f) return false;
            if (runnerDistance > range)
            {
                Dozing = AtPost(me);
                _wakeAt = world.Tick + SimTuning.Ticks(Ai.DozeWakeSeconds);
                return Dozing;
            }

            if (!Dozing) return false;
            if (world.Tick < _wakeAt) return true;
            Dozing = false;
            return false;
        }

        private void ResetItemPlans()
        {
            _planning = false;
            _planUntil = 0;
            _wakeAt = 0;
            Dozing = false;
        }
    }
}
