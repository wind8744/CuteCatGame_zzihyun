using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 맵의 장치 (허브 §9): 실외기 바람과 빨래, 장화, 순찰 청소기, 거대 털실. 당하기 전에 보이는 것이 일이라
    /// 움직일 자리와 길을 바닥에 먼저 그린다. 때와 자리는 세계에서 읽기만 한다. 전부 미리 만들어 두고 켜고 끈다.
    /// </summary>
    internal sealed class HazardsView
    {
        private const float FeetDrop = CatView.FeetDrop;

        // 담에 붙여 세우는 것의 가운데 (코스의 옆 가장자리에서, u). 통로를 막은 것처럼 보이지 않는다.
        private const float WallInset = 0.2f;

        // 실외기 그림 속 날개의 자리 (왼쪽 기준)
        private const float FanX = -0.22f;
        private const float FanY = 0.52f;
        private const int Streaks = 7;

        // 빨랫줄의 높이 (기둥의 밑에서)와 줄 그림의 양끝
        private const float RopeHeight = 1.97f;
        private const float RopeHalf = 2.06f;
        private const float RopeWidth = 0.045f;

        // 빨래가 얼굴을 가리는 자리 (줄의 가운데에서, u)
        private const float ClothHalfWidth = 2.1f;
        private const float ClothDrop = 1.3f;

        private const float BootHalfWidth = 1f;
        private const float BootTall = 2.6f;
        private const float BellLift = 1.2f;
        private const float WarningLift = 1.1f;
        private const int PathMarks = 9;
        private const int PatrolMarks = 3;

        // 바닥의 길 표시를 움직이는 것의 가장자리에서 이만큼 띄운다
        private const float PathStart = 0.5f;

        // 그림자가 예고 동안 자라기 시작하는 크기
        private const float ShadowStart = 0.35f;

        private readonly MapAsset _map;
        private readonly HazardFxAsset _fx;
        private readonly MatchArtAsset _art;
        private readonly WindArt[] _winds;
        private readonly MoverArt[] _movers;
        private float _time;

        public HazardsView(Transform parent, World world, MapAsset map, MatchArtAsset art, HazardFxAsset fx)
        {
            _map = map;
            _art = art;
            _fx = fx;
            float half = world.Course.Width * 0.5f;
            _winds = new WindArt[world.WindCount];
            for (int i = 0; i < _winds.Length; i++) _winds[i] = NewWind(parent, world.Course.Winds[i], half, i);
            _movers = new MoverArt[world.MoverSlots];
            for (int i = 0; i < _movers.Length; i++) _movers[i] = new MoverArt(parent, i, map, art);
            if (world.Course.Patrol.Length > 0)
            {
                PointData start = world.Course.Patrol[0];
                float x = start.X < 0f ? -half - WallInset * 0.5f : half + WallInset * 0.5f;
                SpriteKit.Place(parent, "Dock", map.Dock, art.SpriteMaterial, new Vector2(x, start.Y), DrawOrder.Depth(start.Y));
            }
        }

        /// <summary>그 장치의 몸이 보이는가 (테스트가 본다).</summary>
        public bool IsShown(int mover)
        {
            return _movers[mover].Body.enabled;
        }

        /// <summary>그 장치의 예고(길이나 그림자)가 보이는가.</summary>
        public bool IsWarned(int mover)
        {
            MoverArt slot = _movers[mover];
            foreach (SpriteRenderer mark in slot.Path)
            {
                if (mark.enabled) return true;
            }

            return slot.Warning.enabled;
        }

        /// <summary>그 바람의 빨래가 얼마나 날리는가: 0 쉼, 1 예고, 2 부는 중.</summary>
        public int WindStrength(int wind)
        {
            return _winds[wind].Strength;
        }

        public void BeginTurn()
        {
            foreach (MoverArt mover in _movers) mover.Hide();
            foreach (WindArt wind in _winds) wind.Alpha = 1f;
        }

        /// <summary>한 프레임. deltaTime 은 판의 시간이고, 얼굴을 가리는지는 cats 의 자리로 본다.</summary>
        public void Render(IMatchScene scene, CatView[] cats, float deltaTime)
        {
            World world = scene.World;
            _time += deltaTime;
            for (int i = 0; i < _winds.Length; i++) RenderWind(world, i, cats, deltaTime);
            for (int i = 0; i < _movers.Length; i++)
            {
                MoverArt slot = _movers[i];
                Mover mover = i < world.MoverCount ? world.GetMover(i) : null;
                if (mover == null || mover.Phase == HazardPhase.Idle)
                {
                    if (slot.IsLive) slot.Hide();
                    continue;
                }

                slot.IsLive = true;
                float x = mover.X - mover.DirX * mover.Speed * scene.DrawLag;
                float y = mover.Y - mover.DirY * mover.Speed * scene.DrawLag;
                switch (mover.Kind)
                {
                    case MoverKind.Boot:
                        RenderBoots(world, mover, slot, x, y, cats, deltaTime);
                        break;
                    case MoverKind.Patrol:
                        RenderPatrol(mover, slot, x, y);
                        break;
                    case MoverKind.GiantYarn:
                        RenderGiant(mover, slot, x, y, deltaTime);
                        break;
                }
            }
        }

        private WindArt NewWind(Transform parent, WindData wind, float half, int index)
        {
            Transform root = new GameObject("Wind" + index).transform;
            root.SetParent(parent, false);
            var art = new WindArt();
            Material material = _art.SpriteMaterial;

            // 실외기는 바람이 오는 쪽의 담에 선다. 그림의 날개는 왼쪽에 있어 오른쪽 담에서는 그대로 왼쪽을 본다.
            bool fromRight = wind.Dir < 0f;
            float acX = fromRight ? half + WallInset : -half - WallInset;
            float acY = wind.Y0 + (wind.Y1 - wind.Y0) * 0.35f;
            int order = DrawOrder.Depth(acY);
            SpriteKit.Place(root, "Ac", _map.AcUnit, material, new Vector2(acX, acY), order).flipX = !fromRight;
            var fanAt = new Vector2(acX + (fromRight ? FanX : -FanX), acY + FanY);
            art.Fan = SpriteKit.Place(root, "Fan", _map.AcFan, material, fanAt, order + DrawOrder.Body).transform;
            art.Warning = SpriteKit.Place(
                root, "Warning", _art.Warning, material, new Vector2(Mathf.Clamp(acX, -half + WallInset, half - WallInset), acY + WarningLift + FanY), DrawOrder.Star);

            float lineY = Mathf.Lerp(wind.Y0, wind.Y1, _fx.LaundryPlace);
            int lineOrder = DrawOrder.Depth(lineY);
            float poleX = half + WallInset * 0.5f;
            SpriteKit.Place(root, "PoleLeft", _map.LaundryPole, material, new Vector2(-poleX, lineY), lineOrder);
            SpriteKit.Place(root, "PoleRight", _map.LaundryPole, material, new Vector2(poleX, lineY), lineOrder);
            float rope = lineY + RopeHeight;
            art.RopeLeft = Rope(root, new Vector2(-poleX, rope), new Vector2(-RopeHalf, rope), lineOrder);
            art.RopeRight = Rope(root, new Vector2(poleX, rope), new Vector2(RopeHalf, rope), lineOrder);
            art.Cloth = SpriteKit.Place(root, "Laundry", _map.GetLaundry(0), material, new Vector2(0f, rope), lineOrder + DrawOrder.Front);

            // 그림의 빨래는 오른쪽으로 날린다
            art.Cloth.flipX = fromRight;
            for (int i = 0; i < Streaks; i++)
            {
                art.Streaks[i] = SpriteKit.Place(root, "Streak" + i, _map.Wind, material, Vector2.zero, DrawOrder.Badge);
                art.Streaks[i].flipX = fromRight;
                art.Streaks[i].enabled = false;
            }

            return art;
        }

        // 빨래 그림의 줄은 짧다. 담의 기둥까지는 같은 굵기의 선으로 잇는다.
        private LineRenderer Rope(Transform parent, Vector2 from, Vector2 to, int order)
        {
            var rope = new GameObject("Rope").AddComponent<LineRenderer>();
            rope.transform.SetParent(parent, false);
            rope.useWorldSpace = false;
            rope.sharedMaterial = _art.SpriteMaterial;
            rope.widthMultiplier = RopeWidth;
            rope.startColor = rope.endColor = new Color32(35, 29, 36, 255);
            rope.sortingOrder = order;
            rope.positionCount = 2;
            rope.SetPosition(0, from);
            rope.SetPosition(1, to);
            return rope;
        }

        private void RenderWind(World world, int index, CatView[] cats, float deltaTime)
        {
            WindArt art = _winds[index];
            WindData wind = world.Course.Winds[index];
            HazardPhase phase = world.GetWind(index, out float _);
            bool isBlowing = phase == HazardPhase.Active;
            art.Strength = isBlowing ? 2 : (phase == HazardPhase.Warn ? 1 : 0);
            float spin = isBlowing ? _fx.FanBlowSpeed : (art.Strength == 1 ? _fx.FanWarnSpeed : _fx.FanIdleSpeed);
            art.Angle = Mathf.Repeat(art.Angle - spin * deltaTime, 360f);
            art.Fan.localRotation = Quaternion.Euler(0f, 0f, art.Angle);
            art.Warning.enabled = art.Strength == 1;
            if (art.Warning.enabled) Pulse(art.Warning);

            art.Cloth.sprite = _map.GetLaundry(art.Strength);
            float sway = art.Strength == 0 ? 0f : Mathf.Sin(_time * _fx.LaundrySwaySpeed) * _fx.LaundrySway * art.Strength * 0.5f;
            art.Cloth.transform.localRotation = Quaternion.Euler(0f, 0f, sway);

            // 흔들리는 줄의 끝을 기둥의 줄이 따라간다
            Vector3 hung = art.Cloth.transform.localPosition;
            float swayed = sway * Mathf.Deg2Rad;
            var end = new Vector3(Mathf.Cos(swayed) * RopeHalf, Mathf.Sin(swayed) * RopeHalf, 0f);
            art.RopeLeft.SetPosition(1, hung - end);
            art.RopeRight.SetPosition(1, hung + end);
            Vector3 line = art.Cloth.transform.position;
            bool covers = Covers(cats, line.x, line.y - ClothDrop, ClothHalfWidth, ClothDrop);
            art.Alpha = Fade(art.Cloth, art.Alpha, covers, deltaTime);

            // 바람의 결: 구간 안을 옆으로 흘러간다. 예고에는 실외기 앞의 둘만 흐리게 인다.
            float width = world.Course.Width;
            for (int i = 0; i < Streaks; i++)
            {
                SpriteRenderer streak = art.Streaks[i];
                bool isShown = isBlowing || (art.Strength == 1 && i < 2);
                streak.enabled = isShown;
                if (!isShown) continue;
                float run = Mathf.Repeat(_time * _fx.StreakSpeed / width + i * 0.37f, 1f);
                float from = -wind.Dir * width * 0.5f;
                streak.transform.localPosition = new Vector3(
                    from + wind.Dir * width * (isBlowing ? run : run * 0.3f), Mathf.Lerp(wind.Y0, wind.Y1, (i + 0.5f) / Streaks), 0f);
                float edge = Mathf.Sin(run * Mathf.PI);
                streak.color = new Color(1f, 1f, 1f, edge * _fx.StreakAlpha * (isBlowing ? 1f : 0.6f));
            }
        }

        // 두 발이 번갈아 디디며 가로지른다. 부딪치는 원은 두 발의 가운데다.
        private void RenderBoots(World world, Mover boot, MoverArt slot, float x, float y, CatView[] cats, float deltaTime)
        {
            float dir = boot.DirX < 0f ? -1f : 1f;
            float half = world.Course.Width * 0.5f;
            bool isWarning = boot.Phase == HazardPhase.Warn;
            float feet = y - FeetDrop;

            // 종은 장화가 들어올 쪽의 담에서 울린다
            slot.Bell.enabled = true;
            slot.Bell.transform.localPosition = new Vector3(-dir * half, y + BellLift, 0f);
            slot.Bell.transform.localRotation = Quaternion.Euler(0f, 0f, isWarning ? Mathf.Sin(_time * _fx.BellSpeed) * _fx.BellDegrees : 0f);
            slot.Bell.sortingOrder = DrawOrder.Badge;
            slot.Warning.enabled = isWarning;
            if (isWarning)
            {
                slot.Warning.transform.localPosition = new Vector3(-dir * (half - WarningLift), y + WarningLift * 0.5f, 0f);
                Pulse(slot.Warning);
            }

            // 예고 동안 그림자가 담 쪽에서 자라 들어온다
            float grown = isWarning ? Mathf.Lerp(1f, ShadowStart, Mathf.Clamp01(boot.WarnLeft)) : 1f;
            float shadowX = isWarning ? -dir * (half - boot.Radius * 0.5f) : x;
            slot.Shadow.enabled = true;
            slot.Shadow.sprite = _map.BootShadow;
            slot.Shadow.transform.localPosition = new Vector3(shadowX, feet, 0f);
            slot.Shadow.transform.localScale = Vector3.one * (grown * _fx.BootSize);

            // 지나갈 길 전부. 이미 지난 곳은 끈다.
            for (int i = 0; i < slot.Path.Length; i++)
            {
                float at = -dir * half + dir * _fx.PathGap * (i + 0.5f);
                SpriteRenderer mark = slot.Path[i];
                mark.enabled = Mathf.Abs(at) < half && (at - x) * dir > boot.Radius + PathStart;
                if (mark.enabled) Mark(mark, at, y, dir, 0f, i);
            }

            slot.Body.enabled = !isWarning;
            slot.Twin.enabled = !isWarning;
            if (isWarning) return;
            float phase = x / _fx.Stride * Mathf.PI;
            float swing = Mathf.Cos(phase) * _fx.Stride * 0.25f;
            Foot(slot.Body, x + dir * swing, feet - 0.12f, Mathf.Max(0f, -Mathf.Sin(phase) * dir), dir);
            Foot(slot.Twin, x - dir * swing, feet + 0.18f, Mathf.Max(0f, Mathf.Sin(phase) * dir), dir);
            slot.Alpha = Fade(slot.Body, slot.Alpha, Covers(cats, x, feet + 0.4f, BootHalfWidth, BootTall), deltaTime);
            slot.Twin.color = slot.Body.color;
        }

        // 발끝은 그림의 오른쪽이다
        private void Foot(SpriteRenderer foot, float x, float y, float lift, float dir)
        {
            foot.sprite = _map.Boot;
            foot.flipX = dir < 0f;
            foot.transform.localPosition = new Vector3(x, y + lift * _fx.BootLift, 0f);
            foot.transform.localScale = Vector3.one * _fx.BootSize;
            foot.sortingOrder = DrawOrder.Depth(y) + DrawOrder.Body;
        }

        private void RenderPatrol(Mover patrol, MoverArt slot, float x, float y)
        {
            bool isTurning = patrol.Speed <= 0f;
            float feet = y - FeetDrop;
            slot.Body.enabled = true;
            slot.Body.sprite = _map.Patrol;
            if (Mathf.Abs(patrol.DirX) > 0.1f) slot.Body.flipX = patrol.DirX < 0f;
            float shake = isTurning ? 0f : Mathf.Sin(_time * _fx.PatrolShakeSpeed) * _fx.PatrolShake;
            slot.Body.transform.localPosition = new Vector3(x + shake, feet, 0f);
            slot.Body.sortingOrder = DrawOrder.Depth(feet) + DrawOrder.Body;
            for (int i = 0; i < slot.Path.Length; i++)
            {
                SpriteRenderer mark = slot.Path[i];
                mark.enabled = i < PatrolMarks;
                float along = patrol.Radius + PathStart + _fx.PathGap * i;
                if (mark.enabled) Mark(mark, x + patrol.DirX * along, y + patrol.DirY * along, patrol.DirX, patrol.DirY, i);
            }

            // 멈춰 섰으면 곧 돌아선다
            slot.Warning.enabled = isTurning;
            if (!isTurning) return;
            slot.Warning.transform.localPosition = new Vector3(x, y + WarningLift, 0f);
            Pulse(slot.Warning);
        }

        private void RenderGiant(Mover yarn, MoverArt slot, float x, float y, float deltaTime)
        {
            float feet = y - yarn.Radius * 0.5f;
            float size = yarn.Radius * 2f / SpriteKit.Width(_art.YarnBall);
            slot.Angle = Mathf.Repeat(slot.Angle + yarn.Speed / yarn.Radius * Mathf.Rad2Deg * deltaTime, 360f);
            slot.Body.enabled = true;
            slot.Body.sprite = _art.YarnBall;
            slot.Body.transform.localPosition = new Vector3(x, feet + yarn.Radius, 0f);
            slot.Body.transform.localRotation = Quaternion.Euler(0f, 0f, slot.Angle);
            slot.Body.transform.localScale = Vector3.one * size;
            slot.Body.sortingOrder = DrawOrder.Depth(feet) + DrawOrder.Body;
            slot.Shadow.enabled = true;
            slot.Shadow.sprite = _art.Shadow;
            slot.Shadow.transform.localPosition = new Vector3(x, feet, 0f);
            slot.Shadow.transform.localScale = Vector3.one * (yarn.Radius * 2f / SpriteKit.Width(_art.Shadow));
            for (int i = 0; i < slot.Path.Length; i++)
            {
                slot.Path[i].enabled = true;
                Mark(slot.Path[i], x, y - yarn.Radius - PathStart - _fx.PathGap * i, 0f, -1f, i);
            }
        }

        private void Pulse(SpriteRenderer warning)
        {
            warning.transform.localScale = Vector3.one * (_fx.WarningSize * (1f + 0.15f * Mathf.Sin(_time * _fx.WarningPulseSpeed)));
        }

        // 가는 쪽으로 흐르듯 차례로 밝아진다
        private void Mark(SpriteRenderer mark, float x, float y, float dirX, float dirY, int index)
        {
            float flow = Mathf.Repeat(_time * _fx.PathFlow - index, PathMarks) / PathMarks;
            mark.transform.localPosition = new Vector3(x, y - FeetDrop, 0f);
            mark.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-dirX, dirY) * Mathf.Rad2Deg);
            mark.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.5f, flow));
        }

        private float Fade(SpriteRenderer renderer, float alpha, bool isCovering, float deltaTime)
        {
            alpha = Mathf.MoveTowards(alpha, isCovering ? _fx.CoverAlpha : 1f, _fx.FadePerSecond * deltaTime);
            renderer.color = new Color(1f, 1f, 1f, alpha);
            return alpha;
        }

        // 밑변의 가운데가 (x, y) 인 자리 안에 누군가의 얼굴이 있는가
        private static bool Covers(CatView[] cats, float x, float y, float halfWidth, float height)
        {
            foreach (CatView cat in cats)
            {
                if (!cat.gameObject.activeSelf) continue;
                Vector2 face = cat.FacePoint();
                if (Mathf.Abs(face.x - x) < halfWidth && face.y > y && face.y < y + height) return true;
            }

            return false;
        }

        /// <summary>바람 하나의 그림들.</summary>
        private sealed class WindArt
        {
            public Transform Fan { get; set; }
            public SpriteRenderer Cloth { get; set; }
            public LineRenderer RopeLeft { get; set; }
            public LineRenderer RopeRight { get; set; }
            public SpriteRenderer Warning { get; set; }
            public SpriteRenderer[] Streaks { get; } = new SpriteRenderer[HazardsView.Streaks];
            public float Angle { get; set; }
            public float Alpha { get; set; } = 1f;
            public int Strength { get; set; }
        }

        /// <summary>지나다니는 장치 하나의 그림들.</summary>
        private sealed class MoverArt
        {
            public MoverArt(Transform parent, int index, MapAsset map, MatchArtAsset art)
            {
                Transform root = new GameObject("Hazard" + index).transform;
                root.SetParent(parent, false);
                Shadow = SpriteKit.Place(root, "Shadow", art.Shadow, art.SpriteMaterial, Vector2.zero, DrawOrder.Shadow);
                Body = SpriteKit.Place(root, "Body", art.YarnBall, art.SpriteMaterial, Vector2.zero, 0);
                Twin = SpriteKit.Place(root, "Twin", map.Boot, art.SpriteMaterial, Vector2.zero, 0);
                Bell = SpriteKit.Place(root, "Bell", map.Bell, art.SpriteMaterial, Vector2.zero, 0);
                Warning = SpriteKit.Place(root, "Warning", art.Warning, art.SpriteMaterial, Vector2.zero, DrawOrder.Star);
                for (int i = 0; i < Path.Length; i++)
                {
                    Path[i] = SpriteKit.Place(root, "Path" + i, art.DangerDash, art.SpriteMaterial, Vector2.zero, DrawOrder.Flat);
                }

                Hide();
            }

            public SpriteRenderer Shadow { get; }
            public SpriteRenderer Body { get; }
            public SpriteRenderer Twin { get; }
            public SpriteRenderer Bell { get; }
            public SpriteRenderer Warning { get; }
            public SpriteRenderer[] Path { get; } = new SpriteRenderer[PathMarks];
            public float Angle { get; set; }
            public float Alpha { get; set; }
            public bool IsLive { get; set; }

            public void Hide()
            {
                IsLive = false;
                Alpha = 1f;
                Shadow.enabled = false;
                Body.enabled = false;
                Twin.enabled = false;
                Bell.enabled = false;
                Warning.enabled = false;
                foreach (SpriteRenderer mark in Path) mark.enabled = false;
            }
        }
    }
}
