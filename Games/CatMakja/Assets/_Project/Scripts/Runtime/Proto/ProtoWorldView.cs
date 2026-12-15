using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;

namespace CatGames.CatMakja.Proto
{
    /// <summary>
    /// 임시 판의 그림 (S1): 세계 상태를 도형으로만 그린다. 세계를 읽기만 하고 고치지 않는다. 충돌 모양 그대로라 ProtoMatch 씬에 남겨 둔다.
    /// 우리 편은 푸른 이어진 고리, 상대는 주황 끊긴 고리, 깃발 고양이는 노란 세모 깃발, 내 고양이는 흰 화살이다.
    /// </summary>
    public sealed class ProtoWorldView : MatchView
    {
        private const int StarCount = 8;
        private const int GritPips = 3;
        private const float SideWall = 2.2f;
        private const float LineThickness = 0.18f;
        private const float RingScale = 1.3f;
        private const float NubScale = 0.28f;
        private const float NubReach = 0.6f;
        private const float FlagHeight = 1.25f;
        private const float FlagSize = 0.5f;
        private const float ArrowHeight = 1.05f;
        private const float ArrowAboveFlag = 0.75f;
        private const float ArrowSize = 0.45f;
        private const float ArrowBob = 0.12f;
        private const float ArrowBobSpeed = 6f;
        private const float PipHeight = 0.8f;
        private const float PipSize = 0.22f;
        private const float PipGap = 0.3f;
        private const float ChargeSwell = 0.35f;
        private const float ChargeShake = 0.06f;
        private const float ChargeShakeSpeed = 45f;
        private const float WindupSquash = 0.86f;
        private const float LungeStretch = 1.15f;
        private const float AirScale = 1.12f;
        private const float CarriedScale = 1.4f;
        private const float ArmorScale = 1.9f;
        private const float SpinDegreesPerUnit = 220f;
        private const float BlinkSpeed = 18f;
        private const float FadedAlpha = 0.45f;
        private const float RecoverDim = 0.6f;
        private const float StarLife = 0.22f;
        private const float StarGrow = 1.2f;
        private const float StarShove = 1.5f;
        private const float StarCharge = 2.4f;
        private const float StarWall = 0.9f;
        private const float StarBig = 3f;
        private const float BoxTiltDegrees = 9f;
        private const float PostMarkerScale = 0.7f;
        private const int OrderGround = -20;
        private const int OrderLine = -15;
        private const int OrderWall = -10;
        private const int OrderMarker = -5;
        private const int OrderAura = -1;
        private const int OrderBody = 0;
        private const int OrderRing = 1;
        private const int OrderNub = 2;
        private const int OrderBadge = 5;
        private const int OrderStar = 10;

        private readonly Color _ground = new Color(0.16f, 0.17f, 0.22f);
        private readonly Color _outside = new Color(0.09f, 0.09f, 0.12f);
        private readonly Color _wall = new Color(0.42f, 0.44f, 0.52f);
        private readonly Color _box = new Color(0.72f, 0.5f, 0.28f);
        private readonly Color _start = new Color(1f, 1f, 1f, 0.25f);
        private readonly Color _finish = new Color(0.45f, 0.95f, 0.5f, 0.9f);
        private readonly Color _recordLine = new Color(1f, 0.85f, 0.2f, 0.9f);
        private readonly Color _mine = new Color(0.3f, 0.7f, 1f);
        private readonly Color _player = new Color(0.55f, 0.9f, 1f);
        private readonly Color _enemy = new Color(1f, 0.5f, 0.3f);
        private readonly Color _flag = new Color(1f, 0.9f, 0.2f);
        private readonly Color _armor = new Color(1f, 0.85f, 0.25f, 0.85f);
        private readonly Color _pipOff = new Color(1f, 1f, 1f, 0.25f);
        private readonly Color _pipOn = new Color(1f, 0.65f, 0.15f);
        private readonly Color _ready = Color.white;
        private readonly Color _notReady = new Color(0.25f, 0.25f, 0.3f);
        private readonly Color _clash = new Color(0.6f, 1f, 1f);

        private readonly CatRig[] _cats = new CatRig[World.MaxCats];
        private readonly SpriteRenderer[] _pips = new SpriteRenderer[GritPips];
        private readonly SpriteRenderer[] _stars = new SpriteRenderer[StarCount];
        private readonly float[] _starAge = new float[StarCount];
        private readonly float[] _starSize = new float[StarCount];
        private SpriteRenderer[] _segments;
        private Transform _pipRoot;
        private SpriteRenderer _armorAura;
        private SpriteRenderer _record;
        private SpriteRenderer _post;
        private ProtoShapes _shapes;
        private int _nextStar;
        private float _time;

        private void OnDestroy()
        {
            _shapes?.Dispose();
        }

        /// <summary>코스와 고양이 넷의 도형을 만든다. 씬에 한 번만 부른다. 누가 나오는지는 쓰지 않는다 (색으로만 가른다).</summary>
        public override void Build(MatchDirector director, MatchCast cast)
        {
            World world = director.World;
            var shapes = new ProtoShapes();
            _shapes = shapes;
            CourseData course = world.Course;
            float width = course.Width;
            float length = course.Length;
            Tile("Outside", _outside, 0f, length * 0.5f, width + SideWall * 2f, length + SideWall * 4f, OrderGround - 1);
            Tile("Ground", _ground, 0f, length * 0.5f, width, length, OrderGround);
            Tile("Start", _start, 0f, world.Tuning.RunnerStartY, width, LineThickness, OrderLine);
            Tile("Finish", _finish, 0f, length, width, LineThickness * 2f, OrderLine);
            _record = Tile("RecordLine", _recordLine, 0f, 0f, width, LineThickness, OrderLine);

            _segments = new SpriteRenderer[world.SegmentCount];
            for (int i = 0; i < _segments.Length; i++)
            {
                world.GetSegment(i, out float x0, out float x1, out float y0, out float y1, out int box, out bool _);
                _segments[i] = Tile("Wall", box >= 0 ? _box : _wall, (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, x1 - x0, y1 - y0, OrderWall);
            }

            _post = Shape("PartnerPost", shapes.Ring, transform, OrderMarker);
            _post.transform.localScale = Vector3.one * PostMarkerScale;

            float diameter = world.Tuning.CatRadius * 2f;
            for (int i = 0; i < _cats.Length; i++)
            {
                var root = new GameObject("Cat" + i).transform;
                root.SetParent(transform, false);
                var rig = new CatRig { Root = root };
                rig.Spin = new GameObject("Spin").transform;
                rig.Spin.SetParent(root, false);
                rig.Body = Shape("Body", shapes.Disc, rig.Spin, OrderBody);
                rig.Body.transform.localScale = Vector3.one * diameter;
                rig.Ring = Shape("Ring", shapes.Ring, rig.Spin, OrderRing);
                rig.Ring.transform.localScale = Vector3.one * diameter * RingScale;
                rig.Nub = Shape("Nub", shapes.Disc, rig.Spin, OrderNub);
                rig.Nub.transform.localScale = Vector3.one * diameter * NubScale;
                rig.Flag = Shape("Flag", shapes.Triangle, root, OrderBadge);
                rig.Flag.transform.localPosition = new Vector3(0f, FlagHeight, 0f);
                rig.Flag.transform.localScale = Vector3.one * FlagSize;
                rig.Flag.color = _flag;
                rig.Arrow = Shape("Arrow", shapes.Triangle, root, OrderBadge);
                rig.Arrow.transform.localScale = Vector3.one * ArrowSize;
                _cats[i] = rig;
            }

            _armorAura = Shape("Armor", shapes.Star, transform, OrderAura);
            _armorAura.color = _armor;
            _pipRoot = new GameObject("Grit").transform;
            _pipRoot.SetParent(transform, false);
            for (int i = 0; i < GritPips; i++)
            {
                _pips[i] = Shape("Pip", shapes.Square, _pipRoot, OrderBadge);
                _pips[i].transform.localPosition = new Vector3((i - (GritPips - 1) * 0.5f) * PipGap, 0f, 0f);
                _pips[i].transform.localScale = Vector3.one * PipSize;
            }

            for (int i = 0; i < StarCount; i++)
            {
                _stars[i] = Shape("Star", shapes.Star, transform, OrderStar);
                _stars[i].enabled = false;
                _starAge[i] = StarLife;
            }
        }

        public override void BeginTurn(MatchDirector director)
        {
        }

        /// <summary>맞은 자리에 별을 띄운다.</summary>
        public override void OnSimEvent(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Hit:
                    Burst(e.X, e.Y, (e.Flags & SimEvent.FlagCharged) != 0 ? StarCharge : StarShove, Color.white);
                    break;
                case SimEventType.Clash:
                    Burst(e.X, e.Y, StarShove, _clash);
                    break;
                case SimEventType.ArmorBounce:
                    Burst(e.X, e.Y, StarCharge, _armor);
                    break;
                case SimEventType.WallBounce:
                case SimEventType.Bowl:
                    Burst(e.X, e.Y, StarWall, _wall);
                    break;
                case SimEventType.BoxCollapse:
                    Burst(e.X, e.Y, StarCharge, _box);
                    break;
                case SimEventType.Finish:
                    Burst(e.X, e.Y, StarBig, _finish);
                    break;
            }
        }

        /// <summary>한 프레임. deltaTime 은 실시간이다 (히트스톱 중에도 별은 자란다).</summary>
        public override void Render(MatchDirector director, float deltaTime)
        {
            _time += deltaTime;
            World world = director.World;
            SimTuning tuning = world.Tuning;
            bool frozen = director.HitStopActive;

            for (int i = 0; i < _segments.Length; i++)
            {
                world.GetSegment(i, out float _, out float _, out float _, out float _, out int box, out bool active);
                _segments[i].enabled = active;
                if (box >= 0)
                {
                    _segments[i].transform.localRotation = Quaternion.Euler(0f, 0f, world.BoxHits(box) > 0 ? BoxTiltDegrees : 0f);
                }
            }

            bool recordLine = director.Half == 1 && !director.FirstRecord.Finished && director.Stage != MatchStage.Result;
            _record.enabled = recordLine;
            if (recordLine)
            {
                _record.transform.localPosition = new Vector3(0f, director.FirstRecord.Progress * world.Course.Length, 0f);
            }

            int playerCat = director.PlayerCat;
            for (int i = 0; i < _cats.Length; i++)
            {
                CatRig rig = _cats[i];
                bool present = i < world.CatCount;
                if (rig.Root.gameObject.activeSelf != present) rig.Root.gameObject.SetActive(present);
                if (!present) continue;
                DrawCat(rig, world.GetCat(i), director.DrawX(i), director.DrawY(i), i == playerCat, world, tuning, deltaTime, frozen);
            }

            float runnerX = director.DrawX(World.RunnerIndex);
            float runnerY = director.DrawY(World.RunnerIndex);
            _pipRoot.localPosition = new Vector3(runnerX, runnerY + PipHeight, 0f);
            for (int i = 0; i < GritPips; i++)
            {
                _pips[i].color = i < world.Grit ? _pipOn : _pipOff;
            }

            _armorAura.enabled = world.ArmorActive;
            if (world.ArmorActive)
            {
                _armorAura.transform.localPosition = new Vector3(runnerX, runnerY, 0f);
                _armorAura.transform.localScale = Vector3.one * (tuning.CatRadius * 2f * ArmorScale);
                _armorAura.transform.localRotation = Quaternion.Euler(0f, 0f, _time * SpinDegreesPerUnit);
            }

            bool post = director.PartnerCat >= 0;
            _post.enabled = post;
            if (post)
            {
                _post.transform.localPosition = new Vector3(director.PartnerPostX, director.PartnerPostY, 0f);
                Color c = _mine;
                c.a = FadedAlpha;
                _post.color = c;
            }

            for (int i = 0; i < StarCount; i++)
            {
                if (!_stars[i].enabled) continue;
                _starAge[i] += deltaTime;
                float k = _starAge[i] / StarLife;
                if (k >= 1f)
                {
                    _stars[i].enabled = false;
                    continue;
                }

                _stars[i].transform.localScale = Vector3.one * (_starSize[i] * (1f + (StarGrow - 1f) * k));
                Color c = _stars[i].color;
                c.a = 1f - k;
                _stars[i].color = c;
            }
        }

        private void DrawCat(CatRig rig, CatBody cat, float x, float y, bool isPlayer, World world, SimTuning tuning, float deltaTime, bool frozen)
        {
            bool mine = cat.Team == MatchDirector.PlayerTeam;
            Color color = isPlayer ? _player : (mine ? _mine : _enemy);
            float scale = Mathf.Sqrt(cat.Spec.Weight);
            float alpha = 1f;
            float ox = 0f;
            float oy = 0f;
            bool tumbling = cat.State == CatState.Air || cat.State == CatState.Roll;

            switch (cat.State)
            {
                case CatState.Windup:
                    scale *= WindupSquash;
                    break;
                case CatState.Charge:
                    float k = Mathf.Clamp01(cat.HoldTime / tuning.ChargeMaxHold);
                    scale *= 1f + ChargeSwell * k;
                    ox = Mathf.Sin(_time * ChargeShakeSpeed) * ChargeShake * k;
                    oy = Mathf.Cos(_time * ChargeShakeSpeed * 1.3f) * ChargeShake * k;
                    break;
                case CatState.Lunge:
                    scale *= LungeStretch;
                    break;
                case CatState.Recover:
                    color *= RecoverDim;
                    color.a = 1f;
                    break;
                case CatState.Air:
                    scale *= AirScale;
                    break;
                case CatState.GetUp:
                    alpha = Blink();
                    break;
                case CatState.Carried:
                    scale *= CarriedScale;
                    alpha = FadedAlpha;
                    break;
            }

            if (cat.IsRunner && world.Phase == TurnPhase.Prep) alpha = FadedAlpha;
            if (cat.Immune > 0f && cat.State == CatState.Free) alpha = Blink();

            if (tumbling && !frozen)
            {
                float speed = Mathf.Sqrt(cat.Vx * cat.Vx + cat.Vy * cat.Vy);
                rig.Angle += speed * SpinDegreesPerUnit * deltaTime * (cat.Vx >= 0f ? -1f : 1f);
            }
            else if (!tumbling)
            {
                rig.Angle = 0f;
            }

            rig.Root.localPosition = new Vector3(x + ox, y + oy, 0f);
            rig.Spin.localScale = Vector3.one * scale;
            rig.Spin.localRotation = Quaternion.Euler(0f, 0f, rig.Angle);

            color.a = alpha;
            rig.Body.color = color;
            rig.Ring.sprite = mine ? _shapes.Ring : _shapes.DashedRing;
            Color ring = mine ? Color.white : _enemy;
            ring.a = alpha;
            rig.Ring.color = ring;

            // 코: 보는 쪽. 밝으면 밀칠 수 있고 어두우면 쿨다운이다. 구를 때는 몸과 함께 돈다.
            float reach = tuning.CatRadius * NubReach;
            rig.Nub.transform.localPosition = new Vector3(cat.FaceX * reach, cat.FaceY * reach, 0f);
            rig.Nub.color = cat.Cooldown <= 0f ? _ready : _notReady;

            rig.Flag.enabled = cat.IsRunner;
            rig.Arrow.enabled = isPlayer;
            if (isPlayer)
            {
                float bob = Mathf.Sin(_time * ArrowBobSpeed) * ArrowBob;
                float height = cat.IsRunner ? FlagHeight + ArrowAboveFlag : ArrowHeight;
                rig.Arrow.transform.localPosition = new Vector3(0f, height + bob, 0f);
            }
        }

        private float Blink()
        {
            return Mathf.Sin(_time * BlinkSpeed) > 0f ? 1f : FadedAlpha;
        }

        private void Burst(float x, float y, float size, Color color)
        {
            int i = _nextStar;
            _nextStar = (_nextStar + 1) % StarCount;
            _stars[i].enabled = true;
            _stars[i].color = color;
            _stars[i].transform.localPosition = new Vector3(x, y, 0f);
            _stars[i].transform.localScale = Vector3.one * size;
            _starAge[i] = 0f;
            _starSize[i] = size;
        }

        private SpriteRenderer Tile(string name, Color color, float x, float y, float width, float height, int order)
        {
            SpriteRenderer renderer = Shape(name, _shapes.Square, transform, order);
            renderer.color = color;
            renderer.transform.localPosition = new Vector3(x, y, 0f);
            renderer.transform.localScale = new Vector3(width, height, 1f);
            return renderer;
        }

        private static SpriteRenderer Shape(string name, Sprite sprite, Transform parent, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        // 고양이 하나를 이루는 도형들
        private sealed class CatRig
        {
            public Transform Root { get; set; }
            public Transform Spin { get; set; }
            public SpriteRenderer Body { get; set; }
            public SpriteRenderer Ring { get; set; }
            public SpriteRenderer Nub { get; set; }
            public SpriteRenderer Flag { get; set; }
            public SpriteRenderer Arrow { get; set; }
            public float Angle { get; set; }
        }
    }
}
