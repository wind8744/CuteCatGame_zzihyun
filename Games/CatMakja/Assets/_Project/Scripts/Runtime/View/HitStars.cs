using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>맞은 자리에 잠깐 뜨는 별. 미리 만들어 두고 돌려 쓴다. 크기와 박자는 S1 의 임시 판에서 온 값이고 손맛 조율은 S3b 다.</summary>
    internal sealed class HitStars
    {
        private const int Count = 8;
        private const float Life = 0.22f;
        private const float Grow = 1.2f;
        private const float SizeShove = 0.8f;
        private const float SizeCharge = 1.25f;
        private const float SizeFinish = 1.5f;
        private const float SizeSmall = 1f;
        private const float LiftY = 0.4f;

        private readonly SpriteRenderer[] _stars = new SpriteRenderer[Count];
        private readonly float[] _age = new float[Count];
        private readonly float[] _size = new float[Count];
        private readonly Sprite _big;
        private readonly Sprite _small;
        private int _next;

        public HitStars(Transform parent, MatchArtAsset art)
        {
            _big = art.StarBig;
            _small = art.StarSmall;
            for (int i = 0; i < Count; i++)
            {
                _stars[i] = SpriteKit.Place(parent, "Star", _big, art.SpriteMaterial, Vector2.zero, DrawOrder.Star);
                _stars[i].enabled = false;
            }
        }

        public void OnSimEvent(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Hit:
                    Burst(e, _big, (e.Flags & SimEvent.FlagCharged) != 0 ? SizeCharge : SizeShove);
                    break;
                case SimEventType.Clash:
                    Burst(e, _big, SizeShove);
                    break;
                case SimEventType.ArmorBounce:
                case SimEventType.BoxCollapse:
                    Burst(e, _big, SizeCharge);
                    break;
                case SimEventType.WallBounce:
                case SimEventType.Bowl:
                case SimEventType.BoxTilt:
                    Burst(e, _small, SizeSmall);
                    break;
                case SimEventType.Finish:
                    Burst(e, _big, SizeFinish);
                    break;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < Count; i++)
            {
                _stars[i].enabled = false;
            }
        }

        public void Render(float deltaTime)
        {
            for (int i = 0; i < Count; i++)
            {
                if (!_stars[i].enabled) continue;
                _age[i] += deltaTime;
                float k = _age[i] / Life;
                if (k >= 1f)
                {
                    _stars[i].enabled = false;
                    continue;
                }

                _stars[i].transform.localScale = Vector3.one * (_size[i] * (1f + (Grow - 1f) * k));

                // 앞의 절반은 또렷하게, 뒤의 절반에 사라진다
                _stars[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(2f - 2f * k));
            }
        }

        private void Burst(SimEvent e, Sprite sprite, float size)
        {
            int i = _next;
            _next = (_next + 1) % Count;
            _stars[i].enabled = true;
            _stars[i].sprite = sprite;
            _stars[i].color = Color.white;
            _stars[i].transform.localPosition = new Vector3(e.X, e.Y + LiftY, 0f);
            _stars[i].transform.localScale = Vector3.one * size;
            _age[i] = 0f;
            _size[i] = size;
        }
    }
}
