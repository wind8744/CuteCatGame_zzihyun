using UnityEngine;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 담장 위의 관중: 참새 여섯 마리 (허브 §12.2). 카메라를 따라 자리를 옮겨 앉고, 큰 사건에 차례로 폴짝 뛴다.
    /// 담장의 자리는 코스에 못 박혀 있고 참새가 돌려 앉는다. 흔들림을 줄이면 낮게 한 번만 뛴다.
    /// </summary>
    internal sealed class SparrowCrowd
    {
        private const int Count = 6;

        // 소수로 흩어, 줄지어 앉은 것처럼 보이지 않게 한다
        private const int Scatter = 37;
        private const int ScatterSteps = 11;

        private readonly ImpactFxAsset _fx;
        private readonly Sprite _sit;
        private readonly Sprite _hop;
        private readonly SpriteRenderer[] _birds = new SpriteRenderer[Count];
        private readonly int[] _seats = new int[Count];
        private readonly float[] _wait = new float[Count];
        private readonly float[] _air = new float[Count];
        private readonly int[] _hopsLeft = new int[Count];
        private readonly float _sideX;

        public SparrowCrowd(Transform parent, MatchArtAsset art, ImpactFxAsset fx, float halfWidth)
        {
            _fx = fx;
            _sit = art.SparrowSit;
            _hop = art.SparrowHop;
            _sideX = halfWidth + fx.SparrowAside;
            for (int i = 0; i < Count; i++)
            {
                _birds[i] = SpriteKit.Place(parent, "Sparrow" + i, _sit, art.SpriteMaterial, Vector2.zero, DrawOrder.Side);
                _seats[i] = int.MinValue;
            }
        }

        /// <summary>흔들림 줄이기를 쓰는가.</summary>
        public bool IsCalm { get; set; }

        /// <summary>지금 떠 있는 참새의 수 (테스트가 본다).</summary>
        public int CountHopping()
        {
            int count = 0;
            for (int i = 0; i < Count; i++) count += _hopsLeft[i] > 0 ? 1 : 0;
            return count;
        }

        public void BeginTurn()
        {
            for (int i = 0; i < Count; i++) _hopsLeft[i] = 0;
        }

        /// <summary>큰일이 났다. 자리마다 조금씩 늦게 hops 번씩 뛴다.</summary>
        public void Cheer(int hops)
        {
            for (int i = 0; i < Count; i++)
            {
                if (_hopsLeft[i] > 0) continue;
                _hopsLeft[i] = IsCalm ? 1 : hops;
                _wait[i] = _fx.SparrowStagger * i;
                _air[i] = 0f;
            }
        }

        /// <summary>한 프레임. centerY 는 카메라가 비추는 높이다. 할당이 없다.</summary>
        public void Render(float centerY, float deltaTime)
        {
            float spacing = _fx.SparrowSpacing;
            int first = Mathf.RoundToInt(centerY / spacing) - Count / 2;
            for (int i = 0; i < Count; i++)
            {
                // 자리 번호를 Count 로 나눈 나머지가 그 참새다: 지나간 자리의 참새가 앞으로 와 앉는다
                int seat = first + Wrap(i - first);
                if (seat != _seats[i]) _hopsLeft[i] = 0;
                _seats[i] = seat;
                float height = Hop(i, deltaTime);
                float jitter = Wrap(seat * Scatter, ScatterSteps) / (float)ScatterSteps - 0.5f;
                bool isRight = Wrap(seat, 3) != 0;
                SpriteRenderer bird = _birds[i];
                bird.sprite = height > 0f ? _hop : _sit;
                float y = (seat + 0.5f + jitter * _fx.SparrowJitter) * spacing;
                bird.transform.localPosition = new Vector3(isRight ? _sideX : -_sideX, y + height, 0f);
                bird.flipX = isRight;
                bird.sortingOrder = DrawOrder.Depth(y) + DrawOrder.Top;
            }
        }

        private float Hop(int bird, float deltaTime)
        {
            if (_hopsLeft[bird] <= 0) return 0f;
            if (_wait[bird] > 0f)
            {
                _wait[bird] -= deltaTime;
                return 0f;
            }

            _air[bird] += deltaTime / _fx.SparrowHopSeconds;
            if (_air[bird] >= 1f)
            {
                _air[bird] -= 1f;
                _hopsLeft[bird]--;
                if (_hopsLeft[bird] <= 0) return 0f;
            }

            float k = _air[bird];
            return 4f * k * (1f - k) * _fx.SparrowHopHeight * (IsCalm ? 0.5f : 1f);
        }

        private static int Wrap(int value, int count = Count)
        {
            int rest = value % count;
            return rest < 0 ? rest + count : rest;
        }
    }
}
