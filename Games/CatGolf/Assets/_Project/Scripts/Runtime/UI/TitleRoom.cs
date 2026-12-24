using UnityEngine;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Audio;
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
        private const float RollVolume = 0.5f;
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
        [SerializeField] private SoundSetAsset _sounds;

        private BallChoice _choice;
        private BallKind _ballKind;
        private DeviceSettings _settings;
        private RollingBallSound _rolling;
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
                if (part < 1f) _rolling.Follow((Outside - _home.x) / LeaveTime, RollVolume);
                else _rolling.Stop();
                return;
            }

            float left = 1f - Mathf.Clamp01(_time / EnterTime);
            Place(Mathf.Lerp(0f, -Outside - _home.x, left * left));
            _rolling.Follow(2f * left * (Outside + _home.x) / EnterTime, RollVolume);
            if (left > 0f) return;
            _roll = Roll.None;
            _rolling.Stop();
            Cheer();
        }

        private void OnDestroy()
        {
            _rolling?.Stop();
        }

        /// <summary>고른 털을 입힌다. 읽지 못했으면 고양이 없이 둔다: 공은 여전히 칠 수 있다.</summary>
        public void Dress()
        {
            HeroLookAsset look = Services.Get<HeroWardrobe>().Take(_choice.Fur);
            if (look != null) _hero.SetPoses(look.Poses);
            _hero.gameObject.SetActive(look != null);
        }

        /// <summary>고른 공으로 바꾼다.</summary>
        public void ShowBall()
        {
            _ballKind = _choice.Ball;
            DrawBall();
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
            if (!_hero.gameObject.activeSelf) return;
            _hero.PlayOnce(CatAnimState.Happy);
            if (!_settings.IsReduceShakeOn) _hero.Nudge(HopLift, HopDegrees, HopTime);
        }

        public void RollOut()
        {
            _roll = Roll.Out;
            _time = 0f;
            StartRolling();
        }

        public void RollIn()
        {
            _roll = Roll.In;
            _time = 0f;
            StartRolling();
            Place(-Outside - _home.x);
        }

        /// <summary>굴러 나간 공이 제자리에 돌아와 있다 (홀을 열지 못했다).</summary>
        public void PutBack()
        {
            _roll = Roll.None;
            _rolling?.Stop();
            Place(0f);
        }

        private void StartRolling()
        {
            _rolling ??= new RollingBallSound(Services.Get<SoundPlayer>(), _sounds);
            _rolling.Start(_ballKind);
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
            DrawBall();
        }

        // 구르는 프레임마다 부른다. 쓸 공은 홀 서른여섯을 세어야 알아서 담아 둔 것을 그린다.
        private void DrawBall()
        {
            _ball.sprite = _art.GetBallRoll(_ballKind, Mathf.FloorToInt(_rolled / RollStep));
        }
    }
}
