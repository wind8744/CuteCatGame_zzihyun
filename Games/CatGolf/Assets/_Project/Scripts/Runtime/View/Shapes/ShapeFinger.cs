using UnityEngine;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.View
{
    /// <summary>손가락을 도형으로 그린다: 처음 댄 자리의 고리와 거기서 손가락까지의 줄. 고리 안에서 떼면 취소(톡)나 잡기(덮치기)다.</summary>
    internal sealed class ShapeFinger
    {
        private const float FingerSize = 0.8f;
        private const float LineWidth = 0.1f;

        private readonly SpriteRenderer _origin;
        private readonly SpriteRenderer _finger;
        private readonly LineRenderer _line;
        private readonly Camera _camera;
        private readonly float _cancelDistance;

        public ShapeFinger(ShapeSprites shapes, Transform parent, Material material, Camera camera, float cancelDistance)
        {
            _camera = camera;
            _cancelDistance = cancelDistance;
            var pen = new ShapePen(shapes, parent, material, "Finger");
            _line = pen.AddLine("Pull", Color.white, LineWidth, ShapePalette.FingerOrder);
            _origin = pen.Add("Origin", shapes.Ring, Color.white, ShapePalette.FingerOrder);
            _finger = pen.Add("Tip", shapes.Disc, Color.white, ShapePalette.FingerOrder + 1);
            _line.positionCount = 2;
        }

        public void Draw(HoleRunner runner, AimPad pad)
        {
            HolePlay play = runner.Play;
            bool isShown = play.IsHeld && pad.IsHeld;
            ShapePen.Show(_line, isShown);
            ShapePen.Show(_origin, isShown);
            ShapePen.Show(_finger, isShown);
            if (!isShown) return;

            Vector2 origin = _camera.ScreenToWorldPoint(pad.Origin);
            Vector2 finger = _camera.ScreenToWorldPoint(pad.Point);
            float unitsPerPixel = 2f * _camera.orthographicSize / _camera.pixelHeight;
            ShapePen.Put(_origin.transform, origin, 2f * _cancelDistance * runner.PixelsPerMillimeter * unitsPerPixel);
            ShapePen.Put(_finger.transform, finger, FingerSize);
            _line.SetPosition(0, origin);
            _line.SetPosition(1, finger);
            Color color = play.IsPouncing ? ShapePalette.PaleBand : Color.white;
            _origin.color = ShapePalette.Fade(color, 0.7f);
            _finger.color = ShapePalette.Fade(color, 0.6f);
            _line.startColor = ShapePalette.Fade(color, 0.5f);
            _line.endColor = _line.startColor;
        }
    }
}
