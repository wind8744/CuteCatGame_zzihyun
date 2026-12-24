using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 덮칠 때의 표시 (허브 §6.4, §12): 가장자리의 어둠, 닿는 테두리, 덮칠 수 있는 공을 두른 고리, 그리고 화살.
    /// 공은 발이 닿을 때까지 더 구르므로 화살은 조금 앞의 맞는 자리(발바닥)에서 나간다. 공에서 거기까지를 흰 점이 잇는다.
    /// 화살촉 뒤의 옅어지는 점은 공이 거기서 서지 않고 더 간다는 뜻이다.
    /// </summary>
    internal sealed class PounceView
    {
        private const float DarkAlpha = 0.55f;
        private const float DarkTime = 0.12f;
        private const float DarkMargin = 1.3f;
        private const float WaitingArrow = 0.9f;
        private const float WaitingAlpha = 0.55f;
        private const float LeastShaft = 0.08f;
        private const float ContactPawScale = 0.72f;
        private const float LandingScale = 0.8f;
        private const float LeadScale = 0.8f;
        private const float TailScale = 1.05f;
        private const float TailShrink = 0.14f;
        private const float TailAlpha = 0.85f;
        private const float TailFade = 0.27f;
        private const float RingPulse = 0.07f;
        private const float RingPulseSpeed = 9f;
        private const float ReachAlpha = 0.55f;
        private const float ShaftHeight = 0.24f;

        // 좁은 데서는 촉을 줄여 길보다 앞서지 않게 한다
        private const float HeadLength = ArrowMarks.HeadLength;
        private const float LeastHead = 0.6f;

        private readonly HolePlay _play;
        private readonly Camera _camera;
        private readonly ArrowMarks _marks;
        private readonly NeighborMask _mask;
        private readonly SpriteRenderer _dark;
        private readonly SpriteRenderer _reach;
        private readonly SpriteRenderer _ring;
        private readonly SpriteRenderer _contactPaw;
        private readonly SpriteRenderer[] _leads;
        private readonly SpriteRenderer[] _tails;
        private readonly SpriteRenderer _shaft;
        private readonly SpriteRenderer _head;
        private readonly SpriteRenderer _landing;
        private float _darkness;

        /// <param name="mask">닿는 테두리를 가리는 이웃 고양이들.</param>
        public PounceView(PlayArtAsset art, Sprite dark, Transform parent, HolePlay play, Camera camera, NeighborMask mask)
        {
            _mask = mask;
            _play = play;
            _camera = camera;
            _marks = new ArrowMarks(play.Field);
            var pen = new SpritePen(parent, art.SpriteMaterial, "Pounce");
            _dark = pen.Add("Dark", dark, ViewOrder.Dim);
            _dark.color = Ink;
            SpritePen.Show(_dark, false);
            _reach = pen.Add("Reach", art.PounceReach, ViewOrder.Reach);
            SpritePen.Fade(_reach, ReachAlpha);
            _reach.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            _ring = pen.Add("Ready", art.PounceRing, ViewOrder.Ring);
            _contactPaw = pen.Add("Contact", art.PouncePaw, ViewOrder.Arrow + 1);
            _leads = pen.AddMany("Lead", art.AimDot, ViewOrder.Arrow, ArrowMarks.MostLeads);
            _tails = pen.AddMany("Tail", art.AimDot, ViewOrder.Arrow, ArrowMarks.MostTails);
            for (int i = 0; i < _tails.Length; i++) SpritePen.Fade(_tails[i], TailAlpha - TailFade * i);
            _shaft = pen.Add("ArrowShaft", art.ArrowShaft, ViewOrder.Arrow);
            _shaft.drawMode = SpriteDrawMode.Sliced;
            _head = pen.Add("ArrowHead", art.ArrowHead, ViewOrder.Arrow);
            _landing = pen.Add("Landing", art.ArrowLanding, ViewOrder.Arrow + 1);
        }

        private static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);

        /// <summary>지금 화살이 보이는가.</summary>
        public bool IsArrowShown => _head.gameObject.activeSelf;

        /// <summary>화살대가 시작하는 자리 (u).</summary>
        public Vector2 ArrowStart => _shaft.transform.localPosition;

        /// <summary>내려앉을 자리의 고리가 보이는가.</summary>
        public bool IsLandingShown => _landing.gameObject.activeSelf;

        /// <summary>덮칠 수 있다는 고리가 공을 두르고 있는가.</summary>
        public bool IsRingShown => _ring.gameObject.activeSelf;

        public void Draw(in PlayPose pose, Vector2 feet, Vector2 shownBall, float seconds)
        {
            DrawDark(seconds);
            Stroke stroke = _play.Session.Stroke;
            bool isReady = _play.Session.IsRolling && stroke.CanPounce;
            bool isHolding = _play.Session.IsRolling && _play.IsPouncing;
            SpritePen.Show(_reach, isReady || isHolding);
            _mask.Draw(isReady || isHolding);
            _reach.transform.localPosition = feet;
            SpritePen.Show(_ring, isReady);
            float pulse = 1f + RingPulse * (1f + Mathf.Sin(Time.unscaledTime * RingPulseSpeed));
            SpritePen.Put(_ring.transform, shownBall, pulse);

            bool hasTrack = _play.HasPounceTrack;
            bool isBat = isHolding && _play.Pounce.Kind == PounceKind.Bat;
            DrawContact(hasTrack, stroke, shownBall);
            if (isBat && hasTrack) DrawTrack();
            else if (isBat) DrawWaiting(shownBall);
            else HideArrow();
        }

        private void DrawDark(float seconds)
        {
            float target = _play.IsTense ? DarkAlpha : 0f;
            _darkness = Mathf.MoveTowards(_darkness, target, seconds / DarkTime * DarkAlpha);
            SpritePen.Show(_dark, _darkness > 0f);
            if (_darkness <= 0f) return;
            SpritePen.Fade(_dark, _darkness);
            float height = 2f * _camera.orthographicSize * DarkMargin;
            _dark.transform.position = (Vector2)_camera.transform.position;
            _dark.transform.localScale = new Vector3(height * _camera.aspect, height, 1f);
        }

        // 잡기에도 보인다: 공이 설 자리가 그 발바닥이다
        private void DrawContact(bool isShown, Stroke stroke, Vector2 ball)
        {
            SpritePen.Show(_contactPaw, isShown);
            int count = 0;
            if (isShown)
            {
                _marks.ReadContact(stroke, _play.PounceTrack, ball);
                SpritePen.Put(_contactPaw.transform, _marks.Contact, ContactPawScale);
                count = _marks.LeadCount;
            }

            for (int i = 0; i < _leads.Length; i++)
            {
                SpritePen.Show(_leads[i], i < count);
                if (i < count) SpritePen.Put(_leads[i].transform, _marks.Lead(i), LeadScale);
            }
        }

        private void DrawTrack()
        {
            _marks.ReadArrow(_play.PounceTrack);
            PutArrow(_marks.Contact, _marks.Tip, 1f);
            for (int i = 0; i < _tails.Length; i++)
            {
                SpritePen.Show(_tails[i], i < _marks.TailCount);
                if (i < _marks.TailCount) SpritePen.Put(_tails[i].transform, _marks.Tail(i), TailScale - TailShrink * i);
            }

            SpritePen.Show(_landing, _marks.HasLanding);
            if (_marks.HasLanding) SpritePen.Put(_landing.transform, _marks.Landing, LandingScale);
        }

        // 아직 안 닿는다. 고른 방향만 공에서 짧고 옅게 보인다.
        private void DrawWaiting(Vector2 ball)
        {
            HideArrow();
            _play.Pounce.GetDirection(out double x, out double y);
            PutArrow(ball, ball + new Vector2((float)x, (float)y) * (WaitingArrow + HeadLength), WaitingAlpha);
        }

        private void HideArrow()
        {
            for (int i = 0; i < _tails.Length; i++) SpritePen.Show(_tails[i], false);
            SpritePen.Show(_shaft, false);
            SpritePen.Show(_head, false);
            SpritePen.Show(_landing, false);
        }

        // 화살촉의 끝이 to 에 온다
        private void PutArrow(Vector2 from, Vector2 to, float alpha)
        {
            Vector2 along = to - from;
            float length = along.magnitude;
            float headScale = Mathf.Clamp(length / HeadLength, LeastHead, 1f);
            float shaft = Mathf.Max(0f, length - HeadLength * headScale);
            SpritePen.Show(_head, length > 0f);
            SpritePen.Show(_shaft, shaft >= LeastShaft);
            _shaft.transform.localPosition = from;
            if (length <= 0f) return;
            SpritePen.Put(_head.transform, from + along * (shaft / length), headScale);
            SpritePen.Turn(_head.transform, along);
            SpritePen.Fade(_head, alpha);
            _shaft.size = new Vector2(shaft, ShaftHeight);
            SpritePen.Turn(_shaft.transform, along);
            SpritePen.Fade(_shaft, alpha);
        }
    }
}
