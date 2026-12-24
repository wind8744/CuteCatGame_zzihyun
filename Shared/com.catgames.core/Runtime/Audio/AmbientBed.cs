using System;
using UnityEngine;

namespace CatGames.Core.Audio
{
    /// <summary>
    /// SoundPlayer 의 환경음 자리들. 자리마다 고리 하나가 나고, 다른 고리로 바꾸면 겹쳐 넘어간다.
    /// 넘어가는 중에 앞의 고리로 돌아가면 처음부터가 아니라 줄던 크기에서 다시 커지고, 셋째를 불러도 앞의 둘이 줄던 자리에서 마저 준다: 문을 들락거려도 끊기지 않는다.
    /// 마지막에 부른 시간이 그 자리의 모두에게 든다: 천천히 줄던 앞의 고리도 그 시간 안에는 끝난다.
    /// 고리는 아무 데서나 시작한다 (들어올 때마다 같은 새소리로 시작하지 않는다).
    /// 자리를 만들 때 말고는 할당하지 않는다.
    /// </summary>
    internal sealed class AmbientBed
    {
        // 넘어가는 둘과, 그 사이에 불린 셋째
        private const int LoopsPerSlot = 3;

        // 자리 s 의 고리들은 s × LoopsPerSlot 부터다
        private readonly Loop[] _loops;
        private readonly int[] _current;
        private readonly Action<AudioClip> _unload;
        private readonly System.Random _random;

        /// <summary>unload 는 다 쓴 소리를 메모리에서 내려도 되는지 보고 내린다 (재생기가 음악의 자리까지 함께 본다). random 은 고리의 시작 자리를 고른다.</summary>
        public AmbientBed(int slots, Func<AudioSource> addSource, Action<AudioClip> unload, System.Random random)
        {
            _loops = new Loop[slots * LoopsPerSlot];
            _current = new int[slots];
            _unload = unload;
            _random = random;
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
            if (Current(slot).Source.clip != clip)
            {
                _current[slot] = ChooseLoop(slot, clip);
                ref Loop next = ref Current(slot);
                if (next.Source.clip != clip) Seat(ref next, clip, volume);
            }

            for (int i = 0; i < LoopsPerSlot; i++)
            {
                if (i != _current[slot]) FadeOut(ref _loops[slot * LoopsPerSlot + i], fadeSeconds);
            }

            ref Loop loop = ref Current(slot);
            SetVolume(ref loop, volume, fadeSeconds);
            FadeIn(ref loop, fadeSeconds);
        }

        public void SetVolume(int slot, float volume, float seconds)
        {
            SetVolume(ref Current(slot), volume, seconds);
        }

        public void Stop(int slot, float fadeSeconds)
        {
            CheckSlot(slot);
            for (int i = 0; i < LoopsPerSlot; i++) FadeOut(ref _loops[slot * LoopsPerSlot + i], fadeSeconds);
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
                if (source.isPlaying || clip.loadState == AudioDataLoadState.Failed) continue;
                source.timeSamples = _random.Next(clip.samples);
                source.Play();
            }
        }

        private ref Loop Current(int slot)
        {
            CheckSlot(slot);
            return ref _loops[slot * LoopsPerSlot + _current[slot]];
        }

        private void CheckSlot(int slot)
        {
            if (slot < 0 || slot >= _current.Length) throw new ArgumentOutOfRangeException(nameof(slot), slot, "없는 환경음 자리다");
        }

        // 그 소리가 아직 줄고 있으면 그 고리, 아니면 빈 고리, 다 찼으면 가장 작게 들리는 고리
        private int ChooseLoop(int slot, AudioClip clip)
        {
            int chosen = 0;
            float quietest = float.PositiveInfinity;
            for (int i = 0; i < LoopsPerSlot; i++)
            {
                ref Loop loop = ref _loops[slot * LoopsPerSlot + i];
                if (loop.Source.clip == clip) return i;
                float heard = loop.Source.clip != null ? Heard(loop) : -1f;
                if (heard >= quietest) continue;
                quietest = heard;
                chosen = i;
            }

            return chosen;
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

        // 이미 더 빨리 줄고 있으면 그대로 둔다
        private void FadeOut(ref Loop loop, float seconds)
        {
            if (loop.Source.clip == null) return;
            if (seconds <= 0f)
            {
                Release(ref loop);
                return;
            }

            float speed = 1f / seconds;
            loop.Speed = loop.Target > 0f ? speed : Mathf.Max(loop.Speed, speed);
            loop.Target = 0f;
        }

        private static void SetVolume(ref Loop loop, float volume, float seconds)
        {
            loop.VolumeTarget = volume;
            loop.VolumeSpeed = seconds > 0f ? Mathf.Abs(volume - loop.Volume) / seconds : 0f;
            if (seconds <= 0f) loop.Volume = volume;
        }

        private static void FadeIn(ref Loop loop, float seconds)
        {
            loop.Target = 1f;
            loop.Speed = seconds > 0f ? 1f / seconds : 0f;
            if (seconds <= 0f) loop.Level = 1f;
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
