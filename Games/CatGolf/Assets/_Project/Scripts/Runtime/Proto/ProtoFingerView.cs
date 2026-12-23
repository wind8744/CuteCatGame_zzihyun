using UnityEngine;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.Proto
{
    /// <summary>임시 판의 손가락 (S1b): 처음 댄 자리의 고리와 거기서 손가락까지의 줄. 고리 안에서 떼면 취소(톡)나 잡기(덮치기)다.</summary>
    internal sealed class ProtoFingerView
    {
        private const float FingerSize = 0.8f;
        private const float LineWidth = 0.1f;

        private readonly SpriteRenderer _origin;
        private readonly SpriteRenderer _finger;
        private readonly LineRenderer _line;
        private readonly Camera _camera;
        private readonly float _cancelDistance;

        public ProtoFingerView(ProtoShapes shapes, Transform parent, Material material, Camera camera, float cancelDistance)
        {
            _camera = camera;
            _cancelDistance = cancelDistance;
            var pen = new ProtoPen(shapes, parent, material, "Finger");
            _line = pen.AddLine("Pull", Color.white, LineWidth, ProtoPalette.FingerOrder);
            _origin = pen.Add("Origin", shapes.Ring, Color.white, ProtoPalette.FingerOrder);
            _finger = pen.Add("Tip", shapes.Disc, Color.white, ProtoPalette.FingerOrder + 1);
            _line.positionCount = 2;
        }

        public void Draw(HoleRunner runner, AimPad pad)
        {
            HolePlay play = runner.Play;
            bool isShown = play.IsHeld && pad.IsHeld;
            ProtoPen.Show(_line, isShown);
            ProtoPen.Show(_origin, isShown);
            ProtoPen.Show(_finger, isShown);
            if (!isShown) return;

            Vector2 origin = _camera.ScreenToWorldPoint(pad.Origin);
            Vector2 finger = _camera.ScreenToWorldPoint(pad.Point);
            float unitsPerPixel = 2f * _camera.orthographicSize / _camera.pixelHeight;
            ProtoPen.Put(_origin.transform, origin, 2f * _cancelDistance * runner.PixelsPerMillimeter * unitsPerPixel);
            ProtoPen.Put(_finger.transform, finger, FingerSize);
            _line.SetPosition(0, origin);
            _line.SetPosition(1, finger);
            Color color = play.IsPouncing ? ProtoPalette.PaleBand : Color.white;
            _origin.color = ProtoPalette.Fade(color, 0.7f);
            _finger.color = ProtoPalette.Fade(color, 0.6f);
            _line.startColor = ProtoPalette.Fade(color, 0.5f);
            _line.endColor = _line.startColor;
        }
    }
}
