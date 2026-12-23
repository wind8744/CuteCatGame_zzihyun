using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.View
{
    /// <summary>잠깐 났다 사라지는 것 (허브 §12): 먼지, 톡의 발자국, 반짝, 고리, 날리는 깃털. 정해 둔 수를 돌려 쓴다. 흩어지는 자리는 차례로 정해져 있어 무작위가 없다.</summary>
    internal sealed class EffectView
    {
        private const int Count = 40;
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

        // 이웃한 조각이 서로 다른 쪽으로 가게 하는 각 (황금각)
        private const float GoldenDegrees = 137.5f;

        private readonly HolePlay _play;
        private readonly PlayArtAsset _art;
        private readonly HeroLookAsset _look;
        private readonly SpriteRenderer[] _renderers;
        private readonly Bit[] _bits = new Bit[Count];
        private int _next;
        private float _sinceStep;
        private Vector2 _lastFeet;

        public EffectView(PlayArtAsset art, HeroLookAsset look, Transform parent, HolePlay play)
        {
            _play = play;
            _art = art;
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
                    AddPrint(moment.Place - moment.Direction * 0.5f, moment.Direction);
                    break;
                case MomentKind.Leaped:
                    AddDust(feet, DustScale);
                    break;
                case MomentKind.BallHit:
                case MomentKind.BellyHit:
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
                case MomentKind.Restarted:
                    Clear();
                    break;
            }
        }

        public void Draw(Vector2 feet, float seconds)
        {
            StepDust(feet);
            for (int i = 0; i < Count; i++)
            {
                if (_bits[i].Left <= 0f) continue;
                Move(ref _bits[i], _renderers[i], seconds);
            }
        }

        // 쫓는 발밑의 먼지
        private void StepDust(Vector2 feet)
        {
            _sinceStep += Vector2.Distance(feet, _lastFeet);
            _lastFeet = feet;
            if (!_play.Session.IsRolling)
            {
                _sinceStep = 0f;
                return;
            }

            if (_sinceStep < StepGap) return;
            _sinceStep = 0f;
            AddDust(feet, StepDustScale);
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
            if (bit.IsDust) renderer.sprite = _art.GetDust(Mathf.Min((int)(part * _art.DustCount), _art.DustCount - 1));
            SpritePen.Fade(renderer, Mathf.Clamp01(2f * (1f - part)));
        }

        private void AddDust(Vector2 place, float scale)
        {
            Add(new Bit { Place = place, FromScale = scale * 0.7f, ToScale = scale, Life = DustTime, IsDust = true }, _art.GetDust(0), ViewOrder.CatShadow);
        }

        private void AddPrint(Vector2 place, Vector2 toward)
        {
            float degrees = Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg - 90f;
            Add(new Bit { Place = place, FromScale = 1f, ToScale = 1f, Life = PrintTime, Degrees = degrees }, _look.PawPrint, ViewOrder.Foot);
        }

        private void AddRing(Vector2 place, float scale, int order)
        {
            Add(new Bit { Place = place, FromScale = RingFrom * scale, ToScale = RingTo * scale, Life = RingTime }, _art.Ring, order);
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
            public bool IsDust;
        }
    }
}
