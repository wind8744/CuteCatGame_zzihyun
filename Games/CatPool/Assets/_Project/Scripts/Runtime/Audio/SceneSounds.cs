using System;
using CatGames.CatPool.Play;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Audio
{
    /// <summary>첫 장면과 엔딩의 소리 (허브 §10.2, §10.3). 장면의 때를 지나는 순간에 낸다. 눌러서 건너뛴 마디의 소리는 나지 않고, 쓰던 글씨의 소리는 거둔다.</summary>
    internal sealed class SceneSounds
    {
        // 한 프레임에 이보다 멀리 갔으면 건너뛴 것이다. 그 바로 앞의 소리는 마디의 시작으로 보고 낸다.
        private const float SkipSeconds = 0.25f;
        private const float CutSeconds = 0.06f;

        private readonly Beat[] _arrival =
        {
            new Beat(ArrivalScene.Leap, PoolSoundId.HopOff),
            new Beat(ArrivalScene.Landed, PoolSoundId.HopOn),
            new Beat(ArrivalScene.Landed + 0.18f, PoolSoundId.Step),
            new Beat(ArrivalScene.Landed + 0.34f, PoolSoundId.Step),
            new Beat(ArrivalScene.Landed + 0.5f, PoolSoundId.Step),
            new Beat(ArrivalScene.Home, PoolSoundId.HopOff),
            new Beat(ArrivalScene.Home + 0.15f, PoolSoundId.HopOn),
            new Beat(ArrivalScene.RivalUp, PoolSoundId.HopOn),
        };

        private readonly Beat[] _ending =
        {
            new Beat(0.05f, PoolSoundId.Key),
            new Beat(EndingScene.LeaveAt(0), PoolSoundId.HopOff),
            new Beat(EndingScene.LeaveAt(1), PoolSoundId.HopOff),
            new Beat(EndingScene.LeaveAt(2), PoolSoundId.HopOff),
            new Beat(EndingScene.LeaveAt(3), PoolSoundId.HopOff),
            new Beat(EndingBeats.Light - 0.2f, PoolSoundId.LampCord),
            new Beat(EndingBeats.First, PoolSoundId.ChalkWrite),
            new Beat(EndingBeats.Second, PoolSoundId.ChalkWrite),
        };

        private readonly SoundSetAsset _set;
        private float _before = -1f;
        private SoundHandle _writing;

        public SceneSounds(SoundSetAsset set)
        {
            _set = set;
        }

        public void Tick(GameTable table)
        {
            if (!table.HasScene)
            {
                if (_before >= 0f) Cut();
                _before = -1f;
                return;
            }

            float now = table.SceneTime;
            if (now < _before) _before = -1f;
            bool isSkipped = now - Math.Max(0f, _before) > SkipSeconds;
            if (isSkipped) Cut();
            foreach (Beat beat in table.IsEnding ? _ending : _arrival)
            {
                if (beat.At <= _before || beat.At > now || (isSkipped && now - beat.At > SkipSeconds)) continue;
                SoundHandle handle = _set.Play(beat.Id);
                if (beat.Id == PoolSoundId.ChalkWrite) _writing = handle;
            }

            _before = now;
        }

        private void Cut()
        {
            if (Services.TryGet(out SoundPlayer player)) player.Stop(_writing, CutSeconds);
        }

        private readonly struct Beat
        {
            public Beat(float at, PoolSoundId id)
            {
                At = at;
                Id = id;
            }

            public float At { get; }
            public PoolSoundId Id { get; }
        }
    }
}
