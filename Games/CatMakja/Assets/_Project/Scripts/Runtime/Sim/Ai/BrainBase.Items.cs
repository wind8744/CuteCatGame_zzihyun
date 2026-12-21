using System;

namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>
    /// 소품 앞의 두뇌 (허브 §8, §10): 날아오는 털실을 비키거나 되돌리고, 오이와 발판을 돌아가고, 상자의 옆을 노리고, 청소기를 피한다.
    /// 난수 흐름을 따로 둔다: 소품이 없는 턴의 판단은 이 파일이 있으나 없으나 같다.
    /// </summary>
    public abstract partial class BrainBase
    {
        private const uint ItemStream = 0x17E5u;
        private const float FaceOnly = 0.02f;
        private const float SideMargin = 0.2f;
        private const float FlankAngleCos = -0.2f;
        private const float FlankAngleSin = 0.98f;
        private const float RetreatMix = 0.6f;
        private const float StepOutMix = 0.5f;

        private readonly int[] _knownSerial = new int[World.MaxFieldItems];
        private readonly bool[] _ignored = new bool[World.MaxFieldItems];
        private readonly bool[] _returns = new bool[World.MaxFieldItems];
        private readonly bool[] _chases = new bool[World.MaxFieldItems];
        private readonly bool[] _fooledByBox = new bool[World.MaxCats];
        private readonly bool[] _wasRiding = new bool[World.MaxCats];
        private readonly bool[] _shies = new bool[World.MaxCats];
        private readonly float[] _vacuumTiming = new float[World.MaxCats];
        private readonly bool[] _wasBoxed = new bool[World.MaxCats];
        private SimRandom _itemRng;
        private int _nextItemThink;
        private int _lastUseTick;
        private int _chaseUntil;
        private int _chaseSlot;
        private int _stuckTicks;
        private float _stuckX;
        private float _stuckY;

        /// <summary>제 소품이 어디 있는지 깜빡한 동안인가 (실수 주머니).</summary>
        protected bool ForgetsOwnItem => Mistake == MistakeKind.OwnItem;

        /// <summary>소품을 쓰기에 좋은 때인가. 좋으면 조준할 쪽을 이번 틱의 스틱에 적는다.</summary>
        protected abstract bool WantItem(World world, CatBody me);

        /// <summary>청소기를 탔을 때 갈 쪽을 스틱에 적는다.</summary>
        protected abstract void SteerVacuum(World world, CatBody me);

        /// <summary>그 고양이가 상대 편이고 반응할 만한 상대인가.</summary>
        protected static bool IsFoe(CatBody me, CatBody other)
        {
            return other.Team != me.Team && other.State != CatState.Carried;
        }

        /// <summary>그 틈에 보이는 소품과 젖은 바닥이 길을 얼마나 막는가 (없으면 0). 틈을 고르는 셈에서 뺀다.</summary>
        protected float GapHazard(World world, int choke, int gap)
        {
            float cost = world.HasHazards ? WetHazard(world, choke, gap) : 0f;
            if (!world.HasItems) return cost;
            CatBody me = world.GetCat(Me);
            GapData g = world.GetGap(choke, gap);
            float wallY = world.ChokeY(choke);
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = world.GetFieldItem(i);
                if (!IsHazard(world, me, item, out float radius)) continue;
                if (MathF.Abs(item.Y - wallY) > radius + world.Tuning.CatRadius + world.Course.ChokeThickness) continue;
                if (MathF.Abs(item.X - g.Center) < radius + g.Width * 0.5f - world.Tuning.CatRadius) cost += Ai.HazardGapPenalty;
            }

            for (int i = 0; i < world.CatCount; i++)
            {
                if (!IsFoe(me, world.GetCat(i))) continue;
                CatSnapshot foe = world.Observe(i, Profile.DelayTicks);
                if (foe.Boxed && MathF.Abs(foe.Y - wallY) < Ai.GapBlockRangeY && foe.X > g.Left && foe.X < g.Right) cost += Ai.BoxedGapPenalty;
            }

            return cost;
        }

        /// <summary>제자리에서 그쪽을 바라보기만 한다 (거의 걷지 않는다).</summary>
        protected void Face(float dx, float dy)
        {
            float m = MathF.Sqrt(dx * dx + dy * dy);
            if (m < 1e-4f) return;
            _out.MoveX = dx / m * FaceOnly;
            _out.MoveY = dy / m * FaceOnly;
        }

        /// <summary>소품 단추를 누른다 (탄 청소기에서 먼저 내릴 때).</summary>
        protected void PressItem()
        {
            _out.Item = true;
        }

        protected float ItemRandom()
        {
            return _itemRng.Next();
        }

        /// <summary>다른 짝이나 내 소품이 이미 그 자리 둘레에 있는가.</summary>
        protected static bool IsTaken(World world, float x, float y, float range)
        {
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = world.GetFieldItem(i);
                if (!item.Active || item.Kind == ItemKind.Yarn) continue;
                float dx = item.X - x;
                float dy = item.Y - y;
                if (dx * dx + dy * dy < range * range) return true;
            }

            return false;
        }

        private void VisitItems<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                _knownSerial[i] = v.Int(_knownSerial[i]);
                _ignored[i] = v.Bool(_ignored[i]);
                _returns[i] = v.Bool(_returns[i]);
                _chases[i] = v.Bool(_chases[i]);
            }

            for (int i = 0; i < World.MaxCats; i++)
            {
                _fooledByBox[i] = v.Bool(_fooledByBox[i]);
                _wasRiding[i] = v.Bool(_wasRiding[i]);
                _shies[i] = v.Bool(_shies[i]);
                _vacuumTiming[i] = v.Float(_vacuumTiming[i]);
                _wasBoxed[i] = v.Bool(_wasBoxed[i]);
            }

            _itemRng.Visit(ref v);
            _nextItemThink = v.Int(_nextItemThink);
            _lastUseTick = v.Int(_lastUseTick);
            _chaseUntil = v.Int(_chaseUntil);
            _chaseSlot = v.Int(_chaseSlot);
            _stuckTicks = v.Int(_stuckTicks);
            _stuckX = v.Float(_stuckX);
            _stuckY = v.Float(_stuckY);
        }

        private void ResetItems(uint seed)
        {
            _itemRng = new SimRandom(SimRandom.Mix(seed ^ ItemStream, (uint)Me + 1u));
            _nextItemThink = 0;
            _lastUseTick = -SimTuning.Ticks(Ai.ItemSpacing);
            _chaseUntil = 0;
            _chaseSlot = -1;
            _stuckTicks = 0;
            Array.Clear(_knownSerial, 0, _knownSerial.Length);
            Array.Clear(_wasBoxed, 0, _wasBoxed.Length);
            Array.Clear(_wasRiding, 0, _wasRiding.Length);
            Array.Clear(_fooledByBox, 0, _fooledByBox.Length);
        }

        // 소품이 먼저 정하는 틱이면 참: 탄 청소기를 몰기, 털실, 다가오는 청소기, 상자의 옆으로 돌기
        private bool ReactToItems(World world, CatBody me)
        {
            if (me.State == CatState.Ride)
            {
                SteerVacuum(world, me);
                return true;
            }

            if (me.State != CatState.Free) return false;
            NoticeItems(world);
            return ReactToYarn(world, me) || ReactToVacuum(world, me) || ChaseYarn(world, me) || ReactToBox(world, me);
        }

        // 본 소품마다 한 번 정한다: 놓칠지, 되돌려 보낼지, 쫓을지
        private void NoticeItems(World world)
        {
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = world.GetFieldItem(i);
                if (!item.Active || item.Serial == _knownSerial[i]) continue;
                if (item.Owner != Me && item.AgeTicks < Profile.DelayTicks) continue;
                _knownSerial[i] = item.Serial;
                _ignored[i] = ItemRandom() < Profile.Mistake;
                _returns[i] = ItemRandom() < Profile.Persona.YarnReturn;
                _chases[i] = ItemRandom() < Profile.HabitScale;
            }

            for (int i = 0; i < world.CatCount; i++)
            {
                bool boxed = world.Observe(i, Profile.DelayTicks).Boxed;
                if (boxed && !_wasBoxed[i]) _fooledByBox[i] = ItemRandom() < Profile.Mistake;
                _wasBoxed[i] = boxed;
                bool riding = world.GetCat(i).State == CatState.Ride;
                if (riding && !_wasRiding[i])
                {
                    _vacuumTiming[i] = _itemRng.Gauss(Profile.AimSigma * Ai.VacuumTimingError);
                    _shies[i] = ItemRandom() < Profile.HabitScale;
                }

                _wasRiding[i] = riding;
            }
        }

        private bool HasItemOut(World world)
        {
            if (!world.HasItems) return false;
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = world.GetFieldItem(i);
                if (item.Active && item.Owner == Me && item.Kind != ItemKind.Yarn) return true;
            }

            return false;
        }

        // 본 털실을 쫓고 청소기에 움츠러든다 (그 버릇이 있는 성격만 듣는다). 까미의 기다림은 막는 두뇌가 본다.
        private void IndulgeHabit()
        {
            for (int i = 0; i < _chases.Length; i++) _chases[i] = true;
            for (int i = 0; i < _shies.Length; i++) _shies[i] = true;
        }

        private bool Knows(FieldItem item)
        {
            return item.Active && item.Serial == _knownSerial[item.Slot];
        }

        // 밟으면 안 되는 자리인가와 그 크기
        private bool IsHazard(World world, CatBody me, FieldItem item, out float radius)
        {
            radius = 0f;
            if (!Knows(item) || _ignored[item.Slot]) return false;
            if (item.Owner == Me && ForgetsOwnItem) return false;
            if (me.IsRunner && world.ArmorActive) return false;
            if (item.Kind == ItemKind.Cucumber)
            {
                // 내가 굴린 오이는 서서 누군가를 놀래킬 때까지 길을 바꿀 까닭이 아니다
                radius = world.Items.CucumberRadius + SideMargin;
                if (item.Owner == Me && !item.Armed) return false;
                return !me.Boxed;
            }

            if (item.Kind != ItemKind.Spring) return false;
            radius = world.Items.SpringRadius + SideMargin;
            return !me.IsRunner || item.DirY < Ai.PadGoodDirY;
        }

        private bool ReactToYarn(World world, CatBody me)
        {
            float touch = world.Items.YarnRadius + world.Tuning.CatRadius;
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem yarn = world.GetFieldItem(i);
                if (yarn.Kind != ItemKind.Yarn || !Knows(yarn) || _ignored[i]) continue;
                if (yarn.AgeTicks < Profile.DelayTicks || (yarn.Owner == Me && !yarn.Loose)) continue;
                float dx = me.X - yarn.X;
                float dy = me.Y - yarn.Y;
                float along = dx * yarn.DirX + dy * yarn.DirY;
                if (along <= 0f || along > Ai.YarnNotice * world.Items.YarnSpeed) continue;
                float side = dx * yarn.DirY - dy * yarn.DirX;
                if (MathF.Abs(side) > touch + SideMargin) continue;
                if (_returns[i] && me.CooldownTicks <= 0)
                {
                    // 되돌려 보낼 거리까지 마주 보고 기다린다
                    if (along < Ai.YarnReturnRange) Press(-yarn.DirX, -yarn.DirY);
                    else Face(-yarn.DirX, -yarn.DirY);
                    return true;
                }

                float sign = side >= 0f ? 1f : -1f;
                float room = world.Course.Width * 0.5f - world.Tuning.CatRadius;
                if (MathF.Abs(me.X + sign * yarn.DirY * touch) > room) sign = -sign;
                Move(sign * yarn.DirY, -sign * yarn.DirX);
                return true;
            }

            return false;
        }

        // 나비의 버릇: 구르는 털실을 잠깐 쫓는다 (공마다 한 번)
        private bool ChaseYarn(World world, CatBody me)
        {
            float seconds = Profile.Persona.YarnChase;
            if (seconds <= 0f) return false;
            if (world.Tick < _chaseUntil)
            {
                FieldItem chased = world.GetFieldItem(_chaseSlot);
                if (chased.Active && chased.Kind == ItemKind.Yarn)
                {
                    Move(chased.X - me.X, chased.Y - me.Y);
                    return true;
                }

                _chaseUntil = 0;
            }

            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem yarn = world.GetFieldItem(i);
                if (yarn.Kind != ItemKind.Yarn || !Knows(yarn) || !_chases[i] || yarn.Owner == Me) continue;
                float dx = yarn.X - me.X;
                float dy = yarn.Y - me.Y;
                if (dx * dx + dy * dy > Ai.YarnChaseRange * Ai.YarnChaseRange) continue;
                _chases[i] = false;
                _chaseSlot = i;
                _chaseUntil = world.Tick + SimTuning.Ticks(seconds);
                Move(dx, dy);
                return true;
            }

            return false;
        }

        // 다가오는 청소기: 길에서 비키고, 지나가는 옆구리를 친다. 청소기가 싫은 성격은 멀찍이 물러난다.
        private bool ReactToVacuum(World world, CatBody me)
        {
            float reach = world.Items.VacuumRadius + world.Tuning.CatRadius;
            for (int i = 0; i < world.CatCount; i++)
            {
                if (i == Me) continue;
                CatSnapshot rider = world.Observe(i, Profile.DelayTicks);
                if (rider.State != CatState.Ride || world.GetCat(i).State != CatState.Ride) continue;

                // 둔하게 도는 것이라 누구나 제 반응만큼 앞을 어림한다. 때를 맞추는 솜씨만 다르다.
                float ahead = Profile.DelayTicks * SimTuning.Dt + _vacuumTiming[i];
                float dx = me.X - (rider.X + rider.Vx * ahead);
                float dy = me.Y - (rider.Y + rider.Vy * ahead);
                float d = MathF.Sqrt(dx * dx + dy * dy);
                float along = dx * rider.FaceX + dy * rider.FaceY;
                float side = dx * rider.FaceY - dy * rider.FaceX;
                float shy = Profile.Persona.VacuumShy;
                if (_shies[i] && d < shy)
                {
                    float away = side >= 0f ? RetreatMix : -RetreatMix;
                    Move(dx / d + away * rider.FaceY, dy / d - away * rider.FaceX);
                    return true;
                }

                float side1 = MathF.Abs(side);
                bool canShove = me.CooldownTicks <= 0 && world.Tick >= LapseUntil && IsFoe(me, world.GetCat(i));
                if (canShove && SideOpens(world, along, side1))
                {
                    // 돌진이 닿을 때 있을 자리의 옆구리를 친다
                    float at = world.Items.VacuumSpeed * StrikeSeconds(world, side1);
                    Press(rider.FaceX * at - dx, rider.FaceY * at - dy);
                    return true;
                }

                if (along <= -world.Items.VacuumRadius || along > Ai.VacuumNotice * world.Items.VacuumSpeed || side1 > Ai.VacuumAmbush) continue;
                float sign = side >= 0f ? 1f : -1f;
                if (side1 > reach + SideMargin)
                {
                    // 길옆에 비켜서서 지나가기를 기다린다
                    Face(-sign * rider.FaceY, sign * rider.FaceX);
                    return true;
                }

                float room = world.Course.Width * 0.5f - world.Tuning.CatRadius;
                if (MathF.Abs(me.X + sign * rider.FaceY * reach) > room) sign = -sign;
                Move(sign * rider.FaceY, -sign * rider.FaceX);
                return true;
            }

            return false;
        }

        // 지금 돌진하면 닿는 순간 청소기의 옆구리(정면이 아닌 쪽)인가
        private bool SideOpens(World world, float along, float side)
        {
            if (side > Ai.VacuumAmbush) return false;
            float then = along - world.Items.VacuumSpeed * StrikeSeconds(world, side);
            float d = MathF.Sqrt(then * then + side * side);
            return d < Ai.VacuumAmbush && then < Ai.BoxSideCos * d;
        }

        private static float StrikeSeconds(World world, float side)
        {
            float gap = side - world.Tuning.HitRange;
            return world.Tuning.ShoveWindup + (gap > 0f ? gap / world.Tuning.ShoveLungeSpeed : 0f);
        }

        // 상자 쓴 상대의 정면은 치지 않고 옆으로 돈다
        private bool ReactToBox(World world, CatBody me)
        {
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody body = world.GetCat(i);
                if (i == Me || !IsFoe(me, body) || _fooledByBox[i]) continue;
                CatSnapshot foe = world.Observe(i, Profile.DelayTicks);
                if (!foe.Boxed || (body.IsRunner && world.ArmorActive)) continue;
                float dx = me.X - foe.X;
                float dy = me.Y - foe.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > Ai.BoxFlankRange || d < 1e-4f) continue;
                float facing = (dx * foe.FaceX + dy * foe.FaceY) / d;
                if (facing < Ai.BoxSideCos)
                {
                    if (d < Ai.CloseRange && me.CooldownTicks <= 0 && world.Tick >= LapseUntil)
                    {
                        Press(-dx, -dy);
                        return true;
                    }
                }

                // 깃발 고양이는 틈 앞에서 돌 자리가 없다: 다른 틈을 고르거나 두 번 쳐서 벗긴다 (ChooseGap, 근성)
                if (me.IsRunner) return false;
                float side = dx * foe.FaceY - dy * foe.FaceX >= 0f ? 1f : -1f;
                float ox = foe.FaceX * FlankAngleCos + side * foe.FaceY * FlankAngleSin;
                float oy = foe.FaceY * FlankAngleCos - side * foe.FaceX * FlankAngleSin;
                SteerTo(world, me, foe.X + ox * Ai.BoxFlankStand, foe.Y + oy * Ai.BoxFlankStand, -1);
                return true;
            }

            return false;
        }

        // 두뇌가 정한 길을 소품에 맞춰 고치고, 쓸 때면 쓴다
        private void FinishWithItems(World world, CatBody me)
        {
            if (me.State != CatState.Free) return;
            AvoidHazards(world, me);
            if (_out.Shove || !me.ItemReady || me.Boxed || world.Tick < _nextItemThink || world.Phase != TurnPhase.Run) return;
            _nextItemThink = world.Tick + SimTuning.Ticks(Ai.ThinkInterval);
            if (world.Tick < LapseUntil || world.Tick - _lastUseTick < SimTuning.Ticks(Ai.ItemSpacing)) return;
            SimInput planned = _out;
            if (WantItem(world, me) && ItemRandom() < Profile.ItemLike)
            {
                _out.Item = true;
                _lastUseTick = world.Tick;
                return;
            }

            _out = planned;
        }

        private void AvoidHazards(World world, CatBody me)
        {
            float mx = _out.MoveX;
            float my = _out.MoveY;
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = world.GetFieldItem(i);
                if (!IsHazard(world, me, item, out float radius)) continue;
                float dx = me.X - item.X;
                float dy = me.Y - item.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (d < radius + Ai.HazardLook && LosesPatience(world, me))
                {
                    _ignored[i] = true;
                    return;
                }

                if (d < radius)
                {
                    // 안에 서 있다: 듣기 전에 나간다. 가던 쪽을 조금 섞어 앞으로 빠질 수 있으면 앞으로 빠진다.
                    float ux = d > 1e-4f ? dx / d : -me.FaceX;
                    float uy = d > 1e-4f ? dy / d : -me.FaceY;
                    bool leaving = ux * mx + uy * my > 0f;
                    if (!leaving) Steer(ux + mx * StepOutMix, uy + my * StepOutMix);
                    return;
                }

                float along = -(dx * mx + dy * my);
                if (along <= 0f || d > radius + Ai.HazardLook) continue;
                float side = dx * my - dy * mx;
                if (MathF.Abs(side) >= radius) continue;
                float sign = side >= 0f ? 1f : -1f;
                if (!HasRoom(world, item, sign * my, radius))
                {
                    sign = -sign;
                    if (!HasRoom(world, item, sign * my, radius))
                    {
                        // 돌아갈 데가 없다. 깃발 고양이와 뒤처진 고양이는 각오하고 지나가고, 지키던 고양이는 멈춘다.
                        if (me.IsRunner || me.Y < world.Runner.Y) _ignored[i] = true;
                        else Stop();
                        return;
                    }
                }

                // 원에 닿는 접선 쪽으로 비켜 간다
                float sin = radius / d;
                float cos = MathF.Sqrt(1f - sin * sin);
                float tx = -dx / d;
                float ty = -dy / d;
                Steer(tx * cos + sign * ty * sin, ty * cos - sign * tx * sin);
                return;
            }
        }

        // 깃발 고양이가 소품을 비키려다 벽 모서리에서 제자리걸음이면 각오하고 지나간다
        private bool LosesPatience(World world, CatBody me)
        {
            if (!me.IsRunner) return false;
            float dx = me.X - _stuckX;
            float dy = me.Y - _stuckY;
            if (dx * dx + dy * dy > world.Tuning.CatRadius * world.Tuning.CatRadius)
            {
                _stuckX = me.X;
                _stuckY = me.Y;
                _stuckTicks = 0;
                return false;
            }

            _stuckTicks++;
            if (_stuckTicks < SimTuning.Ticks(Ai.HazardPatience)) return false;
            _stuckTicks = 0;
            return true;
        }

        // 소품의 그쪽 옆으로 몸 하나가 지날 자리가 있는가 (길목이면 그 틈 안에서)
        private static bool HasRoom(World world, FieldItem item, float sideX, float radius)
        {
            if (MathF.Abs(sideX) < 0.3f) return true;
            float left = -world.Course.Width * 0.5f;
            float right = -left;
            for (int c = 0; c < world.ChokeCount; c++)
            {
                if (MathF.Abs(world.ChokeY(c) - item.Y) > radius + world.Course.ChokeThickness * 0.5f) continue;
                for (int g = 0; g < world.GapCount(c); g++)
                {
                    GapData gap = world.GetGap(c, g);
                    if (item.X < gap.Left - radius || item.X > gap.Right + radius) continue;
                    left = gap.Left;
                    right = gap.Right;
                }
            }

            float r = world.Tuning.CatRadius;
            return sideX > 0f ? right - r - item.X > radius : item.X - left - r > radius;
        }

        private void Steer(float dx, float dy)
        {
            bool shove = _out.Shove;
            Move(dx, dy);
            _out.Shove = shove;
        }

        private void Stop()
        {
            _out.MoveX = 0f;
            _out.MoveY = 0f;
        }
    }
}
