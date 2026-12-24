using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Data;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>엔딩의 고양이: 앉아서 숨쉬고, 이른 손길에는 폴짝, 공이 오면 톡 치고 좋아한다. 흔들림 줄이기를 켜면 뛰지 않고 표정만 바뀐다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class EndingCat : MonoBehaviour
    {
        private const float HopTime = 0.32f;
        private const float HopHeight = 14f;
        private const float BatTime = 0.32f;
        private const float HappyTime = 1.1f;
        private const float BreathSpeed = 2.4f;
        private const float BreathSize = 0.012f;

        private Image _image;
        private RectTransform _rect;
        private HeroLookAsset _look;
        private DeviceSettings _settings;
        private Vector2 _place;
        private float _hopLeft;
        private float _batLeft;
        private float _happyLeft;

        private void Update()
        {
            if (_look == null) return;
            float seconds = Time.unscaledDeltaTime;
            _hopLeft = Mathf.Max(0f, _hopLeft - seconds);
            if (_batLeft > 0f)
            {
                _batLeft -= seconds;
                if (_batLeft <= 0f) _happyLeft = HappyTime;
            }
            else
            {
                _happyLeft = Mathf.Max(0f, _happyLeft - seconds);
            }

            Draw();
        }

        /// <param name="look">읽지 못했으면 null 이고, 고양이 없이 장면만 간다.</param>
        public void Dress(HeroLookAsset look)
        {
            _image = GetComponent<Image>();
            _rect = (RectTransform)transform;
            _settings = Services.Get<DeviceSettings>();
            if (_look == null) _place = _rect.anchoredPosition;
            _look = look;
            _hopLeft = 0f;
            _batLeft = 0f;
            _happyLeft = 0f;
            _image.enabled = look != null;
            if (look != null) Draw();
        }

        /// <summary>아직 칠 공이 없을 때의 손길.</summary>
        public void Hop()
        {
            if (_hopLeft <= 0f && _batLeft <= 0f) _hopLeft = HopTime;
        }

        /// <summary>공을 톡 친다.</summary>
        public void Bat()
        {
            _batLeft = BatTime;
            _happyLeft = 0f;
        }

        private void Draw()
        {
            _image.sprite = _batLeft > 0f
                ? _look.Actions.GetSprite(CatActionPose.ShoveSide)
                : _look.Poses.GetSprite(_happyLeft > 0f ? CatPose.Happy : CatPose.Stand);
            float lift = _settings.IsReduceShakeOn ? 0f : HopHeight * Mathf.Sin(Mathf.PI * _hopLeft / HopTime);
            _rect.anchoredPosition = _place + new Vector2(0f, lift);
            _rect.localScale = new Vector3(1f, 1f + BreathSize * Mathf.Sin(Time.unscaledTime * BreathSpeed), 1f);
        }
    }
}
