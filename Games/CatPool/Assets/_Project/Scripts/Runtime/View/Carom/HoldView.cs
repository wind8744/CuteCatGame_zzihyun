using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 사구의 차례 (M2 §5.6): 기다리는 고양이가 잡은 (자리를 미리 볼 때는 잡을) 공의 고리, 먼저 맞힐 공의 1 과 다음 공의 2, 점수가 될 수 없는 선과 샷의 가위표.
    /// 찜이 없으면 숫자도 없다. 자리를 고르는 동안과 상대가 겨누는 동안에는 상대가 정말 맞힐 차례의 숫자다.
    /// </summary>
    internal sealed class HoldView
    {
        private const int Digits = 2;
        private const float DigitSize = 0.088f;
        private const float DigitAside = 0.056f;
        private const float DigitUp = 0.05f;
        private const float RingShare = 1.45f;
        private const float CrossSize = 0.1f;
        private const float PopSeconds = 0.3f;
        private const float PopMore = 0.7f;
        private const float CrossSeconds = 1.1f;

        private readonly SpriteRenderer _ring;
        private readonly SpriteRenderer _cross;
        private readonly SpriteRenderer _missed;
        private readonly SpriteRenderer[] _digits = new SpriteRenderer[Digits];
        private readonly int[] _balls = { CaromBalls.None, CaromBalls.None };
        private readonly float[] _pops = { 1f, 1f };
        private readonly CaromSetup _setup;
        private readonly bool _isCalm;
        private float _missTime;

        public HoldView(SpritePen pen, PoolShapesAsset shapes, CaromArtAsset art, CaromSetup setup, bool isCalm)
        {
            _setup = setup;
            _isCalm = isCalm;
            _ring = pen.Add("HoldRing", shapes.RingInk, ViewOrder.DropRing, Color.white);
            _cross = pen.Add("HoldCross", shapes.Cross, ViewOrder.Bar, PoolPalette.Chalk);
            _missed = pen.Add("MissCross", shapes.Cross, ViewOrder.Loss, PoolPalette.Chalk);
            for (int i = 0; i < Digits; i++) _digits[i] = pen.Add("Digit" + (i + 1), art.Digit(i), ViewOrder.Digit, Color.white);
        }

        /// <summary>지금 숫자 1 과 2 가 붙은 공. 없으면 None 이다.</summary>
        public int NumberedAs(int index) => _digits[index].gameObject.activeSelf && _pops[index] >= 1f ? _balls[index] : CaromBalls.None;

        /// <summary>선 위에 가위표가 서 있나: 이대로 치면 점수가 아니다.</summary>
        public bool IsBarred => _cross.gameObject.activeSelf;

        /// <summary>그 숫자의 공에 닿았다: 숫자가 튀고 사라진다.</summary>
        public void Pop(int ball)
        {
            for (int i = 0; i < Digits; i++) if (_balls[i] == ball && _pops[i] >= 1f && _digits[i].gameObject.activeSelf) _pops[i] = 0f;
        }

        /// <summary>점수가 될 수 없게 됐다. 그 자리에 잠깐 가위표가 선다.</summary>
        public void Miss(Vector2 place)
        {
            _missTime = CrossSeconds;
            SpritePen.Put(_missed, place, CrossSize);
        }

        public void Draw(CaromPlay play, float pulse, float seconds)
        {
            int held = play.HeldBall;

            // 자리를 미리 볼 때는 거기 앉으면 앉은 쪽이 잡을 공이다
            bool isTrial = play.Stage == CaromStage.Seat;
            int ringed = isTrial ? play.HeldIfSeated : held;
            SpritePen.Show(_ring, ringed != CaromBalls.None);
            if (ringed != CaromBalls.None)
            {
                _ring.color = PoolPalette.Of(isTrial ? play.Holder : 1 - play.Match.Shooter);
                SpritePen.Put(_ring, BallAt(play, ringed), (float)_setup.Tuning.BallRadius * 2f * (RingShare + 0.08f * pulse));
            }

            DrawDigits(play, held, seconds);
            int barred = play.Stage == CaromStage.Aim ? BarredBy(play, held) : CaromBalls.None;
            SpritePen.Show(_cross, barred != CaromBalls.None);
            if (barred != CaromBalls.None) SpritePen.Put(_cross, BallAt(play, barred), CrossSize);
            _missTime -= seconds;
            SpritePen.Show(_missed, _missTime > 0f);
        }

        // 지금의 선이 점수를 스스로 막는 공: 찜한 공보다 먼저 닿는 공, 또는 건드리면 안 되는 상대의 공
        private int BarredBy(CaromPlay play, int held)
        {
            CaromPreview preview = play.Preview;
            if (_setup.Game != CaromGame.Four || preview.Hit == CaromBalls.None) return CaromBalls.None;
            if (!CaromBalls.IsRed(preview.Hit)) return preview.Hit;
            if (held != CaromBalls.None && preview.Hit != held) return preview.Hit;
            return preview.NextHit != CaromBalls.None && !CaromBalls.IsRed(preview.NextHit) ? preview.NextHit : CaromBalls.None;
        }

        private void DrawDigits(CaromPlay play, int held, float seconds)
        {
            bool isRolling = play.Stage == CaromStage.Roll;
            int first = CaromBalls.None;
            int second = CaromBalls.None;

            // 삼구의 화면에서 숫자는 쿠션의 수다. 첫 공은 그은 선이 말한다.
            if (_setup.Game == CaromGame.Three) held = CaromBalls.None;
            else if (play.TryGetLook(out CaromBotShot look) && look.First != CaromBalls.None)
            {
                first = look.First;
                second = look.Second;
            }

            if (first == CaromBalls.None && held != CaromBalls.None)
            {
                first = held;
                second = OtherRed(held);
            }

            if (isRolling && play.HeldAtShot != CaromBalls.None)
            {
                first = play.FirstTouched == CaromBalls.None ? play.HeldAtShot : CaromBalls.None;
                second = play.FirstTouched == OtherRed(play.HeldAtShot) || play.SecondTouched != CaromBalls.None ? CaromBalls.None : OtherRed(play.HeldAtShot);
            }

            DrawDigit(play, 0, first, seconds);
            DrawDigit(play, 1, second, seconds);
        }

        private void DrawDigit(CaromPlay play, int index, int ball, float seconds)
        {
            SpriteRenderer digit = _digits[index];
            bool isPopping = _pops[index] < 1f;
            if (isPopping) _pops[index] = Mathf.Min(1f, _pops[index] + seconds / PopSeconds);
            else _balls[index] = ball;
            bool isShown = _pops[index] < 1f || (!isPopping && ball != CaromBalls.None);
            SpritePen.Show(digit, isShown);
            if (!isShown) return;
            float gone = isPopping ? _pops[index] : 0f;
            SpritePen.Put(digit, Beside(BallAt(play, _balls[index])), DigitSize * (1f + (_isCalm ? 0f : PopMore * gone)));
            SpritePen.Fade(digit, 1f - gone);
        }

        // 공의 오른쪽 위. 난간에 붙은 공이면 천의 안쪽으로 넘긴다.
        private Vector2 Beside(Vector2 ball)
        {
            const float Edge = 0.11f;
            float aside = ball.x > _setup.Table.Width - Edge ? -DigitAside : DigitAside;
            float up = ball.y > _setup.Table.Length - Edge ? -DigitUp : DigitUp;
            return ball + new Vector2(aside, up);
        }

        private static int OtherRed(int red) => CaromBalls.FirstRed + CaromBalls.FirstRed + 1 - red;

        private static Vector2 BallAt(CaromPlay play, int ball)
        {
            play.BallAt(ball, out double x, out double y);
            return new Vector2((float)x, (float)y);
        }
    }
}
