using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>잠깐 났다 사라지는 것 (허브 §12): 먼지, 톡의 발자국, 반짝, 고리, 날리는 깃털, 물방울과 물결, 튀는 모래, 캣닢 잎, 치는 순간의 별, 나비와 까미가 민 자국. 정해 둔 수를 돌려 쓴다. 흩어지는 자리는 차례로 정해져 있어 무작위가 없다.</summary>
    internal sealed class EffectView
    {
        private const int Count = 56;
        private const float StepGap = 0.55f;
        private const float DustTime = 0.32f;
        private const float DustScale = 0.75f;
        private const float StepDustScale = 0.45f;
        private const float PrintTime = 1.1f;
        private const float RingTime = 0.45f;
        private const float RingFrom = 0.4f;
        private const float RingTo = 1.6f;
        private const float SparkleTime = 0.45f;
        private const float FeatherTime = 1.3f;
        private const float FeatherFall = 2.2f;
        private const float FeatherSpeed = 2.6f;
        private const float FeatherSpin = 200f;
        private const int FeatherCount = 9;
        private const int HitSparkles = 5;
        private const float HitSparkleSpeed = 2.6f;
        private const float WallDustScale = 0.5f;
        private const float RippleTime = 0.36f;
        private const float SplashTime = 0.21f;
        private const int DropCount = 7;
        private const float DropTime = 0.5f;
        private const float DropRise = 3.4f;
        private const float DropSpread = 1.3f;
        private const float DropFall = 11f;
        private const int GrainCount = 5;
        private const float GrainTime = 0.35f;
        private const float GrainRise = 2f;
        private const float DigGap = 0.09f;
        private const int LeafCount = 6;
        private const float LeafTime = 0.6f;
        private const float ThrownShrink = 0.6f;
        private const float ImpactTime = 0.1f;
        private const float ImpactGrow = 1.2f;
        private const float PushRingTime = 0.3f;
        private const float PushRingGrow = 1.3f;
        private const float PushPrintTime = 0.5f;
        private const float PushPrintAhead = 0.5f;
        private const float PushPrintSpeed = 1.4f;

        // 앞발이 닿는 둘레의 그림은 반지름이 이만하다
        private const float PushRingRadius = 0.5f;

        // 발자국은 가는 길의 왼쪽과 오른쪽에 번갈아 찍힌다
        private const float PrintSide = 0.13f;

        // 이웃한 조각이 서로 다른 쪽으로 가게 하는 각 (황금각)
        private const float GoldenDegrees = 137.5f;

        private readonly HolePlay _play;
        private readonly PlayArtAsset _art;
        private readonly GimmickArtAsset _gimmicks;
        private readonly HeroLookAsset _look;
        private readonly SpriteRenderer[] _renderers;
        private readonly Bit[] _bits = new Bit[Count];
        private int _next;
        private float _sinceStep;
        private float _sinceDig;
        private int _thrown;
        private int _steps;
        private Vector2 _lastFeet;

        public EffectView(PlayArtAsset art, GimmickArtAsset gimmicks, HeroLookAsset look, Transform parent, HolePlay play)
        {
            _play = play;
            _art = art;
            _gimmicks = gimmicks;
            _look = look;
            var pen = new SpritePen(parent, art.SpriteMaterial, "Effects");
            _renderers = pen.AddMany("Bit", null, ViewOrder.Effect, Count);
        }

        public void Hear(in GolfMoment moment, Vector2 feet)
        {
            switch (moment.Kind)
            {
                case MomentKind.Tapped:
                    AddDust(moment.Place - moment.Direction * 0.3f, DustScale * (0.7f + 0.5f * moment.Power));
                    AddPrint(moment.Place - moment.Direction * 0.5f, moment.Direction, _look.PawPrint);
                    break;
                case MomentKind.Leaped:
                    AddDust(feet, DustScale);
                    break;
                case MomentKind.BallHit:
                case MomentKind.BellyHit:
                    Add(new Bit { Place = moment.Place, FromScale = 1f, ToScale = ImpactGrow, Life = ImpactTime }, _art.Impact, ViewOrder.Ring);
                    AddRing(moment.Place, 0.8f, ViewOrder.Effect);
                    AddSparkles(moment.Place, moment.Direction);
                    break;
                case MomentKind.BallCaught:
                    AddDust(moment.Place, DustScale);
                    break;
                case MomentKind.WallBounced:
                case MomentKind.BooksBounced:
                    AddDust(moment.Place, WallDustScale);
                    break;
                case MomentKind.Dunked:
                case MomentKind.Holed:
                    AddRing(moment.Place, 1f, ViewOrder.CatShadow);
                    if (_play.Session.Strokes == 1) AddFeathers(moment.Place);
                    break;
                case MomentKind.Splashed:
                    AddSplash(moment.Place);
                    break;
                case MomentKind.SandEntered:
                    AddFrames(moment.Place, _gimmicks.SandBursts, SplashTime, ViewOrder.Effect);
                    for (int i = 0; i < GrainCount; i++) AddGrain(moment.Place);
                    break;
                case MomentKind.NabiBatted:
                    AddPush(_play.Field.Hole.Nabis, moment);
                    break;
                case MomentKind.KkamiPushed:
                    AddPush(_play.Field.Hole.Kkamis, moment);
                    break;
                case MomentKind.BoxEntered:
                case MomentKind.BoxLeft:
                    AddDust(moment.Place, DustScale);
                    break;
                case MomentKind.CatnipStepped:
                    for (int i = 0; i < LeafCount; i++) AddLeaf(moment.Place, GrainRise);
                    AddSparkles(moment.Place + Vector2.up, Vector2.up);
                    break;
                case MomentKind.SunNapped:
                    AddDust(moment.Place, DustScale);
                    break;
                case MomentKind.Restarted:
                    Clear();
                    break;
            }
        }

        /// <summary>feet 는 고양이의 발. isDigging 이면 모래를 파고, hasCatnip 이면 달리는 자국이 초록 발바닥이다.</summary>
        public void Draw(Vector2 feet, bool isDigging, bool hasCatnip, float seconds)
        {
            StepDust(feet, hasCatnip);
            Dig(feet, isDigging, seconds);
            for (int i = 0; i < Count; i++)
            {
                if (_bits[i].Left <= 0f) continue;
                Move(ref _bits[i], _renderers[i], seconds);
            }
        }

        // 쫓는 발밑의 먼지
        private void StepDust(Vector2 feet, bool hasCatnip)
        {
            Vector2 moved = feet - _lastFeet;
            _sinceStep += moved.magnitude;
            _lastFeet = feet;
            if (!_play.Session.IsRolling)
            {
                _sinceStep = 0f;
                return;
            }

            if (_sinceStep < StepGap) return;
            _sinceStep = 0f;
            if (hasCatnip) AddCatnipStep(feet, moved.normalized);
            else AddDust(feet, StepDustScale);
        }

        private void Dig(Vector2 feet, bool isDigging, float seconds)
        {
            _sinceDig = isDigging ? _sinceDig + seconds : 0f;
            if (_sinceDig < DigGap) return;
            _sinceDig = 0f;
            AddGrain(feet);
        }

        private void Move(ref Bit bit, SpriteRenderer renderer, float seconds)
        {
            bit.Left -= seconds;
            if (bit.Left <= 0f)
            {
                SpritePen.Show(renderer, false);
                return;
            }

            float part = 1f - bit.Left / bit.Life;
            bit.Velocity += Vector2.down * (bit.Fall * seconds);
            bit.Place += bit.Velocity * seconds;
            bit.Degrees += bit.Spin * seconds;
            Transform target = renderer.transform;
            SpritePen.Put(target, bit.Place, Mathf.Lerp(bit.FromScale, bit.ToScale, 1f - (1f - part) * (1f - part)));
            target.localRotation = Quaternion.Euler(0f, 0f, bit.Degrees);
            if (bit.Frames != null) renderer.sprite = bit.Frames[Mathf.Min((int)(part * bit.Frames.Count), bit.Frames.Count - 1)];
            SpritePen.Fade(renderer, Mathf.Clamp01(2f * (1f - part)));
        }

        private void AddDust(Vector2 place, float scale)
        {
            Add(new Bit { Place = place, FromScale = scale * 0.7f, ToScale = scale, Life = DustTime, Frames = _art.Dust }, _art.Dust[0], ViewOrder.CatShadow);
        }

        // 제자리에서 차례로 넘어가는 그림
        private void AddFrames(Vector2 place, IReadOnlyList<Sprite> frames, float life, int order)
        {
            Add(new Bit { Place = place, FromScale = 1f, ToScale = 1f, Life = life, Frames = frames }, frames[0], order);
        }

        private void AddPrint(Vector2 place, Vector2 toward, Sprite print)
        {
            float degrees = Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg - 90f;
            Add(new Bit { Place = place, FromScale = 1f, ToScale = 1f, Life = PrintTime, Degrees = degrees }, print, ViewOrder.Foot);
        }

        // 캣닢을 밟은 고양이는 초록 발자국을 남기고 잎을 흘린다
        private void AddCatnipStep(Vector2 feet, Vector2 toward)
        {
            float side = _steps++ % 2 == 0 ? PrintSide : -PrintSide;
            AddPrint(feet + new Vector2(-toward.y, toward.x) * side, toward, _gimmicks.CatnipPrint);
            AddLeaf(feet, 0f);
        }

        private void AddRing(Vector2 place, float scale, int order)
        {
            Add(new Bit { Place = place, FromScale = RingFrom * scale, ToScale = RingTo * scale, Life = RingTime }, _art.Ring, order);
        }

        // 친 고양이의 둘레가 번쩍이고, 보낸 쪽으로 발자국 하나가 미끄러진다
        private void AddPush(PusherData[] cats, in GolfMoment moment)
        {
            PusherData hitter = default;
            Vector2 middle = moment.Place;
            float least = float.MaxValue;
            foreach (PusherData cat in cats)
            {
                var place = new Vector2((float)cat.X, (float)cat.Y);
                float distance = (place - moment.Place).sqrMagnitude;
                if (distance >= least) continue;
                least = distance;
                hitter = cat;
                middle = place;
            }

            float scale = (float)hitter.Radius / PushRingRadius;
            Vector2 toward = moment.Direction;
            Add(new Bit { Place = middle, FromScale = scale, ToScale = scale * PushRingGrow, Life = PushRingTime }, _gimmicks.PushRing, ViewOrder.Mark);
            float degrees = Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg - 90f;
            Add(
                new Bit { Place = moment.Place + toward * PushPrintAhead, Velocity = toward * PushPrintSpeed, FromScale = 1f, ToScale = 1f, Life = PushPrintTime, Degrees = degrees },
                _gimmicks.PushPrint,
                ViewOrder.Mark);
        }

        // 맞은 쪽으로 부채꼴로 튄다
        private void AddSparkles(Vector2 place, Vector2 toward)
        {
            const float Spread = 32f;
            for (int i = 0; i < HitSparkles; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, (i - HitSparkles / 2) * Spread) * toward;
                float speed = HitSparkleSpeed * (i % 2 == 0 ? 1f : 0.7f);
                Add(new Bit { Place = place + way * 0.35f, Velocity = way * speed, FromScale = 0.5f, ToScale = 0.15f, Life = SparkleTime, Spin = FeatherSpin }, _art.Sparkle, ViewOrder.Effect);
            }
        }

        private void AddFeathers(Vector2 place)
        {
            for (int i = 0; i < FeatherCount; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, i * GoldenDegrees) * Vector2.up;
                var velocity = new Vector2(way.x * FeatherSpeed, Mathf.Abs(way.y) * FeatherSpeed + 1f);
                Add(
                    new Bit
                    {
                        Place = place + way * 0.2f,
                        Velocity = velocity,
                        Fall = FeatherFall,
                        FromScale = 0.6f,
                        ToScale = 0.85f,
                        Life = FeatherTime,
                        Degrees = i * GoldenDegrees,
                        Spin = i % 2 == 0 ? FeatherSpin : -FeatherSpin,
                    },
                    _art.Feather,
                    ViewOrder.CatShadow);
            }
        }

        // 물기둥과 물방울이 튀고 물결이 번진다
        private void AddSplash(Vector2 place)
        {
            AddFrames(place, _gimmicks.Ripples, RippleTime, ViewOrder.ZoneMark);
            AddFrames(place, _gimmicks.Splashes, SplashTime, ViewOrder.Effect);
            for (int i = 0; i < DropCount; i++)
            {
                float side = Mathf.Lerp(-DropSpread, DropSpread, i / (DropCount - 1f));
                Throw(place, new Vector2(side, DropRise * (i % 2 == 0 ? 1f : 0.7f)), DropFall, DropTime, _gimmicks.WaterDrop);
            }
        }

        private void AddGrain(Vector2 place)
        {
            Vector2 way = Quaternion.Euler(0f, 0f, _thrown++ * GoldenDegrees) * Vector2.up;
            Throw(place, new Vector2(way.x * GrainRise * 0.6f, GrainRise * (0.6f + 0.4f * Mathf.Abs(way.y))), DropFall, GrainTime, _gimmicks.SandGrain);
        }

        private void AddLeaf(Vector2 place, float speed)
        {
            Vector2 way = Quaternion.Euler(0f, 0f, _thrown++ * GoldenDegrees) * Vector2.up;
            Throw(place + way * 0.15f, way * speed, 0f, LeafTime, _gimmicks.CatnipLeaf);
        }

        private void Throw(Vector2 place, Vector2 velocity, float fall, float life, Sprite picture)
        {
            Add(new Bit { Place = place, Velocity = velocity, Fall = fall, FromScale = 1f, ToScale = ThrownShrink, Life = life }, picture, ViewOrder.Effect);
        }

        private void Add(Bit bit, Sprite sprite, int order)
        {
            bit.Left = bit.Life;
            _bits[_next] = bit;
            SpriteRenderer renderer = _renderers[_next];
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = Color.white;
            SpritePen.Put(renderer.transform, bit.Place, bit.FromScale);
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, bit.Degrees);
            SpritePen.Show(renderer, true);
            _next = (_next + 1) % Count;
        }

        private void Clear()
        {
            for (int i = 0; i < Count; i++)
            {
                _bits[i].Left = 0f;
                SpritePen.Show(_renderers[i], false);
            }
        }

        // 조각 하나
        private struct Bit
        {
            public Vector2 Place;
            public Vector2 Velocity;
            public float Fall;
            public float Degrees;
            public float Spin;
            public float FromScale;
            public float ToScale;
            public float Life;
            public float Left;

            /// <summary>사는 동안 차례로 보이는 그림. 한 장이면 null 이다.</summary>
            public IReadOnlyList<Sprite> Frames;
        }
    }
}
