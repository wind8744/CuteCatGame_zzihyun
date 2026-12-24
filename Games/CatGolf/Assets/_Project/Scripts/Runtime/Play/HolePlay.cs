using System;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 사람이 하는 한 홀: 손가락의 당김을 톡과 덮치기로 바꾸고, 화면의 시간을 틱으로 바꾼다.
    /// 규칙은 HoleSession 이, 그림은 뷰가 맡는다. 씬도 입력 기기도 모른다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    public sealed class HolePlay
    {
        // 화면이 오래 멎었다 돌아와도 공이 뛰어넘지 않게 한다
        private const float LongestFrame = 0.1f;
        private const float TickTime = (float)SimClock.Dt;

        private readonly ShotTuning _tuning;
        private readonly SlowTime _slow;
        private readonly float _hitStopTime;
        private readonly bool _showsWholePath;
        private readonly BallTrail _lastTrail = new BallTrail();
        private readonly BallTrail _teeTrail = new BallTrail();
        private Grip _grip;
        private float _intoTick;
        private float _hitStopLeft;
        private int _strokesBefore;

        /// <param name="showsWholePath">흰 점을 끝까지 보인다 (가르치는 홀).</param>
        public HolePlay(HoleData hole, ShotTuning tuning, FeelSettingsAsset feel, bool showsWholePath)
            : this(new HoleRoom(hole, tuning), feel, showsWholePath)
        {
        }

        /// <param name="room">이미 만들어 둔 방.</param>
        /// <param name="showsWholePath">흰 점을 끝까지 보인다 (가르치는 홀).</param>
        public HolePlay(HoleRoom room, FeelSettingsAsset feel, bool showsWholePath)
        {
            _tuning = room.Field.Tuning;
            _slow = new SlowTime(feel);
            _hitStopTime = feel.HitStopTime;
            _showsWholePath = showsWholePath;
            Field = room.Field;
            Map = room.Map;
            Session = new HoleSession(Field, Map);
            Preview = new ShotPreview(Field, Map);
            Gesture = new PullGesture(feel);
            Trail = _teeTrail;
        }

        // 손가락이 하고 있는 일. 닿은 순간 정해지고 뗄 때까지 바뀌지 않는다.
        private enum Grip
        {
            None,
            Tap,
            Pounce,
        }

        public Field Field { get; }

        /// <summary>이 방의 고양이의 길 표. 만든 뒤 바뀌지 않는다.</summary>
        public WalkMap Map { get; }

        /// <summary>규칙의 상태. 뷰는 읽기만 한다.</summary>
        public HoleSession Session { get; }

        /// <summary>겨눈 톡의 미리보기. HasShot 일 때와 그 톡이 구르는 동안 맞다.</summary>
        public ShotPreview Preview { get; }
        public PullGesture Gesture { get; }

        /// <summary>손가락이 톡이나 덮치기를 쥐고 있는가.</summary>
        public bool IsHeld => _grip != Grip.None;

        /// <summary>톡을 겨누는 중이다 (아직 덜 당겼을 수 있다).</summary>
        public bool IsAiming => _grip == Grip.Tap;

        /// <summary>떼면 칠 만큼 당겼다.</summary>
        public bool HasShot { get; private set; }

        /// <summary>겨눈 톡, 또는 마지막으로 친 톡.</summary>
        public ShotInput Shot { get; private set; }

        /// <summary>덮치기를 누르고 있다. 아직 안 닿을 수도 있다.</summary>
        public bool IsPouncing => _grip == Grip.Pounce;

        /// <summary>지금 떼면 나갈 덮치기.</summary>
        public PounceInput Pounce { get; private set; }

        /// <summary>지금 떼면 덮친다. 그때 공이 갈 길이 PounceTrack 이고 0 틱이 발이 닿는 순간이다.</summary>
        public bool HasPounceTrack { get; private set; }
        public BallTrack PounceTrack { get; } = new BallTrack();

        /// <summary>바로 앞 타의 공이 지나간 길. 다시 하기 뒤에는 앞 판의 첫 타다: 다음에 칠 것이 첫 타라서다.</summary>
        public BallTrail Trail { get; private set; }

        /// <summary>앞 틱에서 지금 틱까지의 어디를 그릴까 (0–1).</summary>
        public float Blend => Session.IsRolling ? Mathf.Clamp01(_intoTick / TickTime) : 1f;

        /// <summary>화면의 시간이 흐르는 배율.</summary>
        public float TimeScale => Session.IsRolling ? _slow.GetScale(Session.Stroke, out _) : 1f;

        /// <summary>치는 발이 공에 닿은 순간의 짧은 멈춤이다 (허브 §12). 화면의 시간만 서고 틱은 그대로다.</summary>
        public bool IsHitStopped => _hitStopLeft > 0f;

        /// <summary>
        /// 덮치기에 숨을 죽인 동안이다: 느려졌거나, 뛰어 있거나, 닿은 멈춤이다. 뛰는 동안 시간은 제 빠르기지만 화면이 어두웠다 밝았다 하지 않게 한 덩어리로 본다.
        /// </summary>
        public bool IsTense => TimeScale < 1f || IsHitStopped || (Session.IsRolling && Session.Stroke.HasPounced && Session.Stroke.CurrentTick < Session.Stroke.ContactTick);

        /// <summary>다시 한 수. 첫 타의 수가 같은 두 판을 가려낸다.</summary>
        public int Restarts { get; private set; }

        /// <summary>이 홀을 연 뒤로 친 톡을 모두 더한 수. 다시 하기로 되돌린 판의 것도 센다.</summary>
        public int TotalStrokes => _strokesBefore + Session.Strokes;

        /// <summary>당긴 정도 (0–1). 뗀 뒤에는 뗄 때의 것이다.</summary>
        public float Strength => Gesture.StrengthOf(Gesture.Pull);

        /// <summary>구르던 공이 멈춰 서 있다 (앱이 뒤로 갔다). 다음 누름이 풀고, 그 누름은 덮치기가 아니다.</summary>
        public bool IsSuspended { get; private set; }

        /// <summary>저절로 느려지기를 켰는가. 다음 톡부터 듣는다.</summary>
        public bool IsAutoSlowOn
        {
            get => _slow.IsAutoOn;
            set => _slow.IsAutoOn = value;
        }

        /// <summary>더 느리게를 켰는가. 당기고 있는 중에도 바로 듣는다.</summary>
        public bool IsSlowerOn
        {
            get => _slow.IsSlowerOn;
            set => _slow.IsSlowerOn = value;
        }

        /// <summary>당기는 방향의 설정: 참이면 당긴 쪽으로 나간다. 거짓이면 새총처럼 반대쪽이다.</summary>
        public bool IsPullForward { get; set; }

        /// <summary>지난 Advance 에서 판의 시간이 흐른 만큼 (초). 느려지면 짧고, 멈춰 있으면 0 이다. 공이 서 있을 때는 실제 시간이다.</summary>
        public float Elapsed { get; private set; }

        /// <summary>손가락이 닿았다 (mm, 초). 공이 서 있으면 겨누기, 구르고 있으면 덮치기다.</summary>
        public void Press(Vector2 point, double time)
        {
            if (IsHeld) return;
            if (IsSuspended)
            {
                IsSuspended = false;
                return;
            }

            if (Session.CanTap)
            {
                _grip = Grip.Tap;
            }
            else if (Session.IsRolling && !Session.Stroke.HasPounced)
            {
                _grip = Grip.Pounce;
                Session.Stroke.PressPounce();
                _slow.Hold();
            }
            else
            {
                return;
            }

            Gesture.Press(point, time);
            Read(Gesture.Pull);
        }

        /// <summary>손가락이 움직였다.</summary>
        public void Move(Vector2 point, double time)
        {
            if (!IsHeld) return;
            Gesture.Move(point, time);
            Read(Gesture.Pull);
        }

        /// <summary>손가락을 떼었다. 톡을 치거나 덮친다.</summary>
        public void Release(Vector2 point, double time)
        {
            if (!IsHeld) return;
            Read(Gesture.Release(point, time));
            Grip grip = _grip;
            _grip = Grip.None;
            if (grip == Grip.Pounce) Session.ReleasePounce(Pounce);
            else if (HasShot) Tap();
            HasShot = false;
            HasPounceTrack = false;
        }

        /// <summary>쥔 것을 없던 일로 한다. 덮칠 기회는 남는다.</summary>
        public void Drop()
        {
            if (_grip == Grip.Pounce) Session.Stroke.CancelPounce();
            _grip = Grip.None;
            HasShot = false;
            HasPounceTrack = false;
        }

        /// <summary>앱이 뒤로 갔다. 쥔 것을 놓고, 구르던 공은 그 자리에 멈춰 둔다.</summary>
        public void Suspend()
        {
            Drop();
            IsSuspended = Session.IsRolling;
        }

        /// <summary>첫 타로 되돌린다. 언제든 된다.</summary>
        public void Restart()
        {
            Drop();
            IsSuspended = false;
            if (Session.IsRolling) KeepTrail();
            Trail = _teeTrail;
            _hitStopLeft = 0f;
            Restarts++;
            _strokesBefore += Session.Strokes;
            Session.Restart();
        }

        /// <summary>실제 시간이 흘렀다. 배율이 바뀌는 순간마다 나눠 가므로 프레임의 길이가 결과를 바꾸지 않는다.</summary>
        public void Advance(float seconds)
        {
            Elapsed = 0f;
            if (IsSuspended) return;
            Stroke stroke = Session.Stroke;
            float left = Math.Min(seconds, LongestFrame);
            while (left > 0f && Session.IsRolling)
            {
                if (_hitStopLeft > 0f)
                {
                    float held = Math.Min(left, _hitStopLeft);
                    _hitStopLeft -= held;
                    left -= held;
                    continue;
                }

                float scale = _slow.GetScale(stroke, out float scaleLeft);
                float toTick = (TickTime - _intoTick) / scale;
                float step = Math.Min(left, Math.Min(toTick, scaleLeft));
                _slow.Pass(stroke, step);
                left -= step;
                Elapsed += step * scale;
                if (step < toTick) _intoTick += step * scale;
                else Tick();
            }

            Elapsed += left;
            if (IsPouncing) PreviewPounce();
        }

        private void Tap()
        {
            if (!Session.Tap(Shot)) return;
            _intoTick = 0f;
            _hitStopLeft = 0f;
            _slow.Begin(Shot.Range);
        }

        private void Tick()
        {
            _intoTick = 0f;
            Session.Tick();
            if (Session.IsRolling)
            {
                _slow.Observe(Session.Stroke);
                if (Session.Stroke.CurrentTick == Session.Stroke.ContactTick && Pounce.Kind == PounceKind.Bat) _hitStopLeft = _hitStopTime;
                return;
            }

            // 누른 채 공이 서면 아무 일도 없다. 그 손가락은 떼었다 다시 대야 듣는다.
            Drop();
            KeepTrail();
            Trail = _lastTrail;
        }

        private void KeepTrail()
        {
            _lastTrail.Record(Session.Stroke);
            if (Session.Strokes == 1) _teeTrail.Record(Session.Stroke);
        }

        // 당김을 지금 하는 일의 입력으로 읽는다. 나가는 쪽은 당긴 쪽의 반대이고, 설정으로 바꾼다.
        private void Read(Vector2 pull)
        {
            Vector2 toward = IsPullForward ? pull : -pull;
            bool isPulled = Gesture.IsPulled(pull);
            if (_grip == Grip.Pounce)
            {
                if (isPulled) _slow.Pull();
                Pounce = isPulled ? PounceInput.BatToward(toward.x, toward.y) : PounceInput.Catch;
                PreviewPounce();
                return;
            }

            bool hadShot = HasShot;
            HasShot = isPulled;
            if (!isPulled) return;
            ShotInput shot = ShotInput.FromPull(toward.x, toward.y, Gesture.StrengthOf(pull), _tuning);
            if (hadShot && shot.Equals(Shot)) return;
            Shot = shot;
            Preview.Compute(Session.BallX, Session.BallY, shot, _showsWholePath);
        }

        private void PreviewPounce()
        {
            HasPounceTrack = Session.Stroke.IsAimingPounce && Session.Stroke.TryPreviewPounce(Pounce, PounceTrack);
        }
    }
}
