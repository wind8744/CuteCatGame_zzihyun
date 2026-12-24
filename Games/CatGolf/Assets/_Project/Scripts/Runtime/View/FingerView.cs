using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 손가락의 그림: 처음 댄 자리의 고리와 거기서 손가락까지의 줄. 고리 안에서 떼면 취소(톡)나 잡기(덮치기)다.
    /// 안내 손도 여기서 그린다 (GuideCoach 가 때를 정한다): 누르고, 당기고, 뗀다. 잡기는 당기지 않고 그대로 뗀다. 당길 길은 내내 옅은 화살로 깔려 있어 멈춘 그림으로도 당기기로 읽힌다.
    /// </summary>
    internal sealed class FingerView
    {
        private const float FingerAlpha = 0.85f;
        private const float GuideAlpha = 0.95f;
        private const float LineHeight = 0.16f;
        private const float LeastLine = 0.2f;

        // 안내의 한 바퀴 (초): 내려와 누른다, 당긴다, 잠깐 둔다, 떼고 물러난다
        private const float PressTime = 0.16f;
        private const float PullTime = 0.5f;
        private const float RestTime = 0.2f;
        private const float LiftTime = 0.34f;
        private const float LiftedScale = 1.25f;
        private const float LetGoScale = 1.5f;
        private const float LetGoPart = 0.6f;

        private const float TrackAlpha = 0.5f;
        private const float TrackHeadScale = 0.8f;
        private const float TrackBeyond = 0.3f;

        private readonly SpriteRenderer _origin;
        private readonly SpriteRenderer _knob;
        private readonly SpriteRenderer _line;
        private readonly SpriteRenderer _hand;
        private readonly SpriteRenderer _track;
        private readonly SpriteRenderer _trackHead;
        private readonly Camera _camera;
        private readonly float _cancelDistance;
        private float _guideTime;

        public FingerView(PlayArtAsset art, Transform parent, Camera camera, float cancelDistance)
        {
            _camera = camera;
            _cancelDistance = cancelDistance;
            var pen = new SpritePen(parent, art.SpriteMaterial, "Finger");
            _track = AddLine(pen, "GuideTrack", art.PullLine);
            _trackHead = pen.Add("GuideTrackHead", art.ArrowHead, ViewOrder.Finger);
            SpritePen.Fade(_trackHead, TrackAlpha);
            _line = AddLine(pen, "Line", art.PullLine);
            _line.sortingOrder = ViewOrder.Finger + 1;
            _origin = pen.Add("Origin", art.PullOrigin, ViewOrder.Finger + 1);
            _knob = pen.Add("Knob", art.PullKnob, ViewOrder.Finger + 2);
            _hand = pen.Add("GuideHand", art.GuideHand, ViewOrder.Finger + 3);
        }

        /// <summary>안내 손이 보이는가.</summary>
        public bool IsGuideShown => _hand.gameObject.activeSelf;

        /// <summary>당김 줄이 보이는가.</summary>
        public bool IsLineShown => _line.gameObject.activeSelf;

        /// <summary>안내 손의 손가락 끝 (u).</summary>
        public Vector2 GuideTip => _hand.transform.localPosition;

        public void Draw(HoleRunner runner, AimPad pad, in PullGuide guide, float seconds)
        {
            HolePlay play = runner.Play;
            bool isHeld = play.IsHeld && pad.IsHeld;
            bool isPulled = isHeld && play.Gesture.IsPulled(play.Gesture.Pull);
            bool isGuided = guide.IsShown && !isPulled;
            SpritePen.Show(_origin, isHeld || isGuided);
            SpritePen.Show(_knob, isHeld || isGuided);
            SpritePen.Show(_hand, isGuided);
            SpritePen.Show(_track, isGuided && !guide.IsStill);
            SpritePen.Show(_trackHead, isGuided && !guide.IsStill);
            if (!isGuided) _guideTime = 0f;
            float originSize = OriginScale(runner);
            if (isGuided)
            {
                // 이미 눌렀으면 그 손가락에서 이어 당겨 보인다
                Vector2 from = isHeld ? (Vector2)_camera.ScreenToWorldPoint(pad.Origin) : guide.From;
                DrawGuide(from, guide.Pull, originSize, seconds);
            }
            else if (isHeld)
            {
                Put(_camera.ScreenToWorldPoint(pad.Origin), _camera.ScreenToWorldPoint(pad.Point), originSize, 1f, FingerAlpha);
            }
            else
            {
                SpritePen.Show(_line, false);
            }
        }

        private static SpriteRenderer AddLine(SpritePen pen, string name, Sprite sprite)
        {
            SpriteRenderer line = pen.Add(name, sprite, ViewOrder.Finger);
            line.drawMode = SpriteDrawMode.Sliced;
            return line;
        }

        private void DrawGuide(Vector2 from, Vector2 pull, float originSize, float seconds)
        {
            const float Cycle = PressTime + PullTime + RestTime + LiftTime;
            _guideTime = (_guideTime + seconds) % Cycle;
            float pressed = Mathf.Clamp01(_guideTime / PressTime);
            float pulled = Mathf.SmoothStep(0f, 1f, (_guideTime - PressTime) / PullTime);
            float lifted = Mathf.Clamp01((_guideTime - PressTime - PullTime - RestTime) / LiftTime);

            Vector2 end = from + pull;
            Stretch(_track, from, end, TrackAlpha);
            SpritePen.Put(_trackHead.transform, end + pull.normalized * TrackBeyond, TrackHeadScale);
            SpritePen.Turn(_trackHead.transform, pull);

            // 손바닥은 당길 길의 반대쪽에 둔다: 처음 누른 때에도 갈 길이 손에 가리지 않는다
            _hand.flipX = pull.x > 0f;

            // 떼면 손가락 자국이 먼저 퍼지며 사라지고, 손이 들리며 물러난다
            Vector2 finger = from + pull * pulled;
            float letGo = Mathf.Clamp01(lifted / LetGoPart);
            Put(from, finger, originSize, Mathf.Lerp(1f, LetGoScale, letGo), GuideAlpha * (1f - letGo));
            SpritePen.Fade(_knob, GuideAlpha * (pressed < 1f ? 0f : 1f - letGo));
            SpritePen.Fade(_origin, GuideAlpha);
            SpritePen.Put(_hand.transform, finger, Mathf.Lerp(LiftedScale, 1f, pressed) * Mathf.Lerp(1f, LiftedScale, lifted));
            SpritePen.Fade(_hand, GuideAlpha * pressed * (1f - lifted * lifted));
        }

        private void Put(Vector2 origin, Vector2 finger, float originSize, float knobSize, float alpha)
        {
            SpritePen.Put(_origin.transform, origin, originSize);
            SpritePen.Put(_knob.transform, finger, knobSize);
            SpritePen.Fade(_origin, alpha);
            SpritePen.Fade(_knob, alpha);
            Stretch(_line, origin, finger, alpha);
        }

        private static void Stretch(SpriteRenderer line, Vector2 from, Vector2 to, float alpha)
        {
            Vector2 along = to - from;
            float length = along.magnitude;
            SpritePen.Show(line, length >= LeastLine);
            if (length < LeastLine) return;
            line.size = new Vector2(length, LineHeight);
            line.transform.localPosition = (from + to) * 0.5f;
            SpritePen.Turn(line.transform, along);
            SpritePen.Fade(line, alpha);
        }

        // 고리의 크기는 취소가 되는 거리 그대로다
        private float OriginScale(HoleRunner runner)
        {
            float unitsPerPixel = 2f * _camera.orthographicSize / _camera.pixelHeight;
            return 2f * _cancelDistance * runner.PixelsPerMillimeter * unitsPerPixel / _origin.sprite.bounds.size.x;
        }
    }
}
