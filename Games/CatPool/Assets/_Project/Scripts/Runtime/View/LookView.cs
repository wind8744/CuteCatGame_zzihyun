using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 상대의 눈길 (허브 §6.4). 노리는 것은 네 토막의 고리로 두르고, 그 사이를 흐르는 점선으로 잇는다. 내 겨눔선은 하얗고 이어진 선이다.
    /// 셋이 다르게 읽힌다: 공 → 구멍 (바로 넣기), 공 → 상대 앞발이 기다리는 빈자리 (받기), 흰 공 → 공 (그냥 친다). 공보다 뒤에 그려 다른 공을 덮지 않는다.
    /// 창에 비친 고양이의 눈길은 공이 아니라 내 고양이에게 온다: 다음 샷을 알려 주지 않는 까닭이다. 내가 옮겨 앉아 보면 따라온다.
    /// </summary>
    internal sealed class LookView
    {
        private const int Dots = 40;
        private const float DotSize = 0.021f;
        private const float DotStep = 0.045f;
        private const float DotsPerSecond = 1.5f;
        private const float HeadSize = 0.066f;

        // 고리의 바깥 지름은 두르는 것의 지름에 대한 몫이다
        private const float BallRing = 1.75f;
        private const float HoleRing = 1.55f;
        private const float Swell = 0.1f;

        // 받을 공이 설 데: 앞발이 닿는 거리의 몫
        private const float CatchShare = 0.72f;

        private readonly MatchSetup _setup;
        private readonly SpriteRenderer[] _dots;
        private readonly SpriteRenderer _head;
        private readonly SpriteRenderer _ballRing;
        private readonly SpriteRenderer _holeRing;
        private readonly SpriteRenderer _landing;
        private float _clock;

        public LookView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup)
        {
            _setup = setup;
            Color color = PoolPalette.Of(MatchPlay.Rival);
            _dots = pen.AddMany("LookDot", shapes.MarkOf(MatchPlay.Me), ViewOrder.Look, color, Dots);
            _head = pen.Add("LookHead", shapes.Chevron, ViewOrder.Look, color);
            _ballRing = pen.Add("LookBall", shapes.AimRing, ViewOrder.Look, color);
            _holeRing = pen.Add("LookHole", shapes.AimRing, ViewOrder.Look, color);
            _landing = pen.Add("LookLanding", shapes.DashRing, ViewOrder.Look, color);
        }

        /// <summary>받기를 노리면 공이 설 데. 상대의 앞발이 거기로 뻗어 기다린다.</summary>
        public bool TryGetCatch(MatchPlay play, out Vector2 landing)
        {
            landing = default;
            if (!IsShown(play) || !play.TryGetLook(out int ball, out int pocket) || ball == BallSet.None || pocket != play.Match.SeatOf(MatchPlay.Rival)) return false;
            Vector2 hole = HoleAt(pocket);
            Vector2 away = BallAt(play, ball) - hole;
            float far = Mathf.Min(away.magnitude, (float)_setup.ReachOf(MatchPlay.Rival) * CatchShare);
            landing = hole + away.normalized * far;
            return true;
        }

        public void Draw(MatchPlay play, float pulse, float seconds)
        {
            _clock += seconds;
            if (!play.Mind.HasLook)
            {
                DrawStare(play, pulse);
                return;
            }

            int ball = BallSet.None;
            int pocket = BallSet.None;
            bool isShown = IsShown(play) && play.TryGetLook(out ball, out pocket) && ball != BallSet.None;
            bool isCatch = TryGetCatch(play, out Vector2 landing);
            bool isPot = isShown && !isCatch && pocket != BallSet.None;
            SpritePen.Show(_ballRing, isShown);
            SpritePen.Show(_holeRing, isPot);
            SpritePen.Show(_landing, isCatch);
            SpritePen.Show(_head, isShown);
            if (!isShown)
            {
                HideDots();
                return;
            }

            float across = (float)_setup.Tuning.BallRadius * 2f;
            float radius = across * 0.5f;
            Vector2 place = BallAt(play, ball);
            float ring = across * (BallRing + Swell * pulse);
            SpritePen.Put(_ballRing, place, ring);
            if (isPot)
            {
                Connect(place, HoleAt(pocket), ring * 0.5f, RingHole(pocket, pulse));
            }
            else if (isCatch)
            {
                SpritePen.Put(_landing, landing, across);
                Connect(place, landing, ring * 0.5f, radius);
            }
            else
            {
                Connect(BallAt(play, BallSet.Cue), place, radius, ring * 0.5f);
            }
        }

        // 비친 고양이가 나를 본다. 자리를 고를 때와 제 차례를 생각할 때 보인다.
        private void DrawStare(MatchPlay play, float pulse)
        {
            bool isShown = play.Stage == PlayStage.Seat || play.Stage == PlayStage.RivalThink;
            SpritePen.Show(_ballRing, false);
            SpritePen.Show(_landing, false);
            SpritePen.Show(_holeRing, isShown);
            SpritePen.Show(_head, isShown);
            if (!isShown)
            {
                HideDots();
                return;
            }

            int mine = play.SeatOf(MatchPlay.Me);
            int theirs = play.SeatOf(MatchPlay.Rival);
            Connect(HoleAt(theirs), HoleAt(mine), (float)_setup.Table.PocketAt(theirs).Radius, RingHole(mine, pulse));
        }

        // 구멍에 고리를 두르고 그 반지름을 준다
        private float RingHole(int pocket, float pulse)
        {
            float size = (float)_setup.Table.PocketAt(pocket).Radius * 2f * (HoleRing + Swell * pulse);
            SpritePen.Put(_holeRing, HoleAt(pocket), size);
            return size * 0.5f;
        }

        private void HideDots()
        {
            for (int i = 0; i < Dots; i++) SpritePen.Show(_dots[i], false);
        }

        // 점들이 to 쪽으로 흐르고 끝에 꺾쇠가 있다. 앞뒤로 두르는 고리만큼 비운다. 틈이 없으면 꺾쇠만 남는다.
        private void Connect(Vector2 from, Vector2 to, float leave, float stop)
        {
            const float HeadRoom = 0.022f;
            Vector2 way = to - from;
            float length = way.magnitude;
            Vector2 along = length > 0f ? way / length : Vector2.up;
            float end = length - stop - HeadRoom;
            SpritePen.Show(_head, end > 0f);
            SpritePen.Put(_head, from + along * end, HeadSize);
            SpritePen.Turn(_head, along);
            float first = leave + DotStep * Mathf.Repeat(_clock * DotsPerSecond, 1f);
            for (int i = 0; i < Dots; i++)
            {
                float at = first + DotStep * i;
                bool isDot = at < end - HeadRoom;
                SpritePen.Show(_dots[i], isDot);
                if (isDot) SpritePen.Put(_dots[i], from + along * at, DotSize);
            }
        }

        // 겨눈 선이 나오면 눈길은 물러난다: 그때는 이어진 선이 말한다
        private static bool IsShown(MatchPlay play) => play.Stage != PlayStage.RivalAim;

        private Vector2 HoleAt(int pocket)
        {
            ref readonly Pocket hole = ref _setup.Table.PocketAt(pocket);
            return new Vector2((float)hole.X, (float)hole.Y);
        }

        private static Vector2 BallAt(MatchPlay play, int ball)
        {
            BallSet balls = play.Match.Balls;
            return new Vector2((float)balls.X(ball), (float)balls.Y(ball));
        }
    }
}
