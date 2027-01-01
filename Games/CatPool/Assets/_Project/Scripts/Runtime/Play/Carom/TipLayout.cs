using UnityEngine;
using CatGames.CatPool.Data;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 당점의 자리 (M2 §5.4): 띠의 먼 쪽 끝의 흰 공과, 누르는 동안 띠 자리에 서는 큰 공. 손과 그림과 글이 이것 하나를 본다. 왼손이면 띠와 함께 뒤집힌다.
    /// 자리는 화면 픽셀이다.
    /// </summary>
    public sealed class TipLayout
    {
        // 큰 공에서 당점의 끝이 있는 데 (그림의 반지름의 몫). 규칙의 끝은 반지름의 절반이지만 그대로 그리면 작은 폰에서 점이 안 갈린다.
        private const float EdgeShare = 0.74f;

        private readonly CaromFeelAsset _feel;
        private readonly TableLayout _layout;

        public TipLayout(CaromFeelAsset feel, TableLayout layout)
        {
            _feel = feel;
            _layout = layout;
        }

        /// <summary>당점 단추의 한가운데.</summary>
        public Vector2 Button => new Vector2(FarEnd + _layout.PullSign * (_feel.TipRoom - _feel.TipButton * 0.5f) * _layout.PixelsPerPoint, _layout.Band.center.y);

        /// <summary>큰 공의 한가운데. 단추를 쥔 손가락과 손에 가리지 않게 띠의 손잡이 쪽에 선다.</summary>
        public Vector2 BigBall => _layout.Band.center;

        /// <summary>단추와 큰 공의 반지름 (픽셀).</summary>
        public float ButtonRadius => _feel.TipButton * 0.5f * _layout.PixelsPerPoint;
        public float BigRadius => _feel.BigBall * 0.5f * _layout.PixelsPerPoint;

        /// <summary>손가락이 가운데에서 끝까지 가는 길이 (픽셀).</summary>
        public float Travel => _feel.TipTravel * _layout.PixelsPerPoint;

        /// <summary>가운데에서 당점의 끝까지 (픽셀).</summary>
        public float EdgeOf(float radius) => radius * EdgeShare;

        /// <summary>한 낱말의 한가운데: 큰 공에서 단추의 반대쪽.</summary>
        public Vector2 Word => BigBall - Vector2.right * (_layout.PullSign * (BigRadius + (_layout.Band.width * 0.5f - BigRadius) * 0.5f));

        /// <summary>띠 높이에서 누른 그 자리가 당점 단추인가. 단추와 띠 사이의 틈은 반씩 나눠 갖는다.</summary>
        public bool IsOnButton(Vector2 point)
        {
            float gap = (_feel.TipRoom - _feel.TipButton) * 0.5f * _layout.PixelsPerPoint;
            return (point.x - FarEnd) * _layout.PullSign >= gap;
        }

        /// <summary>열린 큰 공의 위인가. 손가락만 한 여유를 더 준다.</summary>
        public bool IsOnBigBall(Vector2 point)
        {
            const float Around = 8f;
            return (point - BigBall).magnitude <= BigRadius + Around * _layout.PixelsPerPoint;
        }

        // 띠에서 앞발이 가는 쪽의 끝
        private float FarEnd => _layout.Band.center.x + _layout.PullSign * _layout.Band.width * 0.5f;
    }
}
