using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>고양이의 몸: 걷기, 밀치기와 모아 치기, 날아감, 벽, 볼링 (허브 §4.4, §7.2).</summary>
    public sealed partial class World
    {
        private const float MoveDeadZone = 1e-4f;
        private const float WallBounceEventSpeed = 2f;
        private const float OwnGoalDirY = 0.3f;

        private void StepCat(CatBody c, ref SimInput input)
        {
            if (c.CooldownTicks > 0) c.CooldownTicks--;
            if (c.ImmuneTicks > 0) c.ImmuneTicks--;
            if (!input.Shove) c.ShoveConsumed = false;
            c.Chasing = false;
            if (_hasItems && StepCatItem(c, ref input)) return;

            switch (c.State)
            {
                case CatState.Free:
                    if (input.Shove && !c.ShoveConsumed && c.CooldownTicks <= 0)
                    {
                        if (c.BoxTicks > 0) EndBox(c, SimEvent.FlagPopped);
                        BeginWindup(c, ref input);
                    }
                    else
                    {
                        Walk(c, ref input, c.BoxTicks > 0 ? _it.BoxMoveScale : 1f);
                    }

                    break;
                case CatState.Windup:
                    c.HoldTicks++;
                    c.StateTicks--;
                    if (c.StateTicks <= 0)
                    {
                        if (input.Shove)
                        {
                            c.State = CatState.Charge;
                            _events.Add(SimEventType.ChargeStart, c.Index, -1, c.X, c.Y, 0f, 0);
                        }
                        else
                        {
                            BeginLunge(c, false, 1f);
                        }
                    }

                    break;
                case CatState.Charge:
                    c.HoldTicks++;
                    Walk(c, ref input, _t.ChargeMoveScale);
                    if (!input.Shove || c.HoldTicks >= _chargeMaxTicks)
                    {
                        Aim(c, ref input, _t.AimAssistRange);
                        if (c.HoldTicks >= _chargeMinTicks)
                        {
                            float span = _chargeMaxTicks - _chargeMinTicks;
                            float k = span > 0f ? (c.HoldTicks - _chargeMinTicks) / span : 1f;
                            BeginLunge(c, true, _t.ChargePowerMin + (_t.ChargePowerMax - _t.ChargePowerMin) * k);
                        }
                        else
                        {
                            BeginLunge(c, false, 1f);
                        }
                    }

                    break;
                case CatState.Lunge:
                    StepLunge(c);
                    break;
                case CatState.Recover:
                case CatState.Carried:
                    c.StateTicks--;
                    if (c.StateTicks <= 0) c.State = CatState.Free;
                    break;
                case CatState.Air:
                    c.X += c.Vx * Dt;
                    c.Y += c.Vy * Dt;
                    CollideStatic(c, true);
                    Bowl(c);
                    if (CheckFall(c)) break;
                    c.StateTicks--;
                    if (c.StateTicks <= 0 && c.State == CatState.Air) c.State = CatState.Roll;
                    break;
                case CatState.Roll:
                    StepRoll(c);
                    break;
                case CatState.Fall:
                    StepFall(c);
                    break;
                case CatState.GetUp:
                    c.StateTicks--;
                    if (c.StateTicks <= 0)
                    {
                        c.State = CatState.Free;
                        c.ImmuneTicks = _immuneTicks;
                    }

                    break;
            }
        }

        private void Walk(CatBody c, ref SimInput input, float scale)
        {
            float mx = input.MoveX;
            float my = input.MoveY;
            float m = MathF.Sqrt(mx * mx + my * my);
            if (m > MoveDeadZone)
            {
                float speed = _t.WalkSpeed * c.Spec.SpeedScale * scale;
                if (!c.IsRunner && c.Y < _cats[RunnerIndex].Y - _t.ChaseBehind)
                {
                    speed *= _t.ChaseScale;
                    c.Chasing = true;
                }

                float k = speed * Dt / (m > 1f ? m : 1f);
                c.X += mx * k;
                c.Y += my * k;
                c.FaceX = mx / m;
                c.FaceY = my / m;
            }

            CollideStatic(c, false);
        }

        private void BeginWindup(CatBody c, ref SimInput input)
        {
            c.ShoveConsumed = true;
            c.State = CatState.Windup;
            c.StateTicks = _windupTicks;
            c.HoldTicks = 0;
            c.HitDone = false;
            Aim(c, ref input, _t.AimAssistRange);
            _events.Add(SimEventType.ShoveStart, c.Index, -1, c.X, c.Y, 0f, 0);
        }

        // 밀칠 쪽: 스틱 방향, 가운데면 바라보는 쪽. 조준 보정은 그 방향에서 정한 각 안의 상대에게 맞춘다.
        private void Aim(CatBody c, ref SimInput input, float range)
        {
            float dx = input.MoveX;
            float dy = input.MoveY;
            float m = MathF.Sqrt(dx * dx + dy * dy);
            if (m > MoveDeadZone)
            {
                dx /= m;
                dy /= m;
            }
            else
            {
                dx = c.FaceX;
                dy = c.FaceY;
            }

            if (input.AimAssist)
            {
                float best = _aimAssistCos;
                float bx = dx;
                float by = dy;
                for (int i = 0; i < _catCount; i++)
                {
                    CatBody o = _cats[i];
                    if (o.Team == c.Team || o.State == CatState.Carried || o.State == CatState.Fall) continue;
                    float ox = o.X - c.X;
                    float oy = o.Y - c.Y;
                    float d = MathF.Sqrt(ox * ox + oy * oy);
                    if (d < Tiny || d > range) continue;
                    float cos = (ox * dx + oy * dy) / d;
                    if (cos >= best)
                    {
                        best = cos;
                        bx = ox / d;
                        by = oy / d;
                    }
                }

                dx = bx;
                dy = by;
            }

            c.LungeX = dx;
            c.LungeY = dy;
            c.FaceX = dx;
            c.FaceY = dy;
        }

        private void BeginLunge(CatBody c, bool charged, float power)
        {
            c.State = CatState.Lunge;
            c.LungeCharged = charged;
            c.LungePower = power;
            c.StateTicks = charged ? _chargeLungeTicks : _lungeTicks;
            c.CooldownTicks = charged ? _chargeCooldownTicks : _cooldownTicks;
            c.HitDone = false;
            _events.Add(SimEventType.LungeStart, c.Index, -1, c.X, c.Y, power, charged ? SimEvent.FlagCharged : 0);
        }

        private void StepLunge(CatBody c)
        {
            float speed = c.LungeCharged ? _t.ChargeLungeSpeed : _t.ShoveLungeSpeed;
            c.X += c.LungeX * speed * Dt;
            c.Y += c.LungeY * speed * Dt;
            CollideStatic(c, false);
            if (!c.HitDone) TryHit(c);
            if (c.State != CatState.Lunge) return;
            c.StateTicks--;
            if (c.StateTicks > 0) return;

            if (!c.HitDone)
            {
                _events.Add(SimEventType.Whiff, c.Index, -1, c.X, c.Y, 0f, c.LungeCharged ? SimEvent.FlagCharged : 0);
            }

            c.State = CatState.Recover;
            c.HoldTicks = 0;
            if (c.LungeCharged)
            {
                c.StateTicks = c.HitDone ? _chargeRecoverHitTicks : _chargeRecoverTicks;
            }
            else
            {
                c.StateTicks = c.HitDone ? _recoverHitTicks : _recoverTicks;
            }
        }

        private void StepRoll(CatBody c)
        {
            float v = MathF.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy);
            if (v <= _t.RollStopSpeed)
            {
                c.Vx = 0f;
                c.Vy = 0f;
                c.State = CatState.GetUp;
                c.StateTicks = _getUpTicks;
                _events.Add(SimEventType.GetUp, c.Index, -1, c.X, c.Y, 0f, 0);
                return;
            }

            float decel = _t.RollDecel;
            if (_hasHazards && IsWet(c.X, c.Y)) decel *= _h.WetRollScale;
            float nv = v - decel * Dt;
            if (nv < 0f) nv = 0f;
            c.Vx *= nv / v;
            c.Vy *= nv / v;
            c.X += c.Vx * Dt;
            c.Y += c.Vy * Dt;
            CollideStatic(c, true);
            Bowl(c);
            CheckFall(c);
        }

        // 돌진이 닿은 상대 하나를 날린다. 같은 편은 닿지 않는다.
        private void TryHit(CatBody a)
        {
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                if (c == a || c.Team == a.Team) continue;
                if (c.State == CatState.Air || c.State == CatState.Fly || c.State == CatState.Carried
                    || c.State == CatState.Fall || c.ImmuneTicks > 0) continue;
                float dx = c.X - a.X;
                float dy = c.Y - a.Y;
                if (dx * dx + dy * dy > _t.HitRange * _t.HitRange) continue;

                if (c.IsRunner && _armorTicks > 0)
                {
                    // 근성: 밀친 쪽이 튕겨 나간다
                    a.HitDone = true;
                    Launch(a, -dx, -dy, _t.ArmorBouncePower, false);
                    _events.Add(SimEventType.ArmorBounce, a.Index, c.Index, c.X, c.Y, _t.ArmorBouncePower, 0);
                    return;
                }

                if (BlockedByItem(a, c, dx, dy)) return;

                if (c.State == CatState.Lunge && !c.HitDone && c.LungeX * a.LungeX + c.LungeY * a.LungeY < _t.ClashDot)
                {
                    a.HitDone = true;
                    c.HitDone = true;
                    _events.Add(SimEventType.Clash, a.Index, c.Index, (a.X + c.X) * 0.5f, (a.Y + c.Y) * 0.5f, _t.ClashPower, 0);
                    Launch(c, dx, dy, _t.ClashPower, false);
                    Launch(a, -dx, -dy, _t.ClashPower, false);
                    return;
                }

                float power = a.LungePower;
                int flags = a.LungeCharged ? SimEvent.FlagCharged : 0;
                if (c.State == CatState.Recover)
                {
                    // 받아치기는 모아 치기의 가장 센 힘을 넘지 않는다 (둘이 겹쳐 골목의 삼분의 일을 날리지 않게)
                    power *= _t.CounterScale;
                    if (power > _t.ChargePowerMax) power = _t.ChargePowerMax;
                    flags |= SimEvent.FlagCounter;
                }

                if (c.IsRunner && a.LungeY > OwnGoalDirY) flags |= SimEvent.FlagOwnGoal;
                a.HitDone = true;
                _events.Add(SimEventType.Hit, a.Index, c.Index, c.X, c.Y, power, flags);
                if (Launch(c, a.LungeX, a.LungeY, power, true)) c.LaunchedBy = a.Index;
                return;
            }
        }

        // 날린다. 깃발 고양이는 근성 칸만큼 덜 밀리고 한 칸이 차며, 털이 서 있으면 날아가지 않는다.
        private bool Launch(CatBody c, float dx, float dy, float power, bool scaleByGrit)
        {
            if (c.IsRunner)
            {
                if (_armorTicks > 0) return false;
                if (scaleByGrit) power /= 1f + _t.GritPerStack * _grit;
                GainGrit(0);
            }

            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < Tiny)
            {
                dx = 0f;
                dy = c.IsRunner ? -1f : 1f;
                d = 1f;
            }

            if (_hasItems) DropItemsInHand(c);
            float v = _t.LaunchSpeed * _launchScale * power / c.Spec.Weight;
            c.Vx = dx / d * v;
            c.Vy = dy / d * v;
            c.State = CatState.Air;
            c.StateTicks = SimTuning.Ticks(_t.AirTimeBase + _t.AirTimePerPower * power);
            c.HoldTicks = 0;
            c.LaunchedBy = -1;
            return true;
        }

        // 날아가거나 구르는 몸은 편을 가리지 않고 닿은 고양이를 날린다 (볼링).
        private void Bowl(CatBody c)
        {
            float v = MathF.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy);
            if (v < _t.BowlMinSpeed) return;
            float reach = _t.CatRadius * 2f;
            for (int i = 0; i < _catCount; i++)
            {
                CatBody o = _cats[i];
                if (o == c || o.ImmuneTicks > 0) continue;

                // 방금 나를 밀친 고양이는 돌진의 끝에서 나와 겹쳐 있다: 제 손으로 날린 몸에 치이지 않는다
                if (o.Index == c.LaunchedBy && c.State == CatState.Air) continue;
                if (!Bowlable(o.State)) continue;
                float dx = o.X - c.X;
                float dy = o.Y - c.Y;
                if (dx * dx + dy * dy >= reach * reach) continue;
                float power = v * _t.BowlTransfer / _t.LaunchSpeed;
                if (Launch(o, c.Vx, c.Vy, power, true))
                {
                    _events.Add(SimEventType.Bowl, c.Index, o.Index, o.X, o.Y, power, 0);
                }

                c.Vx *= _t.BowlKeep;
                c.Vy *= _t.BowlKeep;
                return;
            }
        }

        private static bool Bowlable(CatState state)
        {
            return state == CatState.Free || state == CatState.Windup || state == CatState.Charge || state == CatState.Recover
                || state == CatState.Use || state == CatState.Startle || state == CatState.Dizzy;
        }

        // 서 있는 몸끼리는 겹치지 않는다. 무거운 쪽이 덜 밀린다.
        private void Separate()
        {
            float reach = _t.CatRadius * 2f;
            for (int i = 0; i < _catCount; i++)
            {
                CatBody a = _cats[i];
                if (!a.Grounded) continue;
                for (int j = i + 1; j < _catCount; j++)
                {
                    CatBody b = _cats[j];
                    if (!b.Grounded) continue;
                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 >= reach * reach) continue;
                    float d = MathF.Sqrt(d2);
                    float ux = 1f;
                    float uy = 0f;
                    if (d > Tiny)
                    {
                        ux = dx / d;
                        uy = dy / d;
                    }

                    float push = reach - d;
                    float total = a.Spec.Weight + b.Spec.Weight;
                    float shareA = b.Spec.Weight / total;
                    float shareB = a.Spec.Weight / total;
                    a.X -= ux * push * shareA;
                    a.Y -= uy * push * shareA;
                    b.X += ux * push * shareB;
                    b.Y += uy * push * shareB;
                    CollideStatic(a, false);
                    CollideStatic(b, false);
                }
            }
        }

        private void CollideStatic(CatBody c, bool bounce)
        {
            float r = _t.CatRadius;
            float hw = _course.Width * 0.5f - r;
            float top = _course.Length + _t.EndWallMargin - r;
            float hitSpeed = 0f;

            // 날아가는 몸은 난간 없는 가장자리와 지붕 사이를 막힘없이 지난다 (CheckFall 이 떨어뜨린다)
            bool overEdge = bounce && _hasVoid && MathF.Abs(c.X) > hw && IsOpenEdge(c.X < 0f ? -1 : 1, c.Y);
            if (c.X < -hw && !overEdge)
            {
                c.X = -hw;
                if (bounce && c.Vx < 0f)
                {
                    hitSpeed = -c.Vx;
                    c.Vx = -c.Vx * _t.WallBounce;
                }
            }
            else if (c.X > hw && !overEdge)
            {
                c.X = hw;
                if (bounce && c.Vx > 0f)
                {
                    hitSpeed = c.Vx;
                    c.Vx = -c.Vx * _t.WallBounce;
                }
            }

            if (c.Y < r)
            {
                c.Y = r;
                if (bounce && c.Vy < 0f)
                {
                    hitSpeed = MathF.Max(hitSpeed, -c.Vy);
                    c.Vy = -c.Vy * _t.WallBounce;
                }
            }
            else if (c.Y > top)
            {
                c.Y = top;
                if (bounce && c.Vy > 0f)
                {
                    hitSpeed = MathF.Max(hitSpeed, c.Vy);
                    c.Vy = -c.Vy * _t.WallBounce;
                }
            }

            for (int i = 0; i < _segments.Length; i++)
            {
                Segment s = _segments[i];
                if (!s.Active || (bounce && _course.OpenChokes)) continue;
                if (c.Y + r <= s.Y0 || c.Y - r >= s.Y1) continue;
                float nx = c.X < s.X0 ? s.X0 : (c.X > s.X1 ? s.X1 : c.X);
                float ny = c.Y < s.Y0 ? s.Y0 : (c.Y > s.Y1 ? s.Y1 : c.Y);
                float dx = c.X - nx;
                float dy = c.Y - ny;
                float d2 = dx * dx + dy * dy;
                if (d2 >= r * r) continue;
                float ux;
                float uy;
                if (d2 > Tiny * Tiny)
                {
                    float d = MathF.Sqrt(d2);
                    ux = dx / d;
                    uy = dy / d;
                    c.X = nx + ux * r;
                    c.Y = ny + uy * r;
                }
                else
                {
                    // 벽 안에 들어갔다: 가장 가까운 변으로 내보낸다
                    float left = c.X - s.X0;
                    float right = s.X1 - c.X;
                    float down = c.Y - s.Y0;
                    float up = s.Y1 - c.Y;
                    float min = MathF.Min(MathF.Min(left, right), MathF.Min(down, up));
                    ux = 0f;
                    uy = 0f;
                    if (min == down)
                    {
                        uy = -1f;
                        c.Y = s.Y0 - r;
                    }
                    else if (min == up)
                    {
                        uy = 1f;
                        c.Y = s.Y1 + r;
                    }
                    else if (min == left)
                    {
                        ux = -1f;
                        c.X = s.X0 - r;
                    }
                    else
                    {
                        ux = 1f;
                        c.X = s.X1 + r;
                    }
                }

                if (s.Box >= 0) TouchBox(c, s.Box);
                if (!bounce) continue;
                float vn = c.Vx * ux + c.Vy * uy;
                if (vn < 0f)
                {
                    hitSpeed = MathF.Max(hitSpeed, -vn);
                    c.Vx -= (1f + _t.WallBounce) * vn * ux;
                    c.Vy -= (1f + _t.WallBounce) * vn * uy;
                }
            }

            if (hitSpeed >= WallBounceEventSpeed)
            {
                _events.Add(SimEventType.WallBounce, c.Index, -1, c.X, c.Y, hitSpeed, 0);
            }
        }

        // 상자 더미: 모아 치기의 돌진이나 날아온 몸이 닿으면 기울고, 한 번 더 닿으면 무너져 새 틈이 된다.
        private void TouchBox(CatBody c, int box)
        {
            bool heavy = c.State == CatState.Lunge && c.LungeCharged;
            if (!heavy && (c.State == CatState.Air || c.State == CatState.Roll))
            {
                heavy = c.Vx * c.Vx + c.Vy * c.Vy >= _t.BowlMinSpeed * _t.BowlMinSpeed;
            }

            if (!heavy) return;
            if (_tick - _boxes[box].LastHitTick < _boxGapTicks) return;
            _boxes[box].LastHitTick = _tick;
            _boxes[box].Hits++;
            int choke = _boxes[box].Choke;
            GapData span = _boxes[box].Span;
            if (_boxes[box].Hits >= _t.BoxHitsToCollapse)
            {
                _segments[_boxes[box].Segment].Active = false;
                _gaps[choke][_gapCounts[choke]] = span;
                _gapCounts[choke]++;
                _events.Add(SimEventType.BoxCollapse, c.Index, choke, span.Center, ChokeY(choke), _boxes[box].Hits, 0);
            }
            else
            {
                _events.Add(SimEventType.BoxTilt, c.Index, choke, span.Center, ChokeY(choke), _boxes[box].Hits, 0);
            }
        }
    }
}
