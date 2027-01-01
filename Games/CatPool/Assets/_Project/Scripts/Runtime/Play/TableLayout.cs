using UnityEngine;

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

        /// <summary>띠에서 눈에 보이는 홈의 높이 (pt).</summary>
        public const float TrackHeight = 34f;

        // 안쪽 폭 = min(화면 폭 ÷ 1.24, 남은 높이 ÷ 1.95). 1.95 는 길이 1.65 에 위아래로 고양이가 앉을 0.15 씩이다.
        private const float SideShare = 1.24f;
        private const float SeatRoom = 0.15f;

        private const float BandMargin = 20f;
        private const float WidestBand = 360f;
        private const float KnobSize = 52f;

        private Vector2 _origin;
        private float _farRoom;

        public Vector2 Screen { get; private set; }
        public Rect Safe { get; private set; }
        public float PixelsPerPoint { get; private set; }

        /// <summary>당구대 안쪽 폭의 픽셀 수.</summary>
        public float PixelsPerUnit { get; private set; }

        /// <summary>띠의 자리 (픽셀). 먼 쪽을 비웠으면 그만큼 손잡이 쪽으로 치우친다.</summary>
        public Rect Band => new Rect(Safe.center.x - (BandWidth + PullSign * _farRoom) * 0.5f * PixelsPerPoint, Safe.yMin, BandWidth * PixelsPerPoint, BandHeight * PixelsPerPoint);

        /// <summary>띠의 폭과, 손잡이가 끝에서 끝까지 가는 길이 (pt). 이만큼 당기면 가장 세다.</summary>
        public float BandWidth { get; private set; }
        public float FullPull => BandWidth - KnobSize;

        /// <summary>왼손의 띠: 손잡이가 오른쪽 끝에 있고 왼쪽으로 당긴다 (허브 §16).</summary>
        public bool IsLeftHanded { get; set; }

        /// <summary>당기는 쪽. 오른쪽이면 1, 왼쪽이면 -1 이다.</summary>
        public float PullSign => IsLeftHanded ? -1f : 1f;

        /// <summary>띠를 쥐는 자리의 위 끝 (픽셀). 이보다 아래에서 누르면 당기기다.</summary>
        public float BandTop { get; private set; }

        /// <summary>당기던 손가락이 이보다 위로 가면 띠를 벗어난 것이다 (픽셀).</summary>
        /// <param name="distance">보이는 띠에서 벗어날 수 있는 거리 (pt).</param>
        public float StrayTop(float distance) => Band.center.y + (TrackHeight * 0.5f + distance) * PixelsPerPoint;

        /// <summary>이보다 아래로 가면 띠를 벗어난 것이다 (픽셀). 폰의 띠 아래에는 그만한 자리가 없어, 홈 막대 자리의 절반까지 내려가도 벗어난 것이다.</summary>
        public float StrayBottom(float distance) => Mathf.Max(Band.center.y - (TrackHeight * 0.5f + distance) * PixelsPerPoint, Safe.yMin * 0.5f);

        /// <param name="screen">화면의 크기 (픽셀).</param>
        /// <param name="safe">안전 영역 (픽셀, 왼아래에서).</param>
        /// <param name="farRoom">띠의 먼 쪽 끝 (당기면 손잡이가 가는 쪽) 에 비울 길이 (pt). 띠가 그만큼 짧아진다.</param>
        public void Arrange(Vector2 screen, Rect safe, float pixelsPerPoint, TablePlan plan, float farRoom = 0f)
        {
            Screen = screen;
            Safe = safe;
            PixelsPerPoint = pixelsPerPoint;
            float bottom = safe.yMin + BandHeight * pixelsPerPoint;
            float top = safe.yMax - BoardHeight * pixelsPerPoint;
            var width = (float)plan.Width;
            var length = (float)plan.Length;
            PixelsPerUnit = Mathf.Min(safe.width / (SideShare * width), (top - bottom) / (length + 2f * SeatRoom));
            _origin = new Vector2(safe.center.x - width * 0.5f * PixelsPerUnit, (top + bottom - length * PixelsPerUnit) * 0.5f);
            _farRoom = farRoom;
            BandWidth = Mathf.Min(WidestBand, safe.width / pixelsPerPoint - 2f * BandMargin) - farRoom;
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
