using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 맵의 장치 (허브 §9): 빈 곳과 떨어짐, 실외기 바람, 젖은 바닥, 지나다니는 것들(장화, 순찰 청소기, 거대 털실).
    /// 전부 달린 시간만 보고 돌아 전반과 후반이 같고, 편을 가리지 않는다. 장치가 없는 코스에서는 이 파일의 어떤 것도 세계를 바꾸지 않는다.
    /// </summary>
    public sealed partial class World
    {
        // 거대 털실이 한꺼번에 굴러다닐 수 있는 수. 하나가 골목을 다 내려가는 동안 다음 것이 나온다.
        private const int MaxGiants = 3;

        // 결승선 너머에서 나와 출발선 아래로 사라진다
        private const float GiantMargin = 2f;

        private readonly HazardTuning _h;
        private readonly Mover[] _movers;
        private readonly int _firstGiant;
        private readonly bool _hasVoid;
        private readonly bool _hasHazards;
        private readonly int _windPeriodTicks;
        private readonly int _windWarnTicks;
        private readonly int _windBlowTicks;
        private readonly int _bootPeriodTicks;
        private readonly int _bootWarnTicks;
        private readonly int _patrolTurnTicks;
        private readonly int _fallDropTicks;
        private readonly int _fallRunnerTicks;
        private readonly int _fallBlockerTicks;

        private MutatorData _mutator;
        private float _launchScale = 1f;
        private int _giants;

        public HazardTuning Hazards => _h;

        /// <summary>코스에 장치가 있거나 거대 털실이 구르는 판인가.</summary>
        public bool HasHazards => _hasHazards || HasGiants;

        /// <summary>이 턴의 변형 규칙 (없으면 null).</summary>
        public MutatorData Mutator => _mutator;
        public int MoverCount => HasGiants ? _movers.Length : _firstGiant;

        /// <summary>나타날 수 있는 것까지 센 수 (그림을 미리 만든다).</summary>
        public int MoverSlots => _movers.Length;
        public int WindCount => _course.Winds.Length;

        private bool HasGiants => _mutator != null && _mutator.YarnEverySeconds > 0f;

        public Mover GetMover(int index)
        {
            return _movers[index];
        }

        /// <summary>그 바람의 때와, 그 때가 시작되고 지난 시간 (초).</summary>
        public HazardPhase GetWind(int index, out float seconds)
        {
            HazardPhase phase = WindPhase(index, out int ticks);
            seconds = ticks * Dt;
            return phase;
        }

        /// <summary>그것이 ahead 초 뒤에 있을 자리. 순찰이 길을 꺾는 것은 보지 않는다.</summary>
        public static void PredictMover(Mover mover, float ahead, out float x, out float y)
        {
            float going = ahead;
            if (mover.Phase == HazardPhase.Warn) going = MathF.Max(0f, ahead - mover.WarnLeft);
            x = mover.X + mover.DirX * mover.Speed * going;
            y = mover.Y + mover.DirY * mover.Speed * going;
        }

        /// <summary>그 자리의 바닥이 비어 있는가 (지붕 사이, 난간 없는 가장자리 밖).</summary>
        public bool IsVoid(float x, float y)
        {
            if (!_hasVoid) return false;
            if (MathF.Abs(x) > _course.Width * 0.5f && IsOpenEdge(x < 0f ? -1 : 1, y)) return true;
            if (!_course.OpenChokes) return false;
            for (int i = 0; i < _segments.Length; i++)
            {
                Segment s = _segments[i];
                if (x > s.X0 && x < s.X1 && y > s.Y0 && y < s.Y1) return true;
            }

            return false;
        }

        /// <summary>그 높이의 옆 가장자리에 난간이 없는가.</summary>
        public bool IsOpenEdge(int side, float y)
        {
            foreach (EdgeData edge in _course.Edges)
            {
                if (edge.Side == side && y > edge.Y0 && y < edge.Y1) return true;
            }

            return false;
        }

        /// <summary>그 자리가 젖은 바닥인가 (구르는 몸이 더 멀리 간다).</summary>
        public bool IsWet(float x, float y)
        {
            foreach (AreaData area in _course.Wet)
            {
                if (area.Contains(x, y)) return true;
            }

            return false;
        }

        /// <summary>이 턴에 변형 규칙을 건다. Begin 뒤, 소품을 주기 전에 부른다.</summary>
        public void SetMutator(MutatorData mutator)
        {
            _mutator = mutator;
            if (mutator == null) return;
            if (mutator.LaunchScale > 0f) _launchScale = mutator.LaunchScale;
            if (mutator.CucumbersPerSection > 0) PlaceCucumbers(mutator);
        }

        private static Mover[] BuildMovers(CourseData course, out int firstGiant)
        {
            int patrols = course.Patrol.Length > 1 ? 1 : 0;
            firstGiant = course.Boots.Length + patrols;
            var movers = new Mover[firstGiant + MaxGiants];
            for (int i = 0; i < movers.Length; i++)
            {
                MoverKind kind = i < course.Boots.Length ? MoverKind.Boot : (i < firstGiant ? MoverKind.Patrol : MoverKind.GiantYarn);
                movers[i] = new Mover(i, kind);
            }

            return movers;
        }

        private void ResetHazards()
        {
            _mutator = null;
            _launchScale = 1f;
            _giants = 0;
            foreach (Mover mover in _movers)
            {
                mover.Serial = 0;
                mover.Phase = HazardPhase.Idle;
                mover.Speed = 0f;
                mover.PauseTicks = 0;
                mover.WarnLeft = 0f;
                if (mover.Kind != MoverKind.Patrol) continue;
                mover.Phase = HazardPhase.Active;
                mover.X = _course.Patrol[0].X;
                mover.Y = _course.Patrol[0].Y;
                mover.Radius = _h.PatrolRadius;
                mover.Power = _h.PatrolPower;
                mover.Goal = 1;
                mover.Step = 1;
                mover.Serial = 1;
                AimPatrol(mover);
            }
        }

        // 변형 규칙은 Begin 뒤에 거는 차림이라 견주기만 한다. 거대 털실 자리까지 모든 장치를 지난다.
        private void VisitHazards<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            v.Check(SimState.Print(_mutator));
            _launchScale = v.Float(_launchScale);
            _giants = v.Int(_giants);
            for (int i = 0; i < _movers.Length; i++)
            {
                _movers[i].Visit(ref v);
            }
        }

        private uint FoldHazards(uint h)
        {
            for (int i = 0; i < MoverCount; i++)
            {
                Mover mover = _movers[i];
                h = Fold(h, (uint)mover.Phase);
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(mover.X));
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(mover.Y));
            }

            return h;
        }

        // 장치는 달리는 동안만 돈다
        private void StepHazards()
        {
            if (_phase != TurnPhase.Run) return;
            for (int i = 0; i < _course.Winds.Length; i++) StepWind(i);
            for (int i = 0; i < MoverCount; i++)
            {
                Mover mover = _movers[i];
                switch (mover.Kind)
                {
                    case MoverKind.Boot:
                        StepBoot(mover);
                        break;
                    case MoverKind.Patrol:
                        StepPatrol(mover);
                        break;
                    case MoverKind.GiantYarn:
                        StepGiant(mover);
                        break;
                }

                if (mover.Phase == HazardPhase.Active) MeetCats(mover);
            }
        }

        // 소품 잔치는 소품을, 거대 털실은 새 털실을 정해진 때마다 낸다
        private void StepMutator()
        {
            if (_phase != TurnPhase.Run) return;
            if (_mutator.ItemRefillSeconds > 0f && _clockTicks > 0 && _clockTicks % SimTuning.Ticks(_mutator.ItemRefillSeconds) == 0)
            {
                for (int i = 0; i < _catCount; i++)
                {
                    CatBody c = _cats[i];
                    if (c.Item == ItemKind.None) continue;
                    c.ItemUses = c.ItemUsesFull;
                    _events.Add(SimEventType.ItemRefill, i, -1, c.X, c.Y, (float)c.Item, 0);
                }
            }

            if (!HasGiants || (_clockTicks + 1) % SimTuning.Ticks(_mutator.YarnEverySeconds) != 0) return;
            for (int i = _firstGiant; i < _movers.Length; i++)
            {
                Mover giant = _movers[i];
                if (giant.Phase != HazardPhase.Idle) continue;

                // 가운데, 왼쪽, 오른쪽을 번갈아 구른다
                int lane = _giants % 3;
                giant.X = lane == 0 ? 0f : (lane == 1 ? -_mutator.YarnLane : _mutator.YarnLane);
                giant.Y = _course.Length + GiantMargin;
                giant.DirX = 0f;
                giant.DirY = -1f;
                giant.Speed = _mutator.YarnSpeed;
                giant.Radius = _mutator.YarnRadius;
                giant.Power = _mutator.YarnPower;
                giant.Phase = HazardPhase.Active;
                giant.Serial++;
                _giants++;
                _events.Add(SimEventType.GiantYarnStart, -1, i, giant.X, giant.Y, 0f, 0);
                return;
            }
        }

        private HazardPhase WindPhase(int index, out int ticks)
        {
            return Cycle(_course.Winds[index].Offset, _windPeriodTicks, _windWarnTicks, _windBlowTicks, out ticks);
        }

        // 첫 예고가 offset 에 오고, 예고 → 작동 → 쉼이 period 마다 되풀이된다. ticks 는 지금 때가 시작되고 지난 틱이다.
        private HazardPhase Cycle(float offset, int period, int warn, int active, out int ticks)
        {
            ticks = _clockTicks - SimTuning.Ticks(offset);
            if (ticks < 0 || _phase == TurnPhase.Prep)
            {
                ticks = 0;
                return HazardPhase.Idle;
            }

            ticks %= period;
            if (ticks < warn) return HazardPhase.Warn;
            ticks -= warn;
            if (ticks < active) return HazardPhase.Active;
            ticks -= active;
            return HazardPhase.Idle;
        }

        private void StepWind(int index)
        {
            WindData wind = _course.Winds[index];
            HazardPhase phase = WindPhase(index, out int ticks);
            float middle = (wind.Y0 + wind.Y1) * 0.5f;
            if (ticks == 0 && phase == HazardPhase.Warn) _events.Add(SimEventType.WindWarn, -1, index, 0f, middle, wind.Dir, 0);
            if (phase != HazardPhase.Active) return;
            if (ticks == 0) _events.Add(SimEventType.WindBlow, -1, index, 0f, middle, wind.Dir, 0);
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                if (c.Y < wind.Y0 || c.Y > wind.Y1) continue;
                bool loose = c.State == CatState.Air || c.State == CatState.Roll;
                if (!loose && !c.Grounded && c.State != CatState.Lunge) continue;
                c.X += wind.Dir * _h.WindSpeed * (loose ? _h.WindTumbleScale : 1f) * Dt;
                CollideStatic(c, loose);
                if (loose) CheckFall(c);
            }
        }

        private void StepBoot(Mover boot)
        {
            BootData data = _course.Boots[boot.Index];
            float start = -data.Dir * (_course.Width * 0.5f + _h.BootRadius);
            int walk = SimTuning.Ticks(MathF.Abs(start) * 2f / _h.BootSpeed);
            HazardPhase phase = Cycle(data.Offset, _bootPeriodTicks, _bootWarnTicks, walk, out int ticks);
            boot.Radius = _h.BootRadius;
            boot.Power = _h.BootPower;
            boot.DirX = data.Dir;
            boot.DirY = 0f;
            boot.Y = data.Y;
            boot.Phase = phase;
            boot.Speed = phase == HazardPhase.Idle ? 0f : _h.BootSpeed;
            boot.X = start;
            boot.WarnLeft = 0f;
            if (phase == HazardPhase.Warn)
            {
                boot.WarnLeft = (_bootWarnTicks - ticks) * Dt;
                if (ticks != 0) return;
                boot.Serial++;
                _events.Add(SimEventType.BootWarn, -1, boot.Index, start, data.Y, data.Dir, 0);
            }
            else if (phase == HazardPhase.Active)
            {
                boot.X = start + data.Dir * _h.BootSpeed * (ticks + 1) * Dt;
                if (ticks == 0) _events.Add(SimEventType.BootStart, -1, boot.Index, start, data.Y, data.Dir, 0);
            }
        }

        private void StepPatrol(Mover patrol)
        {
            if (patrol.PauseTicks > 0)
            {
                patrol.PauseTicks--;
                patrol.Speed = patrol.PauseTicks > 0 ? 0f : _h.PatrolSpeed;
                return;
            }

            patrol.Speed = _h.PatrolSpeed;
            PointData goal = _course.Patrol[patrol.Goal];
            float dx = goal.X - patrol.X;
            float dy = goal.Y - patrol.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            float step = _h.PatrolSpeed * Dt;
            if (d > step)
            {
                patrol.X += dx / d * step;
                patrol.Y += dy / d * step;
                return;
            }

            patrol.X = goal.X;
            patrol.Y = goal.Y;
            int next = patrol.Goal + patrol.Step;
            if (next < 0 || next >= _course.Patrol.Length)
            {
                // 길 끝: 잠깐 서서 돌아선다
                patrol.Step = -patrol.Step;
                next = patrol.Goal + patrol.Step;
                patrol.PauseTicks = _patrolTurnTicks;
                patrol.Speed = 0f;
                patrol.Serial++;
                _events.Add(SimEventType.PatrolTurn, -1, patrol.Index, patrol.X, patrol.Y, 0f, 0);
            }

            patrol.Goal = next;
            AimPatrol(patrol);
        }

        private void AimPatrol(Mover patrol)
        {
            PointData goal = _course.Patrol[patrol.Goal];
            float dx = goal.X - patrol.X;
            float dy = goal.Y - patrol.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < Tiny) return;
            patrol.DirX = dx / d;
            patrol.DirY = dy / d;
        }

        private void StepGiant(Mover giant)
        {
            if (giant.Phase == HazardPhase.Idle) return;
            giant.Y -= giant.Speed * Dt;
            if (giant.Y > -GiantMargin) return;
            giant.Phase = HazardPhase.Idle;
            giant.Speed = 0f;
        }

        // 지나다니는 것은 움직이는 벽이다: 서 있는 몸은 밀려 날아가고, 날아온 몸은 튕긴다
        private void MeetCats(Mover mover)
        {
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                bool riding = c.State == CatState.Ride;
                bool loose = c.State == CatState.Air || c.State == CatState.Roll;
                if (!riding && !loose && !c.Grounded && c.State != CatState.Lunge) continue;
                float reach = mover.Radius + (riding ? _it.VacuumRadius : _t.CatRadius);
                float dx = c.X - mover.X;
                float dy = c.Y - mover.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (d >= reach) continue;
                float nx = d > Tiny ? dx / d : -mover.DirY;
                float ny = d > Tiny ? dy / d : mover.DirX;
                if (riding)
                {
                    c.X = mover.X + nx * reach;
                    c.Y = mover.Y + ny * reach;
                    CollideStatic(c, false);
                    Crash(c);
                    continue;
                }

                float side = mover.Kind == MoverKind.GiantYarn ? GiantSide(mover, nx) : nx;
                if (!loose && c.ImmuneTicks <= 0 && Launch(c, mover.DirX + side, mover.DirY + ny, mover.Power, true))
                {
                    _events.Add(SimEventType.HazardBump, -1, i, c.X, c.Y, mover.Power, (int)mover.Kind);
                    continue;
                }

                // 날릴 수 없는 몸(털이 섰거나 막 일어났거나 이미 구르는)은 비켜 세운다
                c.X = mover.X + nx * reach;
                c.Y = mover.Y + ny * reach;
                if (loose)
                {
                    float into = c.Vx * nx + c.Vy * ny;
                    if (into < 0f)
                    {
                        c.Vx -= (1f + _t.WallBounce) * into * nx;
                        c.Vy -= (1f + _t.WallBounce) * into * ny;
                    }
                }

                CollideStatic(c, loose);
            }

            SweepItems(mover);
        }

        // 거대 털실은 골목을 끝까지 구른다: 한가운데로 맞은 고양이를 앞으로만 밀면 굴러가는 내내 또 치인다.
        // 자리가 있는 쪽의 옆으로 비켜 보낸다.
        private float GiantSide(Mover giant, float nx)
        {
            float side = nx < 0f ? -1f : 1f;
            float room = _course.Width * 0.5f - side * giant.X - giant.Radius;
            return room > _t.CatRadius * 2f ? side : nx;
        }

        // 놓인 오이와 구르는 털실은 지나간 자리에서 치워진다
        private void SweepItems(Mover mover)
        {
            if (!_hasItems) return;
            foreach (FieldItem item in _items)
            {
                if (!item.Active || item.Kind == ItemKind.Spring) continue;
                float reach = mover.Radius + (item.Kind == ItemKind.Yarn ? _it.YarnRadius : _it.CucumberBody);
                float dx = item.X - mover.X;
                float dy = item.Y - mover.Y;
                if (dx * dx + dy * dy < reach * reach) EndItem(item, SimEvent.FlagCleared);
            }
        }

        // 구르다가 (옆 가장자리는 날다가도) 빈 곳 위에 오면 떨어진다. 걷거나 돌진하는 발은 가장자리에서 멈춘다.
        private bool CheckFall(CatBody c)
        {
            if (!_hasVoid || (c.State != CatState.Roll && c.State != CatState.Air)) return false;
            bool beyond = MathF.Abs(c.X) > _course.Width * 0.5f;
            if (c.State == CatState.Air && !beyond) return false;
            if (!IsVoid(c.X, c.Y)) return false;
            c.State = CatState.Fall;
            c.StateTicks = c.IsRunner ? _fallRunnerTicks : _fallBlockerTicks;
            c.HoldTicks = 0;
            c.LaunchedBy = -1;
            c.Vx = 0f;
            c.Vy = 0f;
            _events.Add(SimEventType.Fall, c.Index, -1, c.X, c.Y, 0f, 0);
            if (c.IsRunner && _armorTicks <= 0) GainGrit(0);
            return true;
        }

        private void StepFall(CatBody c)
        {
            c.StateTicks--;
            int total = c.IsRunner ? _fallRunnerTicks : _fallBlockerTicks;
            if (c.StateTicks == total - _fallDropTicks)
            {
                PlaceSafe(c);
                _events.Add(SimEventType.FallReturn, c.Index, -1, c.X, c.Y, 0f, 0);
            }

            if (c.StateTicks > 0) return;
            c.State = CatState.Free;
            c.ImmuneTicks = _immuneTicks;
            c.FaceX = 0f;
            c.FaceY = c.IsRunner ? 1f : -1f;
        }

        // 가까운 안전한 자리. 지붕 사이에 떨어졌으면 깃발 고양이는 아래 지붕, 막는 고양이는 위 지붕이다: 떨어져서 앞서 가는 일이 없다.
        private void PlaceSafe(CatBody c)
        {
            float hw = _course.Width * 0.5f - _t.CatRadius - _h.FallInset;
            c.X = c.X < -hw ? -hw : (c.X > hw ? hw : c.X);
            if (_course.OpenChokes)
            {
                float half = _course.ChokeThickness * 0.5f + _t.CatRadius + _h.FallInset;
                foreach (ChokeData choke in _course.Chokes)
                {
                    if (MathF.Abs(c.Y - choke.Y) < half) c.Y = choke.Y + (c.IsRunner ? -half : half);
                }
            }

            CollideStatic(c, false);
        }

        // 오이 풍년: 첫 길목 뒤부터 길목 사이마다 좌우로 번갈아 놓는다. 임자가 없고 사라지지 않는다.
        private void PlaceCucumbers(MutatorData mutator)
        {
            int placed = 0;
            for (int i = 1; i < _course.Chokes.Length; i++)
            {
                float from = _course.Chokes[i - 1].Y;
                float gap = (_course.Chokes[i].Y - from) / (mutator.CucumbersPerSection + 1);
                for (int k = 1; k <= mutator.CucumbersPerSection; k++)
                {
                    FieldItem cucumber = NewItem(ItemKind.Cucumber, null, int.MaxValue);
                    cucumber.X = placed % 2 == 0 ? -mutator.CucumberAside : mutator.CucumberAside;
                    cucumber.Y = from + gap * k;
                    placed++;
                }
            }

            _hasItems = true;
        }
    }
}
