using UnityEngine;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Play;
using CatGames.CatPool.View;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Proto
{
    /// <summary>판의 일을 소리 넷으로 옮긴다. 부딪힌 빠르기가 크기와 높이를 정한다.</summary>
    public sealed class TableSounds : MonoBehaviour
    {
        // 이보다 여리게 닿은 것은 들리지 않는다 (가장 센 샷의 몫)
        private const float Faintest = 0.004f;

        [SerializeField] private GameTable _table;

        private SoundPlayer _player;
        private SoundCue[] _balls;
        private SoundCue _cushion;
        private SoundCue _tap;
        private SoundCue _tick;

        public BallSound Ball { get; private set; }

        private void Start()
        {
            _player = GameAudio.EnsureStarted();
            _balls = new[] { ToneKit.Ball(BallSound.Real), ToneKit.Ball(BallSound.Wood), ToneKit.Ball(BallSound.Glass) };
            _cushion = ToneKit.Cushion();
            _tap = ToneKit.Tap();
            _tick = ToneKit.Tick();
            foreach (SoundCue cue in _balls) _player.Prepare(cue);
            _player.Prepare(_cushion);
            _player.Prepare(_tap);
            _player.Prepare(_tick);
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
        }

        private void OnDestroy()
        {
            // 코드로 만든 소리는 씬과 함께 사라지지 않는다
            if (_balls == null) return;
            if (_player != null) _player.StopAllSounds();
            foreach (SoundCue cue in _balls) Destroy(cue.GetClip(0));
            Destroy(_cushion.GetClip(0));
            Destroy(_tap.GetClip(0));
            Destroy(_tick.GetClip(0));
        }

        /// <summary>공 소리를 바꾸고 한 번 들려준다.</summary>
        public void Choose(BallSound sound)
        {
            const float Loud = 0.8f;
            Ball = sound;
            _player.Play(_balls[(int)sound], Loud);
        }

        private void OnHappened(PlayMoment moment)
        {
            const float SoftVolume = 0.6f;
            const float LowPitch = 0.7f;
            if (_balls == null) return;
            var strength = (float)(moment.Speed / _table.Play.Setup.Tuning.MaxSpeed);
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                case PlayMomentKind.BallHit:
                    Hit(_balls[(int)Ball], strength);
                    break;
                case PlayMomentKind.CushionHit:
                    Hit(_cushion, strength);
                    break;
                case PlayMomentKind.SoftHit:
                    if (strength > Faintest) _player.Play(_tap, SoftVolume * Mathf.Sqrt(strength), LowPitch);
                    break;
                case PlayMomentKind.Pocketed:
                    _player.Play(_balls[(int)Ball], SoftVolume, LowPitch);
                    _player.Play(_cushion, 1f, LowPitch);
                    break;
                case PlayMomentKind.Hushed:
                    _player.Play(_tick);
                    break;
                case PlayMomentKind.Missed:
                    const float Brush = 0.25f;
                    _player.Play(_cushion, Brush, 1f / LowPitch);
                    break;
                case PlayMomentKind.Tapped:
                    _player.Play(_tap);
                    break;
            }
        }

        private void Hit(SoundCue cue, float strength)
        {
            const float Low = 0.92f;
            const float Rise = 0.16f;
            if (strength > Faintest) _player.Play(cue, Mathf.Clamp01(Mathf.Sqrt(strength)), Low + Rise * strength);
        }
    }
}
