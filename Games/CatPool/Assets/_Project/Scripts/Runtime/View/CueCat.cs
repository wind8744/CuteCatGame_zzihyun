using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 흰 공을 치러 나온 고양이 (허브 §13): 구멍에서 흰 공 뒤로 뛰어와 웅크리고 엉덩이를 씰룩이다가, 앞발로 치고, 0.2초 안에 구멍으로 돌아간다.
    /// 공이 그 구멍에 더 빨리 닿는 샷이면 더 빨리 돌아간다: 규칙에서 고양이는 늘 앉아 있다. 공통 자세 그림만 쓰고 크기를 바꾸지 않는다.
    /// </summary>
    internal sealed class CueCat
    {
        private const float RunSeconds = 0.2f;
        private const float ShoveShare = 0.35f;
        private const float StepLength = 0.075f;
        private const float FrameSeconds = 0.05f;
        private const float DotsPerUnit = 100f;

        // 몸의 한가운데는 발에서 이만큼 위다 (그림의 픽셀)
        private const float MiddleHeight = 62f;

        private readonly MatchSetup _setup;
        private readonly PrintView _prints;
        private readonly CatLooksAsset.Look _look;
        private readonly SpriteRenderer _body;
        private readonly int _side;
        private float _out;
        private float _clock;
        private float _back = RunSeconds;
        private bool _isReturning;
        private Vector2 _spot;
        private Vector2 _toward;
        private Vector2 _stepped;

        public CueCat(SpritePen pen, MatchSetup setup, PrintView prints, CatLooksAsset.Look look, int side)
        {
            _setup = setup;
            _prints = prints;
            _look = look;
            _side = side;
            _body = pen.Add("CueCat" + side, null, ViewOrder.CueCat, look.Tint);
            SpritePen.Show(_body, false);
        }

        /// <summary>구멍을 비웠다.</summary>
        public bool IsOut => _out > 0f;

        /// <summary>흰 공 뒤에 닿았다.</summary>
        public bool IsThere => _out >= 1f;

        /// <summary>방금 쳤다. 공이 제 구멍에 닿기 전에 돌아가야 한다. 당기지 않고 친 샷(말로 치는 창구)이면 그 자리에 서 있던 셈이다.</summary>
        public void Strike(MatchPlay play, Vector2 cue)
        {
            const float Quick = 0.5f;
            if (_out <= 0f) _stepped = HoleOf(play);
            if (_out < 1f) Stand(cue, new Vector2((float)play.AimX, (float)play.AimY), Quick);
            _out = 1f;
            _isReturning = true;
            _back = RunSeconds;
            int seat = play.Match.SeatOf(_side);
            for (int i = 0; i < play.Record.EventCount; i++)
            {
                ref readonly ShotEvent happened = ref play.Record.EventAt(i);
                if (happened.Time >= _back) break;
                if (happened.Kind != ShotEventKind.Cat || happened.Other != seat) continue;
                _back = (float)happened.Time;
                break;
            }
        }

        /// <param name="power">당긴 세기 0–1.</param>
        public void Draw(MatchPlay play, float power, bool isPulling, float seconds)
        {
            const float RivalPower = 0.5f;
            _clock += seconds;
            bool isRival = _side == MatchPlay.Rival;
            bool isWanted = isRival ? play.Stage == PlayStage.RivalAim : play.Stage == PlayStage.Aim && isPulling;
            if (isWanted)
            {
                if (_out <= 0f) _stepped = HoleOf(play);
                _isReturning = false;
                BallSet balls = play.Match.Balls;
                Stand(new Vector2((float)balls.X(BallSet.Cue), (float)balls.Y(BallSet.Cue)), new Vector2((float)play.AimX, (float)play.AimY), isRival ? RivalPower : power);
                _out = Mathf.Min(1f, _out + seconds / RunSeconds);
            }
            else if (_isReturning)
            {
                float share = _back > 0f && play.Stage == PlayStage.Roll ? (float)play.StageTime / _back : 1f;
                _out = Mathf.Clamp01(1f - (share - ShoveShare) / (1f - ShoveShare));
                if (_out <= 0f) _isReturning = false;
            }
            else
            {
                _out = Mathf.Max(0f, _out - seconds / RunSeconds);
            }

            SpritePen.Show(_body, IsOut);
            if (!IsOut) return;
            Vector2 hole = HoleOf(play);
            Vector2 place = Vector2.Lerp(hole, _spot, _out);
            if (_out >= 1f) DrawAtBall(place, isWanted, isRival ? RivalPower : power);
            else DrawRun(place, isWanted ? _spot - hole : hole - _spot);
            Step(place);
        }

        // 흰 공의 뒤, 뻗은 앞다리의 뿌리. 화면 밖으로는 물러나지 않는다.
        private void Stand(Vector2 cue, Vector2 toward, float power)
        {
            const float Behind = 0.045f;
            const float End = 0.05f;
            _toward = toward;
            Vector2 spot = AimView.LegRoot(_setup.Table, cue, toward, power) - toward * Behind;
            _spot = new Vector2(
                spot.x,
                Mathf.Clamp(spot.y, -End, (float)_setup.Table.Length + End));
        }

        private void DrawAtBall(Vector2 place, bool isAiming, float power)
        {
            const float LeastDegrees = 1.5f;
            const float MoreDegrees = 7f;
            const float LeastSwings = 2f;
            const float MoreSwings = 3f;
            bool isBack = IsBack(_toward);
            Sprite sprite = !isAiming
                ? _look.Actions.GetSprite(isBack ? CatActionPose.ShoveBack : CatActionPose.ShoveSide)
                : isBack ? _look.RunBack.GetSprite(CatRunBackStep.Left) : _look.Actions.GetSprite(CatActionPose.RunSideB);
            float wiggle = isAiming ? (LeastDegrees + MoreDegrees * power) * Mathf.Sin(_clock * 2f * Mathf.PI * (LeastSwings + MoreSwings * power)) : 0f;
            Put(sprite, place, !isBack && _toward.x < 0f, wiggle);
        }

        private void DrawRun(Vector2 place, Vector2 way)
        {
            bool isBack = IsBack(way);
            bool isEven = (int)(_clock / FrameSeconds) % 2 == 0;
            Sprite sprite = isBack
                ? _look.RunBack.GetSprite(isEven ? CatRunBackStep.Left : CatRunBackStep.Right)
                : _look.Actions.GetSprite(isEven ? CatActionPose.RunSideA : CatActionPose.RunSideB);
            Put(sprite, place, !isBack && way.x < 0f, 0f);
        }

        private void Put(Sprite sprite, Vector2 middle, bool isFlipped, float degrees)
        {
            // 온몸의 폭의 반은 많아야 0.157 이고 난간 밖의 여백은 0.12 다: 이만큼 안쪽에 서면 화면 밖으로 잘리지 않는다
            const float Inset = 0.04f;
            middle.x = Mathf.Clamp(middle.x, Inset, (float)_setup.Table.Width - Inset);
            if (_body.sprite != sprite) _body.sprite = sprite;
            _body.flipX = isFlipped;
            SpritePen.Put(_body, middle + Vector2.down * (MiddleHeight * _look.RunScale), _look.RunScale * DotsPerUnit);
            _body.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        // 뛰는 만큼 발자국을 남긴다. 한 프레임에 여러 걸음을 가도 걸음의 사이는 같다.
        private void Step(Vector2 place)
        {
            Vector2 way = place - _stepped;
            float far = way.magnitude;
            if (far < StepLength) return;
            Vector2 toward = way / far;
            for (float at = StepLength; at <= far; at += StepLength)
            {
                _stepped += toward * StepLength;
                _prints.Step(_side, _stepped, toward);
            }
        }

        private Vector2 HoleOf(MatchPlay play)
        {
            ref readonly Pocket hole = ref _setup.Table.PocketAt(play.Match.SeatOf(_side));
            return new Vector2((float)hole.X, (float)hole.Y);
        }

        private static bool IsBack(Vector2 way) => way.y > Mathf.Abs(way.x);
    }
}
