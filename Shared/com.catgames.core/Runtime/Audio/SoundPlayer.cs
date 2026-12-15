using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;

namespace CatGames.Core.Audio
{
    /// <summary>
    /// 효과음과 음악을 튼다. 게임을 모른다: 무엇이 언제 나는지는 게임이 정하고 SoundCue 로 넘긴다.
    /// 효과음: 정해진 수의 자리를 돌려 쓴다. 같은 소리는 SoundCue 의 수와 틈으로 줄이고, 변형은 바로 앞의 것을 빼고 고르고, 높이를 조금 흔든다.
    /// 음악: 한 곡씩이고 다른 곡으로 바꾸면 겹쳐 넘어간다. 음량은 기기 설정(DeviceSettings)의 둘을 매 프레임 따른다.
    /// 씬을 넘어 살아 있는 오브젝트 하나다 (씬을 여는 단추의 소리가 잘리지 않게). Create 로 만들고 Services 에 올린다.
    /// Prepare 를 지난 소리를 트는 것은 할당하지 않는다. 시간은 배속(timeScale)을 따르지 않는다.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        /// <summary>효과음 자리의 기본 수.</summary>
        public const int DefaultVoices = 16;

        private const string ObjectName = "SoundPlayer";
        private const int MusicSources = 2;
        private const int NoClip = -1;
        private const int NoVoice = -1;
        private const float MinPitch = 0.1f;

        private readonly Dictionary<SoundCue, CueMemory> _memory = new Dictionary<SoundCue, CueMemory>();
        private Voice[] _voices;
        private MusicVoice[] _music;
        private DeviceSettings _settings;
        private System.Random _random;
        private int _currentMusic;
        private int _nextGeneration;
        private bool _isPaused;
        private float _duck = 1f;
        private float _duckTarget = 1f;
        private float _duckSpeed;

        /// <summary>효과음 하나가 실제로 나기 시작했다 (테스트와 자막이 듣는다): 소리, 변형, 설정을 곱한 음량, 높이.</summary>
        public event Action<SoundCue, AudioClip, float, float> Played;

        /// <summary>지금 곡. 없으면 null.</summary>
        public AudioClip CurrentMusic => _music[_currentMusic].Target > 0f ? _music[_currentMusic].Source.clip : null;

        /// <summary>지금 곡이 실제로 나고 있으면 true.</summary>
        public bool IsMusicPlaying => CurrentMusic != null && _music[_currentMusic].Source.isPlaying;

        /// <summary>효과음이 멈춰 있으면 true (PauseSounds).</summary>
        public bool IsPaused => _isPaused;

        /// <summary>지금 나고 있는 효과음의 수.</summary>
        public int ActiveVoices
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _voices.Length; i++)
                {
                    if (_voices[i].Cue != null) count++;
                }

                return count;
            }
        }

        /// <summary>씬을 넘어 사는 재생기를 만든다. 음량은 settings 를 따른다.</summary>
        public static SoundPlayer Create(DeviceSettings settings, int voices = DefaultVoices)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (voices <= 0) throw new ArgumentOutOfRangeException(nameof(voices), voices, "효과음 자리는 하나 이상이어야 한다");
            var player = new GameObject(ObjectName).AddComponent<SoundPlayer>();
            DontDestroyOnLoad(player.gameObject);
            player.Init(settings, voices);
            return player;
        }

        private void Init(DeviceSettings settings, int voices)
        {
            _settings = settings;
            _random = new System.Random();
            _voices = new Voice[voices];
            for (int i = 0; i < voices; i++)
            {
                _voices[i].Source = AddSource();
            }

            _music = new MusicVoice[MusicSources];
            for (int i = 0; i < MusicSources; i++)
            {
                _music[i].Source = AddSource();
            }
        }

        private void OnEnable()
        {
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
        }

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            UpdateVoices(deltaTime);
            UpdateMusic(deltaTime);
        }

        /// <summary>그 소리의 기억 자리를 미리 만든다. 씬을 차릴 때 부르면 처음 트는 순간에도 할당이 없다.</summary>
        public void Prepare(SoundCue cue)
        {
            if (cue == null) throw new ArgumentNullException(nameof(cue));
            if (!_memory.ContainsKey(cue)) _memory.Add(cue, new CueMemory());
        }

        /// <summary>
        /// 효과음 하나를 튼다. volume 과 pitch 는 소리의 값에 곱하고, pan 은 −1(왼쪽)..1(오른쪽) 이다.
        /// 변형이 없거나 같은 소리가 방금 났으면 틀지 않고 빈 손잡이를 돌려준다.
        /// </summary>
        public SoundHandle Play(SoundCue cue, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            if (cue == null) throw new ArgumentNullException(nameof(cue));
            if (cue.ClipCount == 0) return default;
            if (!_memory.TryGetValue(cue, out CueMemory memory))
            {
                memory = new CueMemory();
                _memory.Add(cue, memory);
            }

            double now = Time.realtimeSinceStartupAsDouble;
            if (memory.LastClip != NoClip && now - memory.LastTime < cue.MinInterval) return default;
            int index = ChooseVoice(cue);
            if (index == NoVoice) return default;

            int clip = ChooseClip(cue.ClipCount, memory.LastClip);
            memory.LastClip = clip;
            memory.LastTime = now;
            ref Voice voice = ref _voices[index];
            voice.Cue = cue;
            voice.Generation = ++_nextGeneration;
            voice.Volume = cue.Volume * volume;
            voice.Fade = 1f;
            voice.FadeSpeed = 0f;
            voice.IsHeld = false;
            float jitter = cue.PitchJitter * ((float)_random.NextDouble() * 2f - 1f);
            AudioSource source = voice.Source;
            source.Stop();
            source.clip = cue.GetClip(clip);
            source.loop = cue.Loop;
            source.pitch = Mathf.Max(MinPitch, pitch * (1f + jitter));
            source.panStereo = pan;
            source.volume = voice.Volume * _settings.SfxVolume;
            source.Play();
            Played?.Invoke(cue, source.clip, source.volume, source.pitch);
            return new SoundHandle(index, voice.Generation);
        }

        /// <summary>그 소리가 아직 나고 있으면 true (멈춰 둔 것도 그렇다).</summary>
        public bool IsPlaying(SoundHandle handle)
        {
            return handle.IsValid && _voices[handle.Voice].Generation == handle.Generation && _voices[handle.Voice].Cue != null;
        }

        /// <summary>그 소리를 fadeSeconds 동안 줄여 끝낸다. 0 이면 바로 끊는다.</summary>
        public void Stop(SoundHandle handle, float fadeSeconds = 0f)
        {
            if (!IsPlaying(handle)) return;
            if (fadeSeconds <= 0f)
            {
                Free(ref _voices[handle.Voice]);
                return;
            }

            _voices[handle.Voice].FadeSpeed = 1f / fadeSeconds;
        }

        /// <summary>나고 있는 소리의 음량과 높이를 바꾼다 (속도를 따르는 고리 소리). 소리의 음량에 곱한다.</summary>
        public void Adjust(SoundHandle handle, float volume, float pitch)
        {
            if (!IsPlaying(handle)) return;
            ref Voice voice = ref _voices[handle.Voice];
            voice.Volume = voice.Cue.Volume * volume;
            voice.Source.pitch = Mathf.Max(MinPitch, pitch);
        }

        /// <summary>나고 있는 효과음을 모두 끝낸다 (씬을 떠날 때). 음악은 그대로다.</summary>
        public void StopAllSounds()
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Cue != null) Free(ref _voices[i]);
            }

            _isPaused = false;
        }

        /// <summary>나고 있는 효과음을 그 자리에 멈춘다 (일시정지). 멈춘 뒤에 트는 것(화면 단추)은 그대로 난다. 음악은 SetMusicDuck 으로 낮춘다.</summary>
        public void PauseSounds()
        {
            if (_isPaused) return;
            _isPaused = true;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Cue == null) continue;
                _voices[i].IsHeld = true;
                _voices[i].Source.Pause();
            }
        }

        /// <summary>멈춰 둔 효과음을 이어 튼다.</summary>
        public void ResumeSounds()
        {
            if (!_isPaused) return;
            _isPaused = false;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Cue == null || !_voices[i].IsHeld) continue;
                _voices[i].IsHeld = false;
                _voices[i].Source.UnPause();
            }
        }

        /// <summary>곡을 바꾼다. 같은 곡이 이미 나고 있으면 아무것도 하지 않는다. 앞 곡은 fadeSeconds 동안 줄고 새 곡은 그동안 커진다.</summary>
        public void PlayMusic(AudioClip clip, float volume, bool loop, float fadeSeconds)
        {
            if (clip == null) throw new ArgumentNullException(nameof(clip));
            if (CurrentMusic == clip && _music[_currentMusic].Source.isPlaying) return;
            StopMusic(fadeSeconds);
            _currentMusic = (_currentMusic + 1) % MusicSources;
            ref MusicVoice next = ref _music[_currentMusic];
            next.Volume = volume;
            next.Target = 1f;
            next.Level = fadeSeconds > 0f ? 0f : 1f;
            next.Speed = fadeSeconds > 0f ? 1f / fadeSeconds : 0f;
            next.Source.Stop();
            next.Source.clip = clip;
            next.Source.loop = loop;
            next.Source.volume = MusicGain(next);
            next.Source.Play();
        }

        /// <summary>음악을 fadeSeconds 동안 줄여 끝낸다.</summary>
        public void StopMusic(float fadeSeconds)
        {
            ref MusicVoice current = ref _music[_currentMusic];
            current.Target = 0f;
            current.Speed = fadeSeconds > 0f ? 1f / fadeSeconds : 0f;
            if (fadeSeconds > 0f) return;
            current.Level = 0f;
            current.Source.Stop();
        }

        /// <summary>음악을 잠시 낮춘다 (일시정지, 결과). 1 이 원래 크기다.</summary>
        public void SetMusicDuck(float scale, float seconds)
        {
            _duckTarget = Mathf.Clamp01(scale);
            _duckSpeed = seconds > 0f ? Mathf.Abs(_duckTarget - _duck) / seconds : 0f;
            if (seconds <= 0f) _duck = _duckTarget;
        }

        /// <summary>재생기를 없앤다 (Services 를 비운 뒤, 테스트의 뒷정리).</summary>
        public void Release()
        {
            Object.Destroy(gameObject);
        }

        private AudioSource AddSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void UpdateVoices(float deltaTime)
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                ref Voice voice = ref _voices[i];
                if (voice.Cue == null || voice.IsHeld) continue;
                if (!voice.Source.isPlaying)
                {
                    // 앱이 뒤로 가거나 소리 장치가 바뀌면 고리도 멈춘다. 고리는 부른 쪽이 끝낼 때까지 이어 튼다.
                    if (voice.Cue.Loop) voice.Source.Play();
                    else Free(ref voice);
                    continue;
                }

                if (voice.FadeSpeed > 0f)
                {
                    voice.Fade -= voice.FadeSpeed * deltaTime;
                    if (voice.Fade <= 0f)
                    {
                        Free(ref voice);
                        continue;
                    }
                }

                voice.Source.volume = voice.Volume * voice.Fade * _settings.SfxVolume;
            }
        }

        private void UpdateMusic(float deltaTime)
        {
            _duck = Mathf.MoveTowards(_duck, _duckTarget, _duckSpeed * deltaTime);
            for (int i = 0; i < _music.Length; i++)
            {
                ref MusicVoice music = ref _music[i];
                if (music.Source.clip == null) continue;
                music.Level = music.Speed > 0f ? Mathf.MoveTowards(music.Level, music.Target, music.Speed * deltaTime) : music.Target;
                music.Source.volume = MusicGain(music);
                if (music.Level > 0f || music.Target > 0f) continue;

                // 다 줄어든 곡은 놓아 준다 (스트리밍하던 파일을 닫는다)
                music.Source.Stop();
                music.Source.clip = null;
            }
        }

        private float MusicGain(in MusicVoice music)
        {
            return music.Volume * music.Level * _duck * _settings.MusicVolume;
        }

        // 같은 소리가 제 수를 채웠으면 그중 가장 오래된 것을, 아니면 빈 자리를, 그것도 없으면 우선순위가 낮거나 같은 것 중 가장 오래된 것을 쓴다.
        private int ChooseVoice(SoundCue cue)
        {
            int free = NoVoice;
            int oldestSame = NoVoice;
            int victim = NoVoice;
            int same = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                SoundCue playing = _voices[i].Cue;
                if (playing == null)
                {
                    if (free == NoVoice) free = i;
                    continue;
                }

                if (playing == cue)
                {
                    same++;
                    if (oldestSame == NoVoice || _voices[i].Generation < _voices[oldestSame].Generation) oldestSame = i;
                }

                if (playing.Priority > cue.Priority) continue;
                if (victim == NoVoice || playing.Priority < _voices[victim].Cue.Priority
                    || (playing.Priority == _voices[victim].Cue.Priority && _voices[i].Generation < _voices[victim].Generation)) victim = i;
            }

            if (same >= cue.MaxVoices && oldestSame != NoVoice) return oldestSame;
            return free != NoVoice ? free : victim;
        }

        private int ChooseClip(int count, int last)
        {
            if (count == 1) return 0;
            if (last == NoClip) return _random.Next(count);
            int pick = _random.Next(count - 1);
            return pick >= last ? pick + 1 : pick;
        }

        // 이어폰을 꽂거나 빼면 모든 소리가 멈춘 채 남는다. 음악은 멈춘 자리에서 이어 튼다 (고리 소리는 UpdateVoices 가 잇는다).
        private void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            AudioSource source = _music[_currentMusic].Source;
            if (CurrentMusic != null && !source.isPlaying && source.loop) source.Play();
        }

        private static void Free(ref Voice voice)
        {
            voice.Source.Stop();
            voice.Source.clip = null;
            voice.Cue = null;
            voice.IsHeld = false;
        }

        private struct Voice
        {
            public AudioSource Source;
            public SoundCue Cue;
            public int Generation;
            public float Volume;
            public float Fade;
            public float FadeSpeed;
            public bool IsHeld;
        }

        private struct MusicVoice
        {
            public AudioSource Source;
            public float Volume;
            public float Level;
            public float Target;
            public float Speed;
        }

        private sealed class CueMemory
        {
            public int LastClip { get; set; } = NoClip;
            public double LastTime { get; set; }
        }
    }
}
