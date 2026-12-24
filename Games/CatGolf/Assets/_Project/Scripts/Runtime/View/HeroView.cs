using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.Cats;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 내 고양이를 자세 그림으로 그린다 (허브 §12): 웅크려 씰룩이고, 톡 치고, 쫓고, 뛰어 덮치고, 볕에는 눕고, 물가에서는 울상이고, 모래는 파고, 넣으면 컵을 들여다본 뒤 기뻐한다.
    /// 위로 갈 때는 뒷모습, 옆과 아래로는 옆모습이다. 걷기와 시무룩 그림은 쓰지 않고, 그림은 같은 비율로만 줄인다. 규칙의 자리는 CatPlace 가 준다.
    /// </summary>
    internal sealed class HeroView
    {
        /// <summary>그림의 배율 (S3 의 시작값).</summary>
        public const float Scale = 0.9f;

        // 발을 규칙의 자리보다 조금 위에 두면 앞에 놓인 공이 입을 덜 가린다
        private const float FeetLift = 0.15f;
        private const float ShiftSpeed = 9f;
        private const float UpEnter = 0.6f;
        private const float UpLeave = 0.4f;
        private const float StrideLength = 0.5f;
        private const float MovingSpeed = 0.6f;
        private const float TapTime = 0.2f;
        private const float LandTime = 0.22f;
        private const float LeapHeight = 0.7f;
        private const float MostReach = 1.1f;
        private const float PawBehindBall = 0.22f;
        private const float SideLeap = 0.35f;
        private const float LeapDegrees = 14f;
        private const float ShadowLiftScale = 0.35f;
        private const float WiggleSlow = 2.2f;
        private const float WiggleFast = 6.5f;
        private const float WiggleDegrees = 2.5f;
        private const float WiggleMoreDegrees = 4.5f;
        private const float CrouchScale = 0.07f;
        private const float AlertHop = 0.16f;
        private const float AlertTime = 0.22f;
        private const float EarDegrees = 5f;
        private const float LookAwayTime = 0.9f;
        private const float GroomSpeed = 14f;
        private const float GroomSwing = 0.06f;
        private const float SadTime = 0.6f;
        private const float DigTime = 0.8f;
        private const float DigDistance = 0.9f;
        private const float DigTurns = 7f;
        private const float DigDegrees = 5f;
        private const float StretchHop = 0.1f;
        private const float PeekTime = 0.3f;
        private const float LongestApproach = 0.45f;
        private const float CupSide = 0.85f;
        private const float NarrowCupSide = 0.62f;
        private const float CupBelow = 0.1f;
        private const float BehindCup = 0.5f;

        // 앉은 몸의 반폭. 이만큼 벽에서 떨어져야 벽에 걸치지 않는다.
        private const float BodyRoom = 0.6f;
        private const float GlowAlpha = 0.5f;
        private const float GlowHeight = 0.55f;
        private const float ApproachScale = 1.4f;

        // 잠 자세의 발바닥에서 코끝까지 (u, 줄이기 전, 그려진 그대로일 때)
        private static Vector2 Nose => new Vector2(0.1f, 0.94f);

        // 발바닥에서 잰 얼굴 가운데 (u, 줄이기 전, 오른쪽을 볼 때)
        private static Vector2 StandFace => new Vector2(0f, 1.0f);
        private static Vector2 SideFace => new Vector2(0.2f, 1.04f);
        private static Vector2 ShoveFace => new Vector2(0.32f, 1.02f);
        private static Vector2 TearFace => new Vector2(0f, 0.72f);
        private static Vector2 HappyFace => new Vector2(0f, 1.2f);

        // 털을 고르는 앞발이 스치는 볼 (오른쪽을 볼 때)
        private static Vector2 GroomPlace => new Vector2(0.62f, 0.85f);

        // 옆으로 뻗은 앞발의 끝
        private static Vector2 ShovePaw => new Vector2(0.96f, 0.73f);

        private readonly HolePlay _play;
        private readonly CatPlace _place;
        private readonly CatAnimator _animator;
        private readonly SpriteRenderer _shadow;
        private readonly SpriteRenderer _glow;
        private readonly SpriteRenderer _groom;
        private readonly BreathMark _breath;
        private readonly Transform _body;
        private readonly Vector2 _cup;
        private readonly float _speed;
        private Vector2 _lastPlace;
        private Vector2 _shift;
        private Vector2 _shotDirection = Vector2.up;
        private Vector2 _hitPlace;
        private Vector2 _finishFrom;
        private Vector2 _finishTo;
        private float _finishTime;
        private float _sinceHoled = -1f;
        private float _wiggle;
        private float _walked;
        private float _tapLeft;
        private float _landLeft;
        private float _lookAwayLeft;
        private float _sadLeft;
        private float _digLeft;
        private bool _isCatch;
        private bool _isRunningUp;
        private bool _isPlaced;
        private bool _hasCheered;
        private bool _isGrooming;

        /// <param name="glow">어두운 홀에서 고양이 뒤에 까는 옅은 자리. 밝은 홀은 null 이다.</param>
        public HeroView(PlayArtAsset art, HeroLookAsset look, Sprite glow, CatAnimator animator, Transform parent, HolePlay play)
        {
            _play = play;
            _place = new CatPlace(play);
            _animator = animator;
            _body = animator.transform;
            var pen = new SpritePen(parent, art.SpriteMaterial, "Hero");
            _shadow = pen.Add("Shadow", art.CatShadow, ViewOrder.CatShadow);
            _glow = pen.Add("Glow", glow, ViewOrder.CatGlow);
            SpritePen.Fade(_glow, GlowAlpha);
            _groom = pen.Add("Groom", art.Groom, ViewOrder.CatMark);
            SpritePen.Show(_groom, false);
            _breath = new BreathMark(pen, art.Breaths, Nose, 0f);
            HoleData hole = play.Field.Hole;
            _cup = new Vector2((float)hole.CupX, (float)hole.CupY);
            _speed = (float)play.Field.Tuning.CatSpeed;
            animator.SetPoses(look.Poses);
            animator.SetRunBack(look.RunBack);
            animator.SetActions(look.Actions);
            animator.Renderer.sortingOrder = ViewOrder.Cat;
            animator.Renderer.enabled = true;
            animator.StopOnce();
            Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.None);
            _shotDirection = (_cup - new Vector2((float)hole.TeeX, (float)hole.TeeY)).normalized;
        }

        /// <summary>발이 놓인 규칙의 자리.</summary>
        public Vector2 Feet { get; private set; }

        /// <summary>모래에 선 공 곁에서 모래를 파는 중이다.</summary>
        public bool IsDigging { get; private set; }

        /// <summary>지금 자세에서 얼굴이 보이면 그 가운데와 true.</summary>
        public bool TryGetFace(out Vector2 face)
        {
            face = default;
            if (!TryGetFaceOffset(out Vector2 offset)) return false;
            face = _body.TransformPoint(offset);
            return true;
        }

        public void Hear(in GolfMoment moment)
        {
            switch (moment.Kind)
            {
                case MomentKind.Tapped:
                    _tapLeft = TapTime;
                    _shotDirection = moment.Direction;
                    _hitPlace = moment.Place;
                    _lookAwayLeft = 0f;
                    _sadLeft = 0f;
                    _digLeft = 0f;
                    break;
                case MomentKind.PounceReady:
                    _animator.Nudge(AlertHop, 0f, AlertTime);
                    break;
                case MomentKind.Leaped:
                    _isCatch = _play.Pounce.Kind == PounceKind.Catch;
                    break;
                case MomentKind.BallHit:
                case MomentKind.BellyHit:
                    _shotDirection = moment.Direction;
                    _hitPlace = moment.Place;
                    _landLeft = LandTime;
                    break;
                case MomentKind.BallCaught:
                case MomentKind.Dunked:
                    _landLeft = LandTime;
                    _animator.Nudge(AlertHop, 0f, LandTime);
                    if (moment.Kind == MomentKind.Dunked) BeginFinish();
                    break;
                case MomentKind.Holed:
                    BeginFinish();
                    break;
                case MomentKind.Splashed:
                    _sadLeft = SadTime;
                    break;
                case MomentKind.Stopped:
                    // 볕에서 자다가 기지개를 켠다
                    if (_animator.State == CatAnimState.Sleep) _animator.Nudge(StretchHop, 0f, LandTime);
                    if (_play.Field.IsOn(ZoneKind.Sand, moment.Place.x, moment.Place.y)) _digLeft = DigTime;
                    break;
                case MomentKind.LippedOut:
                    _lookAwayLeft = LookAwayTime;
                    break;
                case MomentKind.WallBounced:
                case MomentKind.BooksBounced:
                    // 소리 난 쪽으로 귀가 간다. 귀만 따로 그린 그림이 없어 고개를 살짝 기울인다.
                    _animator.Nudge(0f, moment.Place.x < Feet.x ? EarDegrees : -EarDegrees, AlertTime);
                    break;
                case MomentKind.Restarted:
                    _sinceHoled = -1f;
                    _lookAwayLeft = 0f;
                    _landLeft = 0f;
                    _tapLeft = 0f;
                    _sadLeft = 0f;
                    _digLeft = 0f;
                    _animator.StopOnce();
                    break;
            }
        }

        /// <param name="ball">공의 바닥 자리.</param>
        /// <param name="shown">그려진 공의 자리. 뜬 공은 바닥보다 위에 있어, 얼굴은 이것에서 비킨다.</param>
        public void Draw(in PlayPose pose, Vector2 ball, Vector2 shown, float seconds)
        {
            // 화면의 시간이 섰다 (일시정지). 하던 자세 그대로다.
            if (seconds <= 0f && _isPlaced) return;
            // 공이 물에 빠졌다. 겨누기 앞까지는 물가에 잠깐 앉아 있는다.
            _sadLeft = _play.IsHeld ? 0f : Mathf.Max(0f, _sadLeft - seconds);
            if (_sadLeft <= 0f) _place.Step(pose, seconds);
            Feet = _play.Session.IsHoled && _sinceHoled >= 0f ? Finish(seconds) : _place.Position;
            if (!_isPlaced)
            {
                _isPlaced = true;
                _lastPlace = Feet;
            }

            Vector2 moved = Feet - _lastPlace;
            _lastPlace = Feet;
            if (_play.IsHitStopped) seconds = 0f;
            _tapLeft = Mathf.Max(0f, _tapLeft - seconds);
            _landLeft = Mathf.Max(0f, _landLeft - seconds);

            float degrees = 0f;
            float crouch = 0f;
            IsDigging = false;
            _isGrooming = false;
            bool isMoving = seconds > 0f && moved.magnitude > MovingSpeed * _play.TimeScale * seconds;
            if (_play.Session.IsHoled) ShowFinish(isMoving, moved);
            else if (pose.CatMode == CatMode.Leaping && _play.Session.IsRolling) degrees = ShowLeap(ball);
            else if (_landLeft > 0f) degrees = ShowLanding(ball);
            else if (_tapLeft > 0f) ShowTap();
            else if (_play.Session.IsRolling && pose.CatMode == CatMode.Napping) Pose(CatAnimState.Sleep, CatRunBackStep.None, CatActionPose.None);
            else if (_sadLeft > 0f) ShowSad();
            else if (isMoving) ShowRun(moved);
            else if (_play.IsAiming && _play.HasShot) degrees = ShowAim(seconds, out crouch);
            else if (_digLeft > 0f && (ball - Feet).sqrMagnitude < DigDistance * DigDistance) degrees = ShowDig(ball, seconds);
            else ShowRest(ball, seconds);

            Put(pose, ball, shown, degrees, 1f - crouch, seconds);

            // 상자 속을 지나는 동안은 보이지 않는다
            bool isInBox = _play.Session.IsRolling && pose.CatMode == CatMode.InBox;
            _animator.Renderer.enabled = !isInBox;
            _shadow.enabled = !isInBox;
            _glow.enabled = !isInBox;
            _breath.Draw(_body.localPosition, _animator.Renderer.flipX, Scale, _animator.State == CatAnimState.Sleep, seconds);
            ShowGroom();
        }

        private void Put(in PlayPose pose, Vector2 ball, Vector2 shown, float degrees, float squat, float seconds)
        {
            float lift = _play.Session.IsRolling ? pose.CatLift : 0f;
            float scale = Scale * squat;
            Vector2 feet = Feet + Vector2.up * (FeetLift + lift * LeapHeight);
            Vector2 shift = Vector2.zero;
            if (_animator.ActionPose == CatActionPose.ShoveSide)
            {
                shift = ReachShift(ball, degrees, scale);

                // 친 공이 얼굴 앞을 지나가면 그만큼 물러난다
                TryGetFaceOffset(out Vector2 offset);
                Vector2 face = feet + shift + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * offset) * scale;
                shift += FaceGuard.ShiftFor(face, shown, FaceGuard.BallRadius, scale);
            }
            else if (TryGetFaceOffset(out Vector2 offset))
            {
                Vector2 face = feet + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * offset) * scale;
                shift = FaceGuard.ShiftFor(face, shown, _play.Session.IsRolling && _play.Session.Stroke.CanPounce ? FaceGuard.RingRadius : FaceGuard.BallRadius, scale);
            }

            _shift = Vector2.MoveTowards(_shift, shift, ShiftSpeed * seconds);
            Vector2 body = feet + _shift;
            if (_animator.ActionPose == CatActionPose.ShoveSide && TryGetFaceOffset(out Vector2 leaping))
            {
                body += FaceGuard.HopOver(body + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * leaping) * scale, shown, scale);
            }

            SpritePen.Put(_body, body, scale);
            _body.localRotation = Quaternion.Euler(0f, 0f, degrees);
            SpritePen.Put(_shadow.transform, Feet + _shift + Vector2.up * FeetLift, Scale * (1f - lift * ShadowLiftScale));
            SpritePen.Put(_glow.transform, body + Vector2.up * GlowHeight, Scale);
        }

        // 뻗은 앞발이 공의 뒤에 닿게 그림을 옮긴다. 친 뒤에는 공을 따라가지 않고 친 자리에 둔다.
        private Vector2 ReachShift(Vector2 ball, float degrees, float scale)
        {
            Vector2 paw = ShovePaw;
            if (_animator.IsFacingLeft) paw.x = -paw.x;
            paw = Feet + Vector2.up * FeetLift + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * paw) * scale;
            bool hasHit = _landLeft > 0f || _tapLeft > 0f;
            Vector2 target = hasHit ? _hitPlace : ball;
            return Vector2.ClampMagnitude(target - _shotDirection * PawBehindBall - paw, MostReach);
        }

        private bool TryGetFaceOffset(out Vector2 offset)
        {
            offset = StandFace;
            switch (_animator.ActionPose)
            {
                case CatActionPose.ShoveBack:
                    return false;
                case CatActionPose.RunSideA:
                case CatActionPose.RunSideB:
                    offset = SideFace;
                    break;
                case CatActionPose.ShoveSide:
                    offset = ShoveFace;
                    break;
                case CatActionPose.Tearful:
                    offset = TearFace;
                    break;
                default:
                    if (_animator.IsShowingRunBack || _animator.State == CatAnimState.Sleep) return false;
                    if (_animator.State == CatAnimState.Happy) offset = HappyFace;
                    break;
            }

            if (_animator.IsFacingLeft) offset.x = -offset.x;
            return true;
        }

        private void ShowRest(Vector2 ball, float seconds)
        {
            Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.None);

            // 스쳐 나갔다. 다 쫓아가 앉고 나서 못 본 척 털을 고른다.
            bool isBallLeft = ball.x < Feet.x;
            _isGrooming = _lookAwayLeft > 0f;
            _lookAwayLeft = Mathf.Max(0f, _lookAwayLeft - seconds);
            Face(_isGrooming ? !isBallLeft : isBallLeft);
        }

        // 볼 앞에서 앞발이 오가는 선. 옅어지며 끝난다.
        private void ShowGroom()
        {
            SpritePen.Show(_groom, _isGrooming);
            if (!_isGrooming) return;
            Vector2 place = GroomPlace + Vector2.right * (GroomSwing * Mathf.Sin(_lookAwayLeft * GroomSpeed));
            if (_animator.IsFacingLeft) place.x = -place.x;
            SpritePen.Put(_groom.transform, _body.TransformPoint(place), Scale);
            _groom.flipX = _animator.IsFacingLeft;
            SpritePen.Fade(_groom, Mathf.Clamp01(2f * _lookAwayLeft / LookAwayTime));
        }

        private void ShowSad()
        {
            Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.Tearful);
        }

        // 모래에 빠지면 판다 (12조)
        private float ShowDig(Vector2 ball, float seconds)
        {
            IsDigging = true;
            _digLeft -= seconds;
            Face(ball.x < Feet.x);
            Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.RunSideB);
            return DigDegrees * Mathf.Sin(_digLeft / DigTime * DigTurns * 2f * Mathf.PI);
        }

        private void ShowRun(Vector2 moved)
        {
            Vector2 toward = moved.normalized;
            _isRunningUp = toward.y > (_isRunningUp ? UpLeave : UpEnter);
            _walked += moved.magnitude;
            bool isEven = (int)(_walked / StrideLength) % 2 == 0;
            if (_isRunningUp)
            {
                Pose(CatAnimState.Run, isEven ? CatRunBackStep.Left : CatRunBackStep.Right, CatActionPose.None);
                return;
            }

            if (Mathf.Abs(toward.x) > 0.1f) Face(toward.x < 0f);
            Pose(CatAnimState.Run, CatRunBackStep.None, isEven ? CatActionPose.RunSideA : CatActionPose.RunSideB);
        }

        // 엉덩이 씰룩: 셀수록 빠르고 크다. 위로 칠 때는 뒷모습의 꼬리가 좌우로 오간다.
        private float ShowAim(float seconds, out float crouch)
        {
            float strength = _play.Strength;
            _wiggle += Mathf.Lerp(WiggleSlow, WiggleFast, strength) * seconds;
            crouch = CrouchScale * strength;
            float swing = Mathf.Sin(_wiggle * 2f * Mathf.PI);
            Vector2 toward = AimDirection();
            _isRunningUp = toward.y > (_isRunningUp ? UpLeave : UpEnter);
            if (_isRunningUp)
            {
                Pose(CatAnimState.Walk, swing >= 0f ? CatRunBackStep.Left : CatRunBackStep.Right, CatActionPose.None);
            }
            else
            {
                if (Mathf.Abs(toward.x) > 0.1f) Face(toward.x < 0f);
                Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.RunSideB);
            }

            return swing * (WiggleDegrees + WiggleMoreDegrees * strength);
        }

        private void ShowTap()
        {
            bool isUp = _shotDirection.y > UpEnter;
            Face(_shotDirection.x < 0f);
            Pose(CatAnimState.Idle, CatRunBackStep.None, isUp ? CatActionPose.ShoveBack : CatActionPose.ShoveSide);
        }

        private float ShowLeap(Vector2 ball)
        {
            _play.Pounce.GetDirection(out double x, out double y);
            if (!_isCatch) _shotDirection = new Vector2((float)x, (float)y);

            // 거의 위아래로 치면 공이 있는 쪽을 본다
            bool isLeft = _isCatch || Mathf.Abs(_shotDirection.x) < SideLeap ? ball.x < Feet.x : _shotDirection.x < 0f;
            Face(isLeft);
            Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.ShoveSide);
            return isLeft ? LeapDegrees : -LeapDegrees;
        }

        // 잡았으면 네 발을 모아 공을 누르고, 쳤으면 뻗은 발을 잠깐 둔다
        private float ShowLanding(Vector2 ball)
        {
            if (_isCatch)
            {
                Face(ball.x < Feet.x);
                Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.RunSideB);
                return 0f;
            }

            // 뛸 때 보던 쪽 그대로다
            Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.ShoveSide);
            return (_animator.IsFacingLeft ? LeapDegrees : -LeapDegrees) * (_landLeft / LandTime);
        }

        // 넣었다: 컵 곁으로 달려가 (벽이 막으면 그 자리에서) 들여다보고, 0.3 초 뒤에 기뻐한다
        private void BeginFinish()
        {
            _sinceHoled = 0f;
            _hasCheered = false;
            _finishFrom = _place.Position;

            // 낚싯대가 오른쪽으로 기울어 있어 왼쪽에 앉아야 얼굴이 보인다. 복도가 좁으면 컵 뒤에 앉는다.
            if (!TryStandBesideCup(BodyRoom) && !TryStandBy(new Vector2(0f, BehindCup), BodyRoom) && !TryStandBesideCup(0f)) _finishTo = _finishFrom;
            _finishTime = Mathf.Min(Vector2.Distance(_finishFrom, _finishTo) / (_speed * ApproachScale), LongestApproach);
        }

        private bool TryStandBesideCup(float room)
        {
            return TryStandBy(new Vector2(-CupSide, -CupBelow), room) || TryStandBy(new Vector2(CupSide, -CupBelow), room)
                || TryStandBy(new Vector2(-NarrowCupSide, -CupBelow), room) || TryStandBy(new Vector2(NarrowCupSide, -CupBelow), room);
        }

        // 거기까지 벽이 없고 양옆으로 room 만큼 비어 있으면 거기 앉는다
        private bool TryStandBy(Vector2 fromCup, float room)
        {
            _finishTo = _cup + fromCup;
            Field field = _play.Field;
            return field.CanWalk(_finishFrom.x, _finishFrom.y, _finishTo.x, _finishTo.y)
                && field.CanWalk(_cup.x, _cup.y, _finishTo.x, _finishTo.y)
                && field.CanWalk(_finishTo.x - room, _finishTo.y, _finishTo.x + room, _finishTo.y);
        }

        private Vector2 Finish(float seconds)
        {
            _sinceHoled += seconds;
            return _finishTime > 0f ? Vector2.Lerp(_finishFrom, _finishTo, _sinceHoled / _finishTime) : _finishTo;
        }

        private void ShowFinish(bool isMoving, Vector2 moved)
        {
            if (_sinceHoled < _finishTime && isMoving)
            {
                ShowRun(moved);
                return;
            }

            Face(_cup.x < Feet.x);
            if (_sinceHoled < _finishTime + PeekTime)
            {
                Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.RunSideB);
                return;
            }

            Pose(CatAnimState.Idle, CatRunBackStep.None, CatActionPose.None);
            if (_hasCheered) return;
            _hasCheered = true;
            _animator.PlayOnce(CatAnimState.Happy);
        }

        private Vector2 AimDirection()
        {
            _play.Shot.GetDirection(out double x, out double y);
            return new Vector2((float)x, (float)y);
        }

        private void Face(bool isLeft)
        {
            if (_animator.IsFacingLeft != isLeft) _animator.SetFacingLeft(isLeft);
        }

        private void Pose(CatAnimState state, CatRunBackStep step, CatActionPose action)
        {
            // 뒷모습을 먼저 켜야 걷는 상태로 바뀌는 순간에 걷기 그림이 비치지 않는다
            _animator.SetRunBackStep(step);
            _animator.SetActionPose(action);
            _animator.SetState(state);
        }
    }
}
