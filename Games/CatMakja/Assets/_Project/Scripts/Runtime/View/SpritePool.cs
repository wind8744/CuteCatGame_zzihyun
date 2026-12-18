using UnityEngine;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 잠깐 떴다 사라지는 그림 한 무더기. 미리 만들어 두고 가장 오래된 것부터 돌려 쓴다. 할당이 없다.
    /// 그림이 여러 장이면 사는 동안 차례로 넘긴다.
    /// </summary>
    internal sealed class SpritePool
    {
        // 사는 시간의 뒤쪽 이만큼 동안 사라진다
        private const float FadeFrom = 0.55f;

        private readonly SpriteRenderer[] _renderers;
        private readonly Bit[] _bits;
        private int _next;

        public SpritePool(Transform parent, string name, int count, Sprite sprite, Material material)
        {
            _renderers = new SpriteRenderer[count];
            _bits = new Bit[count];
            for (int i = 0; i < count; i++)
            {
                _renderers[i] = SpriteKit.Place(parent, name, sprite, material, Vector2.zero, 0);
                _renderers[i].enabled = false;
            }
        }

        /// <summary>지금 보이는 수.</summary>
        public int Visible
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i].enabled) count++;
                }

                return count;
            }
        }

        public void Emit(in Bit bit, int order)
        {
            int i = _next;
            _next = (_next + 1) % _bits.Length;
            _bits[i] = bit;
            SpriteRenderer renderer = _renderers[i];
            renderer.enabled = true;
            renderer.sortingOrder = order;
            Draw(i);
        }

        public void Clear()
        {
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = false;
        }

        public void Render(float deltaTime)
        {
            for (int i = 0; i < _bits.Length; i++)
            {
                if (!_renderers[i].enabled) continue;
                ref Bit bit = ref _bits[i];
                bit.Age += deltaTime;
                if (bit.Age >= bit.Seconds)
                {
                    _renderers[i].enabled = false;
                    continue;
                }

                // 처음에 빠르고 곧 느려진다
                bit.Position += bit.Velocity * deltaTime;
                bit.Velocity *= Mathf.Exp(-bit.Drag * deltaTime);
                bit.Angle += bit.Spin * deltaTime;
                Draw(i);
            }
        }

        private void Draw(int i)
        {
            ref Bit bit = ref _bits[i];
            float k = bit.Seconds > 0f ? Mathf.Clamp01(bit.Age / bit.Seconds) : 1f;
            SpriteRenderer renderer = _renderers[i];
            renderer.sprite = bit.Frames[Mathf.Min((int)(k * bit.Frames.Length), bit.Frames.Length - 1)];
            renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - k) / (1f - FadeFrom)));
            Transform transform = renderer.transform;
            transform.localPosition = bit.Position;
            transform.localRotation = Quaternion.Euler(0f, 0f, bit.Angle);
            transform.localScale = Vector3.one * Mathf.Lerp(bit.StartSize, bit.EndSize, k);
        }

        /// <summary>그림 하나의 사는 법.</summary>
        internal struct Bit
        {
            public Sprite[] Frames;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Drag;
            public float Angle;
            public float Spin;
            public float StartSize;
            public float EndSize;
            public float Seconds;
            public float Age;
        }
    }
}
