using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 화면의 배치 (허브 §12): 위에 칠판, 가운데 당구대, 아래에 세기 띠. 당구대의 단위(안쪽 폭 = 1)와 화면 픽셀을 서로 바꾼다.
    /// 월드의 단위는 당구대의 단위 그대로고 왼아래가 원점이다. 카메라가 이 배치에 맞춘다.
    /// </summary>
    public sealed class TableLayout
    {
        /// <summary>위의 칠판과 아래의 띠 (pt).</summary>
        public const float BoardHeight = 84f;
        public const float BandHeight = 76f;

        // 안쪽 폭 = min(화면 폭 ÷ 1.24, 남은 높이 ÷ 1.95). 1.95 는 길이 1.65 에 위아래로 고양이가 앉을 0.15 씩이다.
        private const float SideShare = 1.24f;
        private const float SeatRoom = 0.15f;

        private const float BandMargin = 20f;
        private const float WidestBand = 360f;
        private const float KnobSize = 52f;

        private Vector2 _origin;

        public Vector2 Screen { get; private set; }
        public Rect Safe { get; private set; }
        public float PixelsPerPoint { get; private set; }

        /// <summary>당구대 안쪽 폭의 픽셀 수.</summary>
        public float PixelsPerUnit { get; private set; }

        /// <summary>띠의 자리 (픽셀).</summary>
        public Rect Band { get; private set; }

        /// <summary>띠의 폭과, 손잡이가 끝에서 끝까지 가는 길이 (pt). 이만큼 당기면 가장 세다.</summary>
        public float BandWidth { get; private set; }
        public float FullPull => BandWidth - KnobSize;

        /// <summary>왼손의 띠: 손잡이가 오른쪽 끝에 있고 왼쪽으로 당긴다 (허브 §16).</summary>
        public bool IsLeftHanded { get; set; }

        /// <summary>당기는 쪽. 오른쪽이면 1, 왼쪽이면 -1 이다.</summary>
        public float PullSign => IsLeftHanded ? -1f : 1f;

        /// <summary>띠를 쥐는 자리의 위 끝 (픽셀). 이보다 아래에서 누르면 당기기다.</summary>
        public float BandTop { get; private set; }

        /// <param name="screen">화면의 크기 (픽셀).</param>
        /// <param name="safe">안전 영역 (픽셀, 왼아래에서).</param>
        public void Arrange(Vector2 screen, Rect safe, float pixelsPerPoint, PoolTable table)
        {
            Screen = screen;
            Safe = safe;
            PixelsPerPoint = pixelsPerPoint;
            float bottom = safe.yMin + BandHeight * pixelsPerPoint;
            float top = safe.yMax - BoardHeight * pixelsPerPoint;
            var width = (float)table.Width;
            var length = (float)table.Length;
            PixelsPerUnit = Mathf.Min(safe.width / (SideShare * width), (top - bottom) / (length + 2f * SeatRoom));
            _origin = new Vector2(safe.center.x - width * 0.5f * PixelsPerUnit, (top + bottom - length * PixelsPerUnit) * 0.5f);
            BandWidth = Mathf.Min(WidestBand, safe.width / pixelsPerPoint - 2f * BandMargin);
            Band = new Rect(safe.center.x - BandWidth * 0.5f * pixelsPerPoint, safe.yMin, BandWidth * pixelsPerPoint, BandHeight * pixelsPerPoint);
            BandTop = bottom;
        }

        /// <summary>그 세기로 당긴 손잡이의 한가운데 (픽셀).</summary>
        public Vector2 KnobAt(float power)
        {
            return Band.center + Vector2.right * (FullPull * PullSign * (power - 0.5f) * PixelsPerPoint);
        }

        public Vector2 ToTable(Vector2 pixel)
        {
            return (pixel - _origin) / PixelsPerUnit;
        }

        public Vector2 ToPixel(double x, double y)
        {
            return _origin + new Vector2((float)x, (float)y) * PixelsPerUnit;
        }

        /// <summary>당구대가 배치한 자리에 오게 카메라를 놓는다.</summary>
        public void Frame(Camera camera)
        {
            Transform eye = camera.transform;
            Vector2 middle = ToTable(Screen * 0.5f);
            eye.position = new Vector3(middle.x, middle.y, eye.position.z);
            camera.orthographicSize = Screen.y * 0.5f / PixelsPerUnit;
        }
    }
}
