using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 덮칠 때의 표시 (허브 §6.4, §12): 가장자리의 어둠, 닿는 테두리, 공을 두른 고리, 그리고 공에서 이어지는 화살.
    /// 화살은 두 도막이다: 공에서 발이 닿을 자리까지, 거기서 나갈 쪽으로. 이음매에 발바닥이, 내려앉을 자리에 고리가 있다.
    /// </summary>
    internal sealed class PounceView
    {
        private const float DarkAlpha = 0.55f;
        private const float DarkTime = 0.12f;
        private const float DarkMargin = 1.3f;
        private const float ArrowLength = 3f;
        private const float WaitingArrow = 0.9f;
        private const float WaitingAlpha = 0.55f;
        private const float LeadAlpha = 0.6f;
        private const float LeastShaft = 0.2f;
        private const float ContactPawScale = 0.72f;
        private const float RingPulse = 0.07f;
        private const float RingPulseSpeed = 9f;
        private const float ReachAlpha = 0.55f;
        private const float ShaftHeight = 0.24f;

        private readonly HolePlay _play;
        private readonly Camera _camera;
        private readonly SpriteRenderer _dark;
        private readonly SpriteRenderer _reach;
        private readonly SpriteRenderer _ring;
        private readonly SpriteRenderer _contactPaw;
        private readonly SpriteRenderer _lead;
        private readonly SpriteRenderer _shaft;
        private readonly SpriteRenderer _head;
        private readonly SpriteRenderer _landing;
        private float _darkness;

        public PounceView(PlayArtAsset art, ShapeSprites shapes, Transform parent, HolePlay play, Camera camera)
        {
            _play = play;
            _camera = camera;
            var pen = new SpritePen(parent, art.SpriteMaterial, "Pounce");
            _dark = pen.Add("Dark", shapes.Vignette, ViewOrder.Dim);
            _dark.color = Color.clear;
            _reach = pen.Add("Reach", art.PounceReach, ViewOrder.Reach);
            SpritePen.Fade(_reach, ReachAlpha);
            _ring = pen.Add("Ready", art.PounceRing, ViewOrder.Ball + 1);
            _contactPaw = pen.Add("Contact", art.PouncePaw, ViewOrder.Arrow + 1);
            _lead = AddShaft(pen, "ArrowLead", art.ArrowShaft);
            _shaft = AddShaft(pen, "ArrowShaft", art.ArrowShaft);
            _head = pen.Add("ArrowHead", art.ArrowHead, ViewOrder.Arrow);
            _landing = pen.Add("Landing", art.ArrowLanding, ViewOrder.Arrow);
        }

        /// <summary>지금 화살이 보이는가.</summary>
        public bool IsArrowShown => _head.gameObject.activeSelf;

        public void Draw(in PlayPose pose, Vector2 feet, Vector2 shownBall, float seconds)
        {
            DrawDark(seconds);
            Stroke stroke = _play.Session.Stroke;
            bool isReady = _play.Session.IsRolling && stroke.CanPounce;
            bool isHolding = _play.Session.IsRolling && _play.IsPouncing;
            SpritePen.Show(_reach, isReady || isHolding);
            _reach.transform.localPosition = feet;
            SpritePen.Show(_ring, isReady);
            float pulse = 1f + RingPulse * (1f + Mathf.Sin(Time.unscaledTime * RingPulseSpeed));
            SpritePen.Put(_ring.transform, shownBall, pulse);

            bool hasTrack = _play.HasPounceTrack;
            bool isBat = isHolding && _play.Pounce.Kind == PounceKind.Bat;
            SpritePen.Show(_contactPaw, hasTrack);
            if (hasTrack) SpritePen.Put(_contactPaw.transform, At(_play.PounceTrack, 0), ContactPawScale);
            if (isBat && hasTrack) DrawTrack(shownBall);
            else if (isBat) DrawWaiting(shownBall);
            else HideArrow();
        }

        private static SpriteRenderer AddShaft(SpritePen pen, string name, Sprite sprite)
        {
            SpriteRenderer shaft = pen.Add(name, sprite, ViewOrder.Arrow);
            shaft.drawMode = SpriteDrawMode.Sliced;
            return shaft;
        }

        private void DrawDark(float seconds)
        {
            float target = _play.TimeScale < 1f || _play.IsHitStopped ? DarkAlpha : 0f;
            _darkness = Mathf.MoveTowards(_darkness, target, seconds / DarkTime * DarkAlpha);
            SpritePen.Show(_dark, _darkness > 0f);
            if (_darkness <= 0f) return;
            _dark.color = ShapePalette.Fade(ShapePalette.Ink, _darkness);
            float height = 2f * _camera.orthographicSize * DarkMargin;
            _dark.transform.position = (Vector2)_camera.transform.position;
            _dark.transform.localScale = new Vector3(height * _camera.aspect, height, 1f);
        }

        // 3 u 까지, 벽을 만나면 거기까지. 그 안에서 내려앉으면 그 자리에 고리를 둔다.
        private void DrawTrack(Vector2 ball)
        {
            BallTrack track = _play.PounceTrack;
            Vector2 contact = At(track, 0);
            Vector2 tip = contact;
            float length = 0f;
            int landing = -1;
            for (int tick = 1; tick <= track.LastTick && length < ArrowLength; tick++)
            {
                Vector2 place = At(track, tick);
                length += Vector2.Distance(tip, place);
                tip = place;
                if (landing < 0 && track[tick].AirTicks == 0) landing = tick;
                if (track[tick].Touch != BallTouch.None) break;
            }

            PutShaft(_lead, ball, contact, LeadAlpha);
            PutArrow(contact, tip, 1f);
            SpritePen.Show(_landing, landing >= 0);
            if (landing >= 0) SpritePen.Put(_landing.transform, At(track, landing));
        }

        // 아직 안 닿는다. 고른 방향만 공에서 짧고 옅게 보인다.
        private void DrawWaiting(Vector2 ball)
        {
            _play.Pounce.GetDirection(out double x, out double y);
            SpritePen.Show(_lead, false);
            SpritePen.Show(_landing, false);
            PutArrow(ball, ball + new Vector2((float)x, (float)y) * WaitingArrow, WaitingAlpha);
        }

        private void HideArrow()
        {
            SpritePen.Show(_lead, false);
            SpritePen.Show(_shaft, false);
            SpritePen.Show(_head, false);
            SpritePen.Show(_landing, false);
        }

        private void PutArrow(Vector2 from, Vector2 to, float alpha)
        {
            PutShaft(_shaft, from, to, alpha);
            Vector2 along = to - from;
            SpritePen.Show(_head, along != Vector2.zero);
            SpritePen.Put(_head.transform, to);
            SpritePen.Turn(_head.transform, along);
            SpritePen.Fade(_head, alpha);
        }

        private static void PutShaft(SpriteRenderer shaft, Vector2 from, Vector2 to, float alpha)
        {
            Vector2 along = to - from;
            float length = along.magnitude;
            SpritePen.Show(shaft, length >= LeastShaft);
            if (length < LeastShaft) return;
            shaft.size = new Vector2(length, ShaftHeight);
            shaft.transform.localPosition = from;
            SpritePen.Turn(shaft.transform, along);
            SpritePen.Fade(shaft, alpha);
        }

        private static Vector2 At(BallTrack track, int tick)
        {
            ref readonly BallState ball = ref track[tick];
            return new Vector2((float)ball.X, (float)ball.Y);
        }
    }
}
