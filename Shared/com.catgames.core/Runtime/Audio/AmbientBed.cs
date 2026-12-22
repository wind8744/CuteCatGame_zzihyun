using System;
using UnityEngine;

namespace CatGames.Core.Audio
{
    /// <summary>
    /// SoundPlayer 의 환경음 자리들. 자리마다 고리 하나가 나고, 다른 고리로 바꾸면 겹쳐 넘어간다 (그래서 자리마다 소스가 둘이다).
    /// 넘어가는 중에 앞의 고리로 돌아가면 처음부터가 아니라 줄던 크기에서 다시 커진다: 문을 들락거려도 끊기지 않는다.
    /// 자리를 만들 때 말고는 할당하지 않는다.
    /// </summary>
    internal sealed class AmbientBed
    {
        private const int LoopsPerSlot = 2;

        // 자리 s 의 두 고리는 s × 2 와 그 다음이다
        private readonly Loop[] _loops;
        private readonly int[] _current;
        private readonly Action<AudioClip> _unload;

        /// <summary>unload 는 다 쓴 소리를 메모리에서 내려도 되는지 보고 내린다 (재생기가 음악의 자리까지 함께 본다).</summary>
        public AmbientBed(int slots, Func<AudioSource> addSource, Action<AudioClip> unload)
        {
            _loops = new Loop[slots * LoopsPerSlot];
            _current = new int[slots];
            _unload = unload;
            for (int i = 0; i < _loops.Length; i++)
            {
                _loops[i].Source = addSource();
                _loops[i].Source.loop = true;
            }
        }

        public int Slots => _current.Length;

        public AudioClip GetClip(int slot)
        {
            ref Loop loop = ref Current(slot);
            return loop.Target > 0f ? loop.Source.clip : null;
        }

        public float GetVolume(int slot)
        {
            return Heard(Current(slot));
        }

        public void Play(int slot, AudioClip clip, float volume, float fadeSeconds)
        {
            ref Loop current = ref Current(slot);
            if (current.Source.clip != clip)
            {
                FadeTo(ref current, 0f, fadeSeconds);
                if (fadeSeconds <= 0f) Release(ref current);
                _current[slot] = 1 - _current[slot];
                ref Loop next = ref Current(slot);
                if (next.Source.clip != clip) Seat(ref next, clip, volume);
            }

            ref Loop loop = ref Current(slot);
            SetVolume(ref loop, volume, fadeSeconds);
            FadeTo(ref loop, 1f, fadeSeconds);
        }

        public void SetVolume(int slot, float volume, float seconds)
        {
            SetVolume(ref Current(slot), volume, seconds);
        }

        public void Stop(int slot, float fadeSeconds)
        {
            ref Loop loop = ref Current(slot);
            FadeTo(ref loop, 0f, fadeSeconds);
            if (fadeSeconds <= 0f) Release(ref loop);
        }

        /// <summary>그 소리가 어느 자리에든 앉아 있으면 true.</summary>
        public bool Uses(AudioClip clip)
        {
            for (int i = 0; i < _loops.Length; i++)
            {
                if (_loops[i].Source.clip == clip) return true;
            }

            return false;
        }

        public void Suspend()
        {
            for (int i = 0; i < _loops.Length; i++) _loops[i].Source.Pause();
        }

        public void Unsuspend()
        {
            for (int i = 0; i < _loops.Length; i++) _loops[i].Source.UnPause();
        }

        /// <summary>gain 은 자리를 가리지 않는 것 전부다 (설정 음량, 물러남들).</summary>
        public void Update(float deltaTime, float gain)
        {
            for (int i = 0; i < _loops.Length; i++)
            {
                ref Loop loop = ref _loops[i];
                AudioSource source = loop.Source;
                AudioClip clip = source.clip;
                if (clip == null) continue;

                // 뒤에서 읽는 소리는 다 읽힌 뒤에 커지기 시작한다
                if (clip.loadState == AudioDataLoadState.Loading) continue;
                loop.Volume = SoundPlayer.Approach(loop.Volume, loop.VolumeTarget, loop.VolumeSpeed, deltaTime);
                loop.Level = SoundPlayer.Approach(loop.Level, loop.Target, loop.Speed, deltaTime);
                if (loop.Level <= 0f && loop.Target <= 0f)
                {
                    Release(ref loop);
                    continue;
                }

                source.volume = Heard(loop) * gain;

                // 처음 트는 것도, 이어폰을 꽂거나 뺀 뒤 멈춘 것을 잇는 것도 여기다
                if (!source.isPlaying && clip.loadState != AudioDataLoadState.Failed) source.Play();
            }
        }

        private ref Loop Current(int slot)
        {
            if (slot < 0 || slot >= _current.Length) throw new ArgumentOutOfRangeException(nameof(slot), slot, "없는 환경음 자리다");
            return ref _loops[slot * LoopsPerSlot + _current[slot]];
        }

        // 서로 다른 소리를 겹칠 때 가운데가 꺼지지 않게 힘으로 잇는다 (곧은 선이면 한가운데가 3 dB 꺼진다)
        private static float Heard(in Loop loop)
        {
            return loop.Volume * Mathf.Sin(loop.Level * Mathf.PI * 0.5f);
        }

        private void Seat(ref Loop loop, AudioClip clip, float volume)
        {
            Release(ref loop);
            loop.Source.clip = clip;
            loop.Volume = volume;
            loop.VolumeTarget = volume;
            clip.LoadAudioData();
        }

        private void Release(ref Loop loop)
        {
            AudioClip clip = loop.Source.clip;
            loop.Level = 0f;
            loop.Target = 0f;
            loop.Source.Stop();
            loop.Source.clip = null;
            if (clip != null) _unload(clip);
        }

        private static void SetVolume(ref Loop loop, float volume, float seconds)
        {
            loop.VolumeTarget = volume;
            loop.VolumeSpeed = seconds > 0f ? Mathf.Abs(volume - loop.Volume) / seconds : 0f;
            if (seconds <= 0f) loop.Volume = volume;
        }

        private static void FadeTo(ref Loop loop, float target, float seconds)
        {
            loop.Target = target;
            loop.Speed = seconds > 0f ? 1f / seconds : 0f;
            if (seconds <= 0f) loop.Level = target;
        }

        private struct Loop
        {
            public AudioSource Source;
            public float Volume;
            public float VolumeTarget;
            public float VolumeSpeed;
            public float Level;
            public float Target;
            public float Speed;
        }
    }
}
