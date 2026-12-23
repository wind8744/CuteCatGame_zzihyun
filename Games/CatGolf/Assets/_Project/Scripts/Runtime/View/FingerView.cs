using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 손가락의 그림: 처음 댄 자리의 고리와 거기서 손가락까지의 줄. 고리 안에서 떼면 취소(톡)나 잡기(덮치기)다.
    /// 안내 손도 여기서 그린다: 같은 고리와 줄을 손 하나가 당겨 보인다 (처음 두 홀, 배울 때까지).
    /// </summary>
    internal sealed class FingerView
    {
        private const float FingerAlpha = 0.85f;
        private const float GuideAlpha = 0.95f;
        private const float GuideTime = 1.5f;
        private const float GuidePullPart = 0.55f;
        private const float GuideHoldPart = 0.85f;
        private const float LineHeight = 0.16f;
        private const float LeastLine = 0.2f;

        private readonly SpriteRenderer _origin;
        private readonly SpriteRenderer _knob;
        private readonly SpriteRenderer _line;
        private readonly SpriteRenderer _hand;
        private readonly Camera _camera;
        private readonly float _cancelDistance;
        private float _guideTime;

        public FingerView(PlayArtAsset art, Transform parent, Camera camera, float cancelDistance)
        {
            _camera = camera;
            _cancelDistance = cancelDistance;
            var pen = new SpritePen(parent, art.SpriteMaterial, "Finger");
            _line = pen.Add("Line", art.PullLine, ViewOrder.Finger);
            _line.drawMode = SpriteDrawMode.Sliced;
            _origin = pen.Add("Origin", art.PullOrigin, ViewOrder.Finger);
            _knob = pen.Add("Knob", art.PullKnob, ViewOrder.Finger + 1);
            _hand = pen.Add("GuideHand", art.GuideHand, ViewOrder.Finger + 2);
        }

        /// <summary>안내 손이 보이는가.</summary>
        public bool IsGuideShown => _hand.gameObject.activeSelf;

        public void Draw(HoleRunner runner, AimPad pad, in PullGuide guide, float seconds)
        {
            HolePlay play = runner.Play;
            bool isHeld = play.IsHeld && pad.IsHeld;
            bool isPulled = isHeld && play.Gesture.IsPulled(play.Gesture.Pull);
            bool isGuided = guide.IsShown && !isPulled;
            SpritePen.Show(_origin, isHeld || isGuided);
            SpritePen.Show(_knob, isHeld || isGuided);
            SpritePen.Show(_hand, isGuided);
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
                Put(_camera.ScreenToWorldPoint(pad.Origin), _camera.ScreenToWorldPoint(pad.Point), originSize, FingerAlpha);
            }
            else
            {
                SpritePen.Show(_line, false);
            }
        }

        // 대고, 당기고, 잠깐 두었다가, 뗀다
        private void DrawGuide(Vector2 from, Vector2 pull, float originSize, float seconds)
        {
            _guideTime = (_guideTime + seconds / GuideTime) % 1f;
            float pulled = Mathf.SmoothStep(0f, 1f, _guideTime / GuidePullPart);
            float alpha = GuideAlpha * (_guideTime > GuideHoldPart ? 1f - (_guideTime - GuideHoldPart) / (1f - GuideHoldPart) : 1f);
            Vector2 finger = from + pull * pulled;
            Put(from, finger, originSize, alpha);
            SpritePen.Put(_hand.transform, finger);
            SpritePen.Fade(_hand, alpha);
        }

        private void Put(Vector2 origin, Vector2 finger, float originSize, float alpha)
        {
            SpritePen.Put(_origin.transform, origin, originSize);
            SpritePen.Put(_knob.transform, finger);
            SpritePen.Fade(_origin, alpha);
            SpritePen.Fade(_knob, alpha);
            Vector2 along = finger - origin;
            float length = along.magnitude;
            SpritePen.Show(_line, length >= LeastLine);
            if (length < LeastLine) return;
            _line.size = new Vector2(length, LineHeight);
            _line.transform.localPosition = (origin + finger) * 0.5f;
            SpritePen.Turn(_line.transform, along);
            SpritePen.Fade(_line, alpha);
        }

        // 고리의 크기는 취소가 되는 거리 그대로다
        private float OriginScale(HoleRunner runner)
        {
            float unitsPerPixel = 2f * _camera.orthographicSize / _camera.pixelHeight;
            return 2f * _cancelDistance * runner.PixelsPerMillimeter * unitsPerPixel / _origin.sprite.bounds.size.x;
        }
    }
}
