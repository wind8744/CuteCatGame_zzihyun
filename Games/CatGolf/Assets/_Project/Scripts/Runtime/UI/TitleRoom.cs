using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>타이틀의 방: 고른 털의 고양이와 고른 공. 톡 치면 공이 화면 밖으로 굴러 나가고, 엔딩에서 오면 굴러 들어온다.</summary>
    public sealed class TitleRoom : MonoBehaviour
    {
        /// <summary>공이 굴러 나가는 데 걸리는 시간 (초).</summary>
        public const float LeaveTime = 0.38f;

        private const float EnterTime = 1.3f;
        private const float RollStep = 0.17f;
        private const float HeldSize = 0.9f;
        private const float HopLift = 0.35f;
        private const float HopDegrees = 4f;
        private const float HopTime = 0.3f;

        [SerializeField] private Camera _camera;
        [SerializeField] private PlayArtAsset _art;
        [Tooltip("Off in the scene: it wakes up in the chosen fur.")]
        [SerializeField] private CatAnimator _hero;
        [SerializeField] private SpriteRenderer _ball;
        [SerializeField] private Transform _ballShadow;

        private BallChoice _choice;
        private DeviceSettings _settings;
        private Vector3 _home;
        private Vector3 _shadowGap;
        private float _shift;
        private float _rolled;
        private Roll _roll;
        private float _time;

        private enum Roll
        {
            None,
            In,
            Out,
        }

        private float Outside => _camera.orthographicSize * _camera.aspect + 1f;

        private void Awake()
        {
            _choice = Services.Get<BallChoice>();
            _settings = Services.Get<DeviceSettings>();
            _home = _ball.transform.position;
            _shadowGap = _ballShadow.position - _home;
        }

        private void Update()
        {
            if (_roll == Roll.None) return;
            _time += Time.deltaTime;
            if (_roll == Roll.Out)
            {
                float part = Mathf.Clamp01(_time / LeaveTime);
                Place(Mathf.Lerp(0f, Outside - _home.x, part));
                return;
            }

            float left = 1f - Mathf.Clamp01(_time / EnterTime);
            Place(Mathf.Lerp(0f, -Outside - _home.x, left * left));
            if (left > 0f) return;
            _roll = Roll.None;
            Cheer();
        }

        /// <summary>고른 털을 입힌다.</summary>
        public void Dress()
        {
            HeroLookAsset look = Services.Get<HeroWardrobe>().Take(_choice.Fur);
            _hero.SetPoses(look.Poses);
            _hero.gameObject.SetActive(true);
        }

        /// <summary>고른 공으로 바꾼다.</summary>
        public void ShowBall()
        {
            _ball.sprite = _art.GetBallRoll(_choice.Ball, Mathf.FloorToInt(_rolled / RollStep));
        }

        /// <summary>공을 누르고 있다.</summary>
        public void Hold(bool isHeld)
        {
            float size = isHeld ? HeldSize : 1f;
            _ball.transform.localScale = new Vector3(size, size, 1f);
        }

        /// <summary>고양이가 폴짝 뛰며 좋아한다.</summary>
        public void Cheer()
        {
            _hero.PlayOnce(CatAnimState.Happy);
            if (!_settings.IsReduceShakeOn) _hero.Nudge(HopLift, HopDegrees, HopTime);
        }

        public void RollOut()
        {
            _roll = Roll.Out;
            _time = 0f;
        }

        public void RollIn()
        {
            _roll = Roll.In;
            _time = 0f;
            Place(-Outside - _home.x);
        }

        private void Place(float shift)
        {
            float moved = shift - _shift;
            _shift = shift;
            _rolled += Mathf.Abs(moved);
            _ball.transform.position = _home + new Vector3(shift, 0f, 0f);
            _ballShadow.position = _ball.transform.position + _shadowGap;

            // 그림은 위로 구른 것이라 오른쪽으로 눕힌다. 선 자리에서는 바로 세운다.
            _ball.transform.rotation = shift == 0f ? Quaternion.identity : Quaternion.Euler(0f, 0f, -90f);
            ShowBall();
        }
    }
}
