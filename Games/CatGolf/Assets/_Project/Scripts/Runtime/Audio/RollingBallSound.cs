using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.Audio
{
    /// <summary>구르는 공 하나의 소리 (허브 §14). 방울공은 빠르기마다의 고리 셋을 섞고, 나머지는 고리 하나의 높이가 빠르기를 따른다. 바닥 소리는 따로다. 할당하지 않는다.</summary>
    internal sealed class RollingBallSound
    {
        private const int BellCount = 3;

        private readonly SoundPlayer _player;
        private readonly SoundSetAsset _set;
        private readonly SoundHandle[] _loops = new SoundHandle[BellCount];

        public RollingBallSound(SoundPlayer player, SoundSetAsset set)
        {
            _player = player;
            _set = set;
        }

        public bool IsOn { get; private set; }
        public BallKind Kind { get; private set; }

        /// <summary>들리지 않는 채로 시작한다. 크기는 Follow 가 준다.</summary>
        public void Start(BallKind kind)
        {
            Stop();
            IsOn = true;
            Kind = kind;
            if (kind != BallKind.Bell)
            {
                _loops[0] = _player.Play(_set.Get(_set.GetBall(kind).Loop), 0f);
                return;
            }

            _loops[0] = _player.Play(_set.Get(GolfSoundId.BellSlow), 0f);
            _loops[1] = _player.Play(_set.Get(GolfSoundId.BellMid), 0f);
            _loops[2] = _player.Play(_set.Get(GolfSoundId.BellFast), 0f);
        }

        /// <summary>프레임마다 부른다. speed 는 u/s 다.</summary>
        public void Follow(float speed, float volume = 1f)
        {
            if (!IsOn) return;
            volume *= _set.BallVolumeOf(speed);
            if (Kind != BallKind.Bell)
            {
                _player.Adjust(_loops[0], volume, _set.BallPitchOf(Kind, speed));
                return;
            }

            Vector3 mix = _set.BellMixOf(speed) * volume;
            for (int i = 0; i < BellCount; i++) _player.Adjust(_loops[i], mix[i], 1f);
        }

        public void Stop()
        {
            if (!IsOn) return;
            IsOn = false;
            for (int i = 0; i < BellCount; i++)
            {
                _player.Stop(_loops[i], _set.RollStopSeconds);
                _loops[i] = default;
            }
        }
    }
}
