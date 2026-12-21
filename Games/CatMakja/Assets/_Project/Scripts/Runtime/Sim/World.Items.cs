using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 소품 다섯 (허브 §8): 쓰기, 구르는 털실, 상자, 발판, 오이, 청소기, 소품끼리의 만남. 편을 가리지 않는다.
    /// 아무도 소품을 가져오지 않은 턴에서는 이 파일의 어떤 것도 세계를 바꾸지 않는다.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>골목에 한꺼번에 있을 수 있는 소품의 수 (넷이 두 번씩, 거기에 오이 풍년이 미리 놓는 여덟).</summary>
        public const int MaxFieldItems = MaxCats * 4;

        private const float DegToRad = MathF.PI / 180f;

        // 발판이 "뒤로 보낸다" 고 칠 화살의 기울기. 이보다 아래를 보면 깃발 고양이에게는 당한 것이다.
        private const float BackwardDirY = -0.2f;
        private const float SpringBody = 0.3f;
        private const int ReachSteps = 4;

        private readonly ItemTuning _it;
        private readonly FieldItem[] _items = new FieldItem[MaxFieldItems];
        private bool _hasItems;
        private int _itemSerial;

        private int _reuseTicks;
        private int _pressBufferTicks;
        private int _throwTicks;
        private int _placeTicks;
        private int _mountTicks;
        private int _stepOffTicks;
        private int _yarnLifeTicks;
        private int _boxTicksMax;
        private int _flyTicks;
        private int _landTicks;
        private int _springLifeTicks;
        private int _rearmTicks;
        private int _cucumberArmTicks;
        private float _cucumberRollStep;
        private int _cucumberLifeTicks;
        private int _startleTicks;
        private int _startleJumpTicks;
        private int _rideTicks;
        private int _dizzyTicks;
        private float _frontCos;
        private float _turnCos;
        private float _turnSin;
        private float _crashSin;

        public ItemTuning Items => _it;

        /// <summary>이 턴에 소품을 가져온 고양이가 있는가.</summary>
        public bool HasItems => _hasItems;

        /// <summary>골목의 소품 자리 하나 (0..MaxFieldItems−1). 비어 있으면 Active 가 거짓이다.</summary>
        public FieldItem GetFieldItem(int slot)
        {
            return _items[slot];
        }

        /// <summary>고양이에게 이번 턴의 소품을 준다. Begin 뒤에 부른다.</summary>
        public void GiveItem(int cat, ItemKind kind, int uses)
        {
            if (cat < 0 || cat >= _catCount) throw new ArgumentOutOfRangeException(nameof(cat));
            if (uses < 0) throw new ArgumentOutOfRangeException(nameof(uses));
            _cats[cat].Item = kind;
            _cats[cat].ItemUses = kind == ItemKind.None ? 0 : uses;
            _cats[cat].ItemUsesFull = _cats[cat].ItemUses;
            if (kind != ItemKind.None) _hasItems = true;
        }

        /// <summary>반지름 radius 의 것이 (x0, y0) 에서 (x1, y1) 까지 벽에 걸리지 않고 가는가. overLow 면 나는 몸이다: 상자 더미와 빈 곳을 넘는다.</summary>
        public bool IsLaneClear(float x0, float y0, float x1, float y1, float radius, bool overLow)
        {
            float hw = _course.Width * 0.5f - radius;
            if (x1 < -hw || x1 > hw) return false;
            float dx = x1 - x0;
            float dy = y1 - y0;
            for (int i = 0; i < _segments.Length; i++)
            {
                Segment s = _segments[i];
                if (!s.Active || (overLow && (s.Box >= 0 || _course.OpenChokes))) continue;

                // 벽을 반지름만큼 부풀린 사각형과 선분의 만남 (모서리를 네모로 보아 조금 엄하다)
                float from = 0f;
                float to = 1f;
                if (Clip(x0, dx, s.X0 - radius, s.X1 + radius, ref from, ref to)
                    && Clip(y0, dy, s.Y0 - radius, s.Y1 + radius, ref from, ref to)) return false;
            }

            return true;
        }

        private static bool Clip(float start, float delta, float min, float max, ref float from, ref float to)
        {
            if (MathF.Abs(delta) < Tiny) return start > min && start < max;
            float a = (min - start) / delta;
            float b = (max - start) / delta;
            if (a > b) (a, b) = (b, a);
            if (a > from) from = a;
            if (b < to) to = b;
            return from < to;
        }

        private void InitItems(ItemTuning t)
        {
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i] = new FieldItem(i);
            }

            _reuseTicks = SimTuning.Ticks(t.ReuseSeconds);
            _pressBufferTicks = SimTuning.Ticks(t.PressBufferSeconds);
            _throwTicks = SimTuning.Ticks(t.YarnThrowSeconds);
            _placeTicks = SimTuning.Ticks(t.SpringPlaceSeconds);
            _mountTicks = SimTuning.Ticks(t.VacuumMountSeconds);
            _stepOffTicks = SimTuning.Ticks(t.VacuumStepOffSeconds);
            _yarnLifeTicks = SimTuning.Ticks(t.YarnLifeSeconds);
            _boxTicksMax = SimTuning.Ticks(t.BoxSeconds);
            _flyTicks = SimTuning.Ticks(t.SpringFlySeconds);
            _landTicks = SimTuning.Ticks(t.SpringLandRecover);
            _springLifeTicks = SimTuning.Ticks(t.SpringLifeSeconds);
            _rearmTicks = SimTuning.Ticks(t.SpringRearmSeconds);
            _cucumberArmTicks = SimTuning.Ticks(t.CucumberArmSeconds);
            _cucumberRollStep = t.CucumberRollAhead / _cucumberArmTicks;
            _cucumberLifeTicks = SimTuning.Ticks(t.CucumberLifeSeconds);
            _startleTicks = SimTuning.Ticks(t.CucumberStunSeconds);
            _startleJumpTicks = SimTuning.Ticks(t.CucumberJumpSeconds);
            _rideTicks = SimTuning.Ticks(t.VacuumSeconds);
            _dizzyTicks = SimTuning.Ticks(t.VacuumDizzySeconds);
            _frontCos = DetMath.Cos(t.FrontDegrees * DegToRad);
            float turnPerTick = t.VacuumTurnDegrees * DegToRad * Dt;
            _turnCos = DetMath.Cos(turnPerTick);
            _turnSin = DetMath.Sin(turnPerTick);
            _crashSin = DetMath.Sin(t.VacuumCrashDegrees * DegToRad);
        }

        private void ResetItems()
        {
            _hasItems = false;
            _itemSerial = 0;
            foreach (FieldItem item in _items)
            {
                item.Active = false;
                item.Kind = ItemKind.None;
                item.Serial = 0;
            }
        }

        private void VisitItems<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _hasItems = v.Bool(_hasItems);
            _itemSerial = v.Int(_itemSerial);
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].Visit(ref v);
            }
        }

        private uint FoldItems(uint h)
        {
            for (int i = 0; i < _catCount; i++)
            {
                h = Fold(h, (uint)_cats[i].ItemUses);
                h = Fold(h, (uint)_cats[i].BoxTicks);
            }

            foreach (FieldItem item in _items)
            {
                if (!item.Active) continue;
                h = Fold(h, (uint)item.Serial);
                h = Fold(h, (uint)item.LifeTicks);
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(item.X));
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(item.Y));
            }

            return h;
        }

        // 고양이의 틱에서 소품에 딸린 것. 이번 틱의 몸을 여기서 다 움직였으면 참이다.
        private bool StepCatItem(CatBody c, ref SimInput input)
        {
            // 사람의 누름은 잠깐 기억했다가 쓸 수 있게 되면 쓴다 (구르거나 날다가 누른 것). 시뮬 안에 있어야 온라인에서
            // 보내는 입력이 "누른 틱" 하나로 끝나고 모든 기기가 같은 틱에 쓴다 (M2 §3.2). 쓰면 UseItem 이 지운다.
            if (input.ItemPress) c.ItemAskTicks = _pressBufferTicks;
            if (c.ItemAskTicks > 0)
            {
                c.ItemAskTicks--;
                input.Item = true;
            }

            if (!input.Item) c.ItemConsumed = false;
            if (c.ItemCooldownTicks > 0) c.ItemCooldownTicks--;
            if (c.BoxTicks > 0)
            {
                c.BoxTicks--;
                if (c.BoxTicks == 0) EndBox(c, 0);
            }

            switch (c.State)
            {
                case CatState.Free:
                    if (!input.Item || c.ItemConsumed || !c.ItemReady || c.BoxTicks > 0 || _phase != TurnPhase.Run) return false;
                    UseItem(c, ref input);
                    return true;
                case CatState.Use:
                    c.StateTicks--;
                    if (c.StateTicks <= 0)
                    {
                        c.State = CatState.Free;
                        FinishUse(c);
                    }

                    return true;
                case CatState.Fly:
                    StepFly(c);
                    return true;
                case CatState.Startle:
                    c.StateTicks--;
                    if (_startleTicks - c.StateTicks <= _startleJumpTicks)
                    {
                        c.X += c.Vx * Dt;
                        c.Y += c.Vy * Dt;
                        CollideStatic(c, false);
                    }
                    else
                    {
                        c.Vx = 0f;
                        c.Vy = 0f;
                    }

                    if (c.StateTicks <= 0) c.State = CatState.Free;
                    return true;
                case CatState.Ride:
                    StepRide(c, ref input);
                    return true;
                case CatState.Dizzy:
                    c.StateTicks--;
                    if (c.StateTicks <= 0) c.State = CatState.Free;
                    return true;
                default:
                    return false;
            }
        }

        private void UseItem(CatBody c, ref SimInput input)
        {
            c.ItemConsumed = true;
            c.ItemCooldownTicks = _reuseTicks;
            c.ItemAskTicks = 0;
            c.ItemUses--;
            Aim(c, ref input, c.Item == ItemKind.Yarn ? _it.YarnAimRange : 0f);
            _events.Add(SimEventType.ItemUsed, c.Index, -1, c.X, c.Y, (float)c.Item, 0);
            switch (c.Item)
            {
                case ItemKind.Yarn:
                    BeginUse(c, _throwTicks);
                    break;
                case ItemKind.Spring:
                    BeginUse(c, _placeTicks);
                    break;
                case ItemKind.Vacuum:
                    BeginUse(c, _mountTicks);
                    break;
                default:
                    FinishUse(c);
                    break;
            }
        }

        private static void BeginUse(CatBody c, int ticks)
        {
            c.State = CatState.Use;
            c.StateTicks = ticks;
        }

        // 동작이 끝나 소품이 나온다 (상자와 오이는 동작 없이 바로)
        private void FinishUse(CatBody c)
        {
            switch (c.Item)
            {
                case ItemKind.Yarn:
                    ThrowYarn(c);
                    break;
                case ItemKind.Box:
                    c.BoxTicks = _boxTicksMax;
                    c.BoxHits = 0;
                    break;
                case ItemKind.Spring:
                    PlaceSpring(c);
                    break;
                case ItemKind.Cucumber:
                    // 발밑이 아니라 보는 쪽 앞으로 굴린다 (허브 §8.1). 굴러가서 설 때까지는 듣지 않는다.
                    FieldItem cucumber = NewItem(ItemKind.Cucumber, c, _cucumberLifeTicks);
                    cucumber.X = c.X;
                    cucumber.Y = c.Y;
                    cucumber.ArmTicks = _cucumberArmTicks;
                    cucumber.Armed = false;
                    break;
                case ItemKind.Vacuum:
                    c.State = CatState.Ride;
                    c.StateTicks = _rideTicks;
                    break;
            }
        }

        private FieldItem NewItem(ItemKind kind, CatBody owner, int lifeTicks)
        {
            // 자리는 넷이 두 번씩 다 써도 모자라지 않는다. 그래도 차면 가장 오래된 것을 비운다.
            FieldItem pick = _items[0];
            foreach (FieldItem item in _items)
            {
                if (!item.Active)
                {
                    pick = item;
                    break;
                }

                if (item.AgeTicks > pick.AgeTicks) pick = item;
            }

            _itemSerial++;
            pick.Serial = _itemSerial;
            pick.Active = true;
            pick.Kind = kind;
            pick.Owner = owner == null ? -1 : owner.Index;
            pick.DirX = owner == null ? 0f : owner.FaceX;
            pick.DirY = owner == null ? 1f : owner.FaceY;
            pick.Bounces = 0;
            pick.UsesLeft = 1;
            pick.Armed = true;
            pick.Loose = false;
            pick.IsReturned = false;
            pick.AgeTicks = 0;
            pick.LifeTicks = lifeTicks;
            pick.ArmTicks = 0;
            return pick;
        }

        private void ThrowYarn(CatBody c)
        {
            FieldItem yarn = NewItem(ItemKind.Yarn, c, _yarnLifeTicks);
            yarn.DirX = c.LungeX;
            yarn.DirY = c.LungeY;
            ReachOut(yarn, c, _t.CatRadius + _it.YarnRadius, _it.YarnRadius);
            _events.Add(SimEventType.YarnThrown, c.Index, -1, yarn.X, yarn.Y, 0f, 0);
        }

        private void PlaceSpring(CatBody c)
        {
            FieldItem pad = NewItem(ItemKind.Spring, c, _springLifeTicks);
            ReachOut(pad, c, _it.SpringPlaceAhead, SpringBody);
            pad.UsesLeft = _it.SpringUses;
        }

        // 손에서 앞으로 내민 자리. 벽에 붙어 써도 벽 너머로 나오지 않게 조금씩 내밀며 벽을 본다.
        private void ReachOut(FieldItem item, CatBody c, float ahead, float radius)
        {
            float x = c.X;
            float y = c.Y;
            for (int i = 0; i < ReachSteps; i++)
            {
                x += item.DirX * ahead / ReachSteps;
                y += item.DirY * ahead / ReachSteps;
                PushOut(ref x, ref y, radius, false, false, out _, out _);
            }

            item.X = x;
            item.Y = y;
        }

        private void EndItem(FieldItem item, int flags)
        {
            item.Active = false;
            _events.Add(SimEventType.ItemGone, item.Owner, -1, item.X, item.Y, (float)item.Kind, flags);
        }

        private void EndBox(CatBody c, int flags)
        {
            c.BoxTicks = 0;
            _events.Add(SimEventType.BoxOff, c.Index, -1, c.X, c.Y, c.BoxHits, flags);
        }

        // 날아가거나 들려 갈 때: 쓴 상자는 벗겨지고 탄 청소기에서는 떨어진다
        private void DropItemsInHand(CatBody c)
        {
            if (c.BoxTicks > 0) EndBox(c, SimEvent.FlagTorn);
            if (c.State == CatState.Ride) _events.Add(SimEventType.VacuumOff, c.Index, -1, c.X, c.Y, 0f, SimEvent.FlagTorn);
        }

        // (dx, dy) 쪽이 바라보는 쪽의 정면인가
        private bool InFront(CatBody c, float dx, float dy)
        {
            float d = MathF.Sqrt(dx * dx + dy * dy);
            return d < Tiny || dx * c.FaceX + dy * c.FaceY >= _frontCos * d;
        }

        // 상자와 청소기의 정면은 밀치기를 튕겨 낸다. (dx, dy) 는 친 쪽에서 맞는 쪽으로다.
        private bool BlockedByItem(CatBody a, CatBody c, float dx, float dy)
        {
            bool riding = c.State == CatState.Ride;
            if (!riding && c.BoxTicks <= 0) return false;
            if (!InFront(c, -dx, -dy)) return false;
            a.HitDone = true;
            float power = riding ? _it.VacuumPower : _it.BoxBouncePower;
            ItemKind kind = riding ? ItemKind.Vacuum : ItemKind.Box;
            _events.Add(SimEventType.ItemBlocked, a.Index, c.Index, a.X, a.Y, (float)kind, 0);
            Launch(a, -dx, -dy, power, true);
            if (riding) return true;
            c.BoxHits++;
            if (c.BoxHits >= _it.BoxFrontHits) EndBox(c, SimEvent.FlagTorn);
            return true;
        }

        private void StepFly(CatBody c)
        {
            c.X += c.Vx * Dt;
            c.Y += c.Vy * Dt;
            c.StateTicks--;
            float x = c.X;
            float y = c.Y;
            PushOut(ref x, ref y, _t.CatRadius, true, _course.OpenChokes, out _, out _);
            c.X = x;
            c.Y = y;
            if (c.StateTicks > 0) return;

            // 내린다. 상자 더미 위라면 가까운 쪽으로 미끄러져 내려온다.
            c.Vx = 0f;
            c.Vy = 0f;
            c.State = CatState.Recover;
            c.StateTicks = _landTicks;
            c.HitDone = true;
            c.LungeCharged = false;
            CollideStatic(c, false);
            _events.Add(SimEventType.SpringLand, c.Index, -1, c.X, c.Y, 0f, 0);
            for (int i = 0; i < _catCount; i++)
            {
                CatBody o = _cats[i];
                if (o == c || !o.Grounded || o.ImmuneTicks > 0) continue;
                float dx = o.X - c.X;
                float dy = o.Y - c.Y;
                if (dx * dx + dy * dy > _it.SpringLandRadius * _it.SpringLandRadius) continue;
                if (Launch(o, dx, dy, _it.SpringLandPower, true))
                {
                    _events.Add(SimEventType.SpringBump, c.Index, o.Index, o.X, o.Y, _it.SpringLandPower, 0);
                }
            }
        }

        private void StepRide(CatBody c, ref SimInput input)
        {
            c.StateTicks--;

            // 단추를 다시 누르면 먼저 내린다. 올라탄 직후의 연타는 듣지 않는다.
            bool hopOff = input.Item && !c.ItemConsumed && c.ItemCooldownTicks <= 0;
            if (hopOff) c.ItemConsumed = true;
            if (hopOff || c.StateTicks <= 0)
            {
                EndRide(c, 0);
                return;
            }

            TurnHeading(c, input.MoveX, input.MoveY);
            float x = c.X + c.FaceX * _it.VacuumSpeed * Dt;
            float y = c.Y + c.FaceY * _it.VacuumSpeed * Dt;
            if (PushOut(ref x, ref y, _t.CatRadius, false, false, out float nx, out float ny))
            {
                c.X = x;
                c.Y = y;
                float into = -(c.FaceX * nx + c.FaceY * ny);
                if (into > _crashSin)
                {
                    Crash(c);
                    return;
                }

                // 얕게 닿으면 벽을 타고 미끄러진다
                float sx = c.FaceX + nx * into;
                float sy = c.FaceY + ny * into;
                float m = MathF.Sqrt(sx * sx + sy * sy);
                if (into > 0f && m > Tiny)
                {
                    c.FaceX = sx / m;
                    c.FaceY = sy / m;
                }
            }
            else
            {
                c.X = x;
                c.Y = y;
            }

            c.Vx = c.FaceX * _it.VacuumSpeed;
            c.Vy = c.FaceY * _it.VacuumSpeed;
            BumpWithVacuum(c);
        }

        private void TurnHeading(CatBody c, float mx, float my)
        {
            float m = MathF.Sqrt(mx * mx + my * my);
            if (m < MoveDeadZone) return;
            mx /= m;
            my /= m;

            // 각을 거치지 않고 벡터로 돈다: 틱마다 초월함수가 없다 (M2 §3.2). 한 틱에 돌 수 있는 안이면 스틱 쪽을 바로 보고,
            // 넘으면 외적의 부호 쪽으로 한 틱 몫만 돈다. 부호는 −0 까지 본다 (정반대를 볼 때 옛 Atan2 와 같은 쪽으로 돈다).
            float fx = mx;
            float fy = my;
            float dot = c.FaceX * mx + c.FaceY * my;
            if (dot < _turnCos)
            {
                float cross = c.FaceX * my - c.FaceY * mx;
                float sin = BitConverter.SingleToInt32Bits(cross) < 0 ? -_turnSin : _turnSin;
                fx = c.FaceX * _turnCos - c.FaceY * sin;
                fy = c.FaceX * sin + c.FaceY * _turnCos;
            }

            float n = MathF.Sqrt(fx * fx + fy * fy);
            c.FaceX = fx / n;
            c.FaceY = fy / n;
        }

        private void BumpWithVacuum(CatBody c)
        {
            float reach = _t.CatRadius + _it.VacuumRadius;
            for (int i = 0; i < _catCount; i++)
            {
                CatBody o = _cats[i];
                if (o == c || o.ImmuneTicks > 0) continue;
                bool riding = o.State == CatState.Ride;
                if (!riding && !o.Grounded && o.State != CatState.Lunge) continue;
                float dx = o.X - c.X;
                float dy = o.Y - c.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (d >= reach) continue;
                if (riding)
                {
                    Crash(o);
                    Crash(c);
                    return;
                }

                // 옆이나 뒤에서 돌진해 온 것은 청소기가 아니라 그 돌진이 정한다 (TryHit)
                if (o.State == CatState.Lunge && !o.HitDone && !InFront(c, dx, dy)) continue;
                if (o.IsRunner && _armorTicks > 0)
                {
                    _events.Add(SimEventType.ArmorBounce, c.Index, o.Index, o.X, o.Y, _t.ArmorBouncePower, 0);
                    Launch(c, -dx, -dy, _t.ArmorBouncePower, false);
                    return;
                }

                float away = d > Tiny ? 1f / d : 0f;
                if (Launch(o, c.FaceX + dx * away, c.FaceY + dy * away, _it.VacuumPower, true))
                {
                    _events.Add(SimEventType.VacuumBump, c.Index, o.Index, o.X, o.Y, _it.VacuumPower, 0);
                }
            }
        }

        private void EndRide(CatBody c, int flags)
        {
            c.State = CatState.Recover;
            c.StateTicks = _stepOffTicks;
            c.Vx = 0f;
            c.Vy = 0f;
            _events.Add(SimEventType.VacuumOff, c.Index, -1, c.X, c.Y, 0f, flags);
        }

        private void Crash(CatBody c)
        {
            c.State = CatState.Dizzy;
            c.StateTicks = _dizzyTicks;
            c.Vx = 0f;
            c.Vy = 0f;
            _events.Add(SimEventType.VacuumCrash, c.Index, -1, c.X, c.Y, 0f, 0);
        }

        private void StepItems()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                FieldItem item = _items[i];
                if (!item.Active) continue;
                item.AgeTicks++;
                item.LifeTicks--;
                switch (item.Kind)
                {
                    case ItemKind.Yarn:
                        StepYarn(item);
                        break;
                    case ItemKind.Spring:
                        StepSpring(item);
                        break;
                    case ItemKind.Cucumber:
                        StepCucumber(item);
                        break;
                }

                if (item.Active && item.LifeTicks <= 0) EndItem(item, 0);
            }
        }

        private void StepYarn(FieldItem yarn)
        {
            float x = yarn.X + yarn.DirX * _it.YarnSpeed * Dt;
            float y = yarn.Y + yarn.DirY * _it.YarnSpeed * Dt;
            bool touched = PushOut(ref x, ref y, _it.YarnRadius, false, _course.OpenChokes, out float nx, out float ny);
            yarn.X = x;
            yarn.Y = y;
            if (_hasVoid && IsVoid(x, y))
            {
                // 지붕 사이로 굴러떨어진다
                EndItem(yarn, 0);
                return;
            }

            if (touched)
            {
                float into = yarn.DirX * nx + yarn.DirY * ny;
                if (into < 0f)
                {
                    if (yarn.Bounces >= _it.YarnMaxBounces)
                    {
                        EndItem(yarn, 0);
                        return;
                    }

                    yarn.DirX -= 2f * into * nx;
                    yarn.DirY -= 2f * into * ny;
                    yarn.Bounces++;
                    yarn.Loose = true;
                    _events.Add(SimEventType.YarnBounce, yarn.Owner, -1, x, y, yarn.Bounces, 0);
                }
            }

            if (ReturnYarn(yarn)) return;
            if (YarnMeetsCat(yarn)) return;
            YarnMeetsItem(yarn);
        }

        // 돌진하는 고양이의 앞에 온 털실은 그 돌진 쪽으로 되돌아간다
        private bool ReturnYarn(FieldItem yarn)
        {
            float reach = _t.HitRange - _t.CatRadius + _it.YarnRadius;
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                if (c.State != CatState.Lunge || c.HitDone) continue;
                if (yarn.Owner == i && !yarn.Loose) continue;
                float dx = yarn.X - c.X;
                float dy = yarn.Y - c.Y;
                if (dx * dx + dy * dy > reach * reach) continue;
                if (dx * c.LungeX + dy * c.LungeY < 0f) continue;
                int before = yarn.Owner;
                c.HitDone = true;
                yarn.Owner = i;
                yarn.Loose = false;
                yarn.IsReturned = true;
                yarn.DirX = c.LungeX;
                yarn.DirY = c.LungeY;
                yarn.Bounces = 0;
                yarn.AgeTicks = 0;
                yarn.LifeTicks = _yarnLifeTicks;
                _events.Add(SimEventType.YarnReturned, i, before, yarn.X, yarn.Y, 0f, 0);
                return true;
            }

            return false;
        }

        private bool YarnMeetsCat(FieldItem yarn)
        {
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                if (yarn.Owner == i && !yarn.Loose) continue;
                bool riding = c.State == CatState.Ride;
                if (!riding && c.State != CatState.Lunge && !c.Grounded) continue;
                if (c.State == CatState.GetUp || c.ImmuneTicks > 0) continue;
                float reach = (riding ? _it.VacuumRadius : _t.CatRadius) + _it.YarnRadius;
                float dx = c.X - yarn.X;
                float dy = c.Y - yarn.Y;
                if (dx * dx + dy * dy >= reach * reach) continue;
                if (riding)
                {
                    EndItem(yarn, SimEvent.FlagCleared);
                    return true;
                }

                if (c.BoxTicks > 0)
                {
                    // 상자가 대신 맞는다
                    EndBox(c, SimEvent.FlagTorn);
                    EndItem(yarn, 0);
                    return true;
                }

                if (Launch(c, yarn.DirX, yarn.DirY, _it.YarnPower, true))
                {
                    int flags = (yarn.Owner == i ? SimEvent.FlagOwnItem : 0) | (yarn.IsReturned ? SimEvent.FlagReturned : 0);
                    _events.Add(SimEventType.YarnHit, yarn.Owner, i, c.X, c.Y, _it.YarnPower, flags);
                }

                EndItem(yarn, 0);
                return true;
            }

            return false;
        }

        private void YarnMeetsItem(FieldItem yarn)
        {
            for (int i = 0; i < _items.Length; i++)
            {
                FieldItem other = _items[i];
                if (other == yarn || !other.Active) continue;
                float reach = _it.YarnRadius;
                if (other.Kind == ItemKind.Cucumber) reach += _it.CucumberBody;
                else if (other.Kind == ItemKind.Yarn) reach += _it.YarnRadius;
                else continue;
                float dx = other.X - yarn.X;
                float dy = other.Y - yarn.Y;
                if (dx * dx + dy * dy >= reach * reach) continue;
                EndItem(other, SimEvent.FlagCleared);
                if (other.Kind != ItemKind.Yarn) continue;

                // 털실끼리는 엉켜서 둘 다 풀린다
                EndItem(yarn, SimEvent.FlagCleared);
                return;
            }
        }

        private void StepSpring(FieldItem pad)
        {
            if (pad.ArmTicks > 0)
            {
                pad.ArmTicks--;
                pad.Armed = pad.ArmTicks == 0;
                return;
            }

            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                if (!StandsOn(c, pad, _it.SpringRadius)) continue;
                bool backward = c.IsRunner && pad.DirY < BackwardDirY;

                // 털이 서면 뒤로 보내지지 않는다 (근성은 소품에도 듣는다)
                if (backward && _armorTicks > 0) continue;
                float speed = _it.SpringDistance / _it.SpringFlySeconds;
                c.Vx = pad.DirX * speed;
                c.Vy = pad.DirY * speed;
                c.FaceX = pad.DirX;
                c.FaceY = pad.DirY;
                c.State = CatState.Fly;
                c.StateTicks = _flyTicks;
                c.HoldTicks = 0;
                c.LaunchedBy = -1;
                _events.Add(SimEventType.SpringLaunch, pad.Owner, i, pad.X, pad.Y, 0f, pad.Owner == i ? SimEvent.FlagOwnItem : 0);
                if (backward) GainGrit(0);
                pad.UsesLeft--;
                if (pad.UsesLeft <= 0)
                {
                    EndItem(pad, 0);
                    return;
                }

                pad.ArmTicks = _rearmTicks;
                pad.Armed = false;
                return;
            }
        }

        // 발판과 오이가 듣는 몸: 땅에 닿아 있는 것은 다 듣는다 (돌진하거나 구르는 몸도)
        private bool StandsOn(CatBody c, FieldItem item, float radius)
        {
            if (!c.Grounded && c.State != CatState.Lunge && c.State != CatState.Roll) return false;
            float dx = c.X - item.X;
            float dy = c.Y - item.Y;
            return dx * dx + dy * dy < radius * radius;
        }

        private void StepCucumber(FieldItem cucumber)
        {
            if (cucumber.ArmTicks > 0)
            {
                // 굴러간다. 벽과 상자 더미는 넘지 못하고 따라 미끄러진다.
                float x = cucumber.X + cucumber.DirX * _cucumberRollStep;
                float y = cucumber.Y + cucumber.DirY * _cucumberRollStep;
                PushOut(ref x, ref y, _it.CucumberBody, false, false, out _, out _);
                cucumber.X = x;
                cucumber.Y = y;
                cucumber.ArmTicks--;
                cucumber.Armed = cucumber.ArmTicks == 0;
            }

            float sweep = _it.VacuumRadius + _it.CucumberBody;
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                float dx = c.X - cucumber.X;
                float dy = c.Y - cucumber.Y;
                if (c.State != CatState.Ride || dx * dx + dy * dy >= sweep * sweep) continue;
                EndItem(cucumber, SimEvent.FlagCleared);
                return;
            }

            if (!cucumber.Armed) return;
            bool scared = false;
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                if (!StandsOn(c, cucumber, _it.CucumberRadius)) continue;

                // 상자 쓴 고양이는 못 보고, 막 일어난 고양이와 털이 선 고양이는 안 놀란다
                if (c.BoxTicks > 0 || c.ImmuneTicks > 0 || c.State == CatState.Startle || (c.IsRunner && _armorTicks > 0)) continue;
                Startle(c, cucumber);
                scared = true;
            }

            if (scared) EndItem(cucumber, 0);
        }

        private void Startle(CatBody c, FieldItem cucumber)
        {
            float dx = c.X - cucumber.X;
            float dy = c.Y - cucumber.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < Tiny)
            {
                // 바로 위에 서 있었으면 보던 쪽의 반대로 뛴다
                dx = -c.FaceX;
                dy = -c.FaceY;
                d = 1f;
            }

            float speed = _it.CucumberJump / _it.CucumberJumpSeconds;
            c.Vx = dx / d * speed;
            c.Vy = dy / d * speed;
            c.FaceX = -dx / d;
            c.FaceY = -dy / d;
            c.State = CatState.Startle;
            c.StateTicks = _startleTicks;
            c.HoldTicks = 0;
            c.LaunchedBy = -1;
            _events.Add(SimEventType.CucumberScare, cucumber.Owner, c.Index, c.X, c.Y, 0f, cucumber.Owner == c.Index ? SimEvent.FlagOwnItem : 0);
            if (c.IsRunner) GainGrit(0);
        }

        // 원을 벽 밖으로 밀어낸다. 닿았으면 참이고 n 은 벽에서 나오는 쪽이다. overBoxes 면 상자 더미를, overVoid 면 지붕 사이를 지난다.
        private bool PushOut(ref float x, ref float y, float r, bool overBoxes, bool overVoid, out float nx, out float ny)
        {
            nx = 0f;
            ny = 0f;
            float hw = _course.Width * 0.5f - r;
            float top = _course.Length + _t.EndWallMargin - r;
            bool touched = false;
            if (x < -hw)
            {
                x = -hw;
                nx = 1f;
                touched = true;
            }
            else if (x > hw)
            {
                x = hw;
                nx = -1f;
                touched = true;
            }

            if (y < r)
            {
                y = r;
                nx = 0f;
                ny = 1f;
                touched = true;
            }
            else if (y > top)
            {
                y = top;
                nx = 0f;
                ny = -1f;
                touched = true;
            }

            for (int i = 0; i < _segments.Length; i++)
            {
                Segment s = _segments[i];
                if (!s.Active || (overBoxes && s.Box >= 0) || overVoid) continue;
                float px = x < s.X0 ? s.X0 : (x > s.X1 ? s.X1 : x);
                float py = y < s.Y0 ? s.Y0 : (y > s.Y1 ? s.Y1 : y);
                float dx = x - px;
                float dy = y - py;
                float d2 = dx * dx + dy * dy;
                if (d2 >= r * r) continue;
                touched = true;
                if (d2 > Tiny * Tiny)
                {
                    float d = MathF.Sqrt(d2);
                    nx = dx / d;
                    ny = dy / d;
                    x = px + nx * r;
                    y = py + ny * r;
                    continue;
                }

                // 벽 속이다: 가까운 윗변이나 아랫변으로 나온다
                nx = 0f;
                ny = y - s.Y0 < s.Y1 - y ? -1f : 1f;
                y = ny < 0f ? s.Y0 - r : s.Y1 + r;
            }

            return touched;
        }
    }
}
