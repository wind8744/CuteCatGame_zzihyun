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
    /// 음악: 한 곡씩이고 다른 곡으로 바꾸면 겹쳐 넘어간다. 곡에 길이가 같은 층을 하나 얹어 나중에 올릴 수 있고, 높이를 올리거나 큰 소리 앞에서 잠깐 물러나게 할 수 있다.
    /// 환경음: 정해진 수의 자리(기본 셋)에 고리를 하나씩 깔아 둔다. 자리마다 따로 겹쳐 넘어가고 크기를 바꾼다. 효과음과 자리를 나눠 쓰지 않아 끊기지 않는다. 부른 때마다 고리의 아무 데서나 시작한다.
    /// 배경(음악과 환경음)을 물리는 길은 셋이고 따로 곱한다: SetMusicDuck (일시정지), DipMusic (큰 소리 앞에서 잠깐), SetBackdropScale (다른 앱의 음악).
    /// 음량은 기기 설정(DeviceSettings)의 둘을 매 프레임 따르고 제곱해서 곱한다: 귀는 곱으로 듣기 때문에 그대로 곱하면 5단계의 위 셋이 비슷하고 맨 아래에서 뚝 떨어진다.
    /// 1 은 그대로 1, 0 은 0 이다. 환경음은 효과음의 음량을 따른다 (음악을 꺼도 바람과 물은 남는다).
    /// 씬을 넘어 살아 있는 오브젝트 하나다 (씬을 여는 단추의 소리가 잘리지 않게). Create 로 만들고 Services 에 올린다.
    /// Prepare 를 지난 소리를 트는 것은 할당하지 않는다. 시간은 배속(timeScale)을 따르지 않는다.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        /// <summary>효과음 자리의 기본 수.</summary>
        public const int DefaultVoices = 16;

        /// <summary>환경음 자리의 기본 수 (바탕, 날씨, 가까운 것).</summary>
        public const int DefaultAmbientSlots = 3;

        private const string ObjectName = "SoundPlayer";
        private const int MusicSources = 2;
        private const int NoClip = -1;
        private const int NoVoice = -1;
        private const float MinPitch = 0.1f;

        // 물러날 때는 큰 소리의 첫머리를 비켜 주게 빠르다 (초)
        private const float DipAttackSeconds = 0.04f;

        // 곡과 층을 같은 표본에서 시작시키려고 소리 장치의 시계로 조금 뒤를 예약한다 (초). 한 프레임이 늦어도 남는 길이다.
        private const double ScheduleLead = 0.1;

        private readonly Dictionary<SoundCue, CueMemory> _memory = new Dictionary<SoundCue, CueMemory>();
        private Voice[] _voices;
        private MusicVoice[] _music;
        private AmbientBed _ambient;
        private DeviceSettings _settings;
        private System.Random _random;
        private int _currentMusic;
        private int _nextGeneration;
        private bool _isPaused;
        private bool _isSuspended;
        private float _dip = 1f;
        private float _dipTarget = 1f;
        private float _dipHold;
        private float _dipReturnSpeed;
        private float _duck = 1f;
        private float _duckTarget = 1f;
        private float _duckSpeed;
        private float _backdrop = 1f;
        private float _backdropTarget = 1f;
        private float _backdropSpeed;

        /// <summary>효과음 하나가 실제로 나기 시작했다 (테스트와 자막이 듣는다): 소리, 변형, 설정을 곱한 음량, 높이.</summary>
        public event Action<SoundCue, AudioClip, float, float> Played;

        /// <summary>지금 곡. 없으면 null.</summary>
        public AudioClip CurrentMusic => _music[_currentMusic].Target > 0f ? _music[_currentMusic].Source.clip : null;

        /// <summary>지금 곡이 실제로 나고 있으면 true.</summary>
        public bool IsMusicPlaying => CurrentMusic != null && (_music[_currentMusic].IsPending || _music[_currentMusic].Source.isPlaying);

        /// <summary>지금 곡의 층이 올라온 정도 (0..1). 층이 없으면 0.</summary>
        public float MusicLayerLevel => CurrentMusic != null ? _music[_currentMusic].LayerLevel : 0f;

        /// <summary>지금 곡의 높이(와 빠르기). 1 이 원래다.</summary>
        public float MusicPitch => CurrentMusic != null ? _music[_currentMusic].Pitch : 1f;

        /// <summary>음악이 잠깐 물러난 정도 (DipMusic). 1 이면 물러나지 않았다.</summary>
        public float MusicDip => _dip;

        /// <summary>배경(음악과 환경음)을 통째로 줄여 둔 정도 (SetBackdropScale). 1 이면 줄이지 않았다.</summary>
        public float BackdropScale => _backdrop;

        /// <summary>환경음 자리의 수.</summary>
        public int AmbientSlots => _ambient.Slots;

        /// <summary>앱이 뒤로 가 소리가 전부 멈춰 있으면 true.</summary>
        public bool IsSuspended => _isSuspended;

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
        public static SoundPlayer Create(DeviceSettings settings, int voices = DefaultVoices, int ambientSlots = DefaultAmbientSlots)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (voices <= 0) throw new ArgumentOutOfRangeException(nameof(voices), voices, "효과음 자리는 하나 이상이어야 한다");
            if (ambientSlots < 0) throw new ArgumentOutOfRangeException(nameof(ambientSlots), ambientSlots, "환경음 자리의 수는 0 이상이어야 한다");
            var player = new GameObject(ObjectName).AddComponent<SoundPlayer>();
            DontDestroyOnLoad(player.gameObject);
            player.Init(settings, voices, ambientSlots);
            return player;
        }

        private void Init(DeviceSettings settings, int voices, int ambientSlots)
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
                _music[i].Layer = AddSource();
            }

            _ambient = new AmbientBed(ambientSlots, AddSource, Unload, _random);
        }

        private void OnEnable()
        {
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
        }

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
        }

        // 앱이 뒤로 가면 그 자리에 멈췄다가, 돌아오면 그 자리에서 잇는다
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Suspend();
            else Unsuspend();
        }

        private void Update()
        {
            if (_isSuspended) return;
            float deltaTime = Time.unscaledDeltaTime;
            UpdateVoices(deltaTime);
            UpdateMusic(deltaTime);
            _ambient.Update(deltaTime, BackdropGain() * Gain(_settings.SfxVolume));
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
            voice.VolumeTarget = voice.Volume;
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
            source.volume = voice.Volume * Gain(_settings.SfxVolume);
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
            voice.VolumeTarget = voice.Volume;
            voice.Source.pitch = Mathf.Max(MinPitch, pitch);
        }

        /// <summary>나고 있는 소리의 크기를 seconds 동안 volume 으로 옮긴다 (긴 징글이 뒤따르는 것에 자리를 내줄 때). 소리의 음량에 곱하고 높이는 그대로다.</summary>
        public void SetSoundVolume(SoundHandle handle, float volume, float seconds)
        {
            if (!IsPlaying(handle)) return;
            ref Voice voice = ref _voices[handle.Voice];
            voice.VolumeTarget = voice.Cue.Volume * volume;
            voice.VolumeSpeed = seconds > 0f ? Mathf.Abs(voice.VolumeTarget - voice.Volume) / seconds : 0f;
            if (seconds <= 0f) voice.Volume = voice.VolumeTarget;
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

        /// <summary>앱이 뒤로 갔다: 나고 있는 소리를 전부 그 자리에 멈춘다. 유니티가 부르는 OnApplicationPause 가 쓴다.</summary>
        public void Suspend()
        {
            if (_isSuspended) return;
            _isSuspended = true;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Cue != null) _voices[i].Source.Pause();
            }

            for (int i = 0; i < _music.Length; i++)
            {
                _music[i].Source.Pause();
                _music[i].Layer.Pause();
            }

            _ambient.Suspend();
        }

        /// <summary>앱이 돌아왔다: 멈춘 자리에서 잇는다. 그 전에 일시정지로 멈춰 둔 효과음은 그대로 멈춰 있다.</summary>
        public void Unsuspend()
        {
            if (!_isSuspended) return;
            _isSuspended = false;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Cue != null && !_voices[i].IsHeld) _voices[i].Source.UnPause();
            }

            for (int i = 0; i < _music.Length; i++)
            {
                _music[i].Source.UnPause();
                _music[i].Layer.UnPause();
            }

            _ambient.Unsuspend();
        }

        /// <summary>곡을 바꾼다. 같은 곡이 이미 나고 있으면 아무것도 하지 않는다. 앞 곡은 fadeSeconds 동안 줄고 새 곡은 그동안 커진다.</summary>
        public void PlayMusic(AudioClip clip, float volume, bool loop, float fadeSeconds)
        {
            if (clip == null) throw new ArgumentNullException(nameof(clip));
            if (CurrentMusic == clip && IsMusicPlaying) return;
            ref MusicVoice next = ref NextMusic(clip, volume, loop, fadeSeconds);
            next.Source.Play();
        }

        /// <summary>
        /// 층이 있는 곡을 고리로 튼다. layer 는 clip 과 길이가 같아야 하고, 들리지 않는 채로 같은 표본에서 함께 흐르다가 SetMusicLayer 로 올라온다.
        /// startSeconds 는 곡의 어디서 시작할지다 (같은 곡을 다시 틀 때 늘 같은 첫머리가 나오지 않게).
        /// 어긋나지 않게 두 파일이 다 읽힌 뒤 시작하므로, 미리 읽지 않은 파일이면 잠깐 늦는다. 미리 읽지 않는 파일은 끝나면 메모리에서 내린다.
        /// </summary>
        public void PlayLayeredMusic(AudioClip clip, AudioClip layer, float volume, float fadeSeconds, float startSeconds = 0f)
        {
            CheckLayer(clip, layer);
            if (CurrentMusic == clip && IsMusicPlaying) return;
            StartLayered(clip, layer, volume, fadeSeconds, (int)(Mathf.Max(0f, startSeconds) * clip.frequency) % clip.samples, false);
        }

        /// <summary>
        /// 층이 있는 곡으로 바꾸되 앞 곡이 가 있는 자리에서 잇는다 (빠르기와 화음이 같은 편곡끼리: 겹치는 동안 마디가 어긋나지 않는다).
        /// 앞 곡이 없거나, 두 파일을 읽는 사이에 앞 곡이 끝났으면 처음부터 시작한다. 나머지는 PlayLayeredMusic 과 같다.
        /// </summary>
        public void ContinueLayeredMusic(AudioClip clip, AudioClip layer, float volume, float fadeSeconds)
        {
            CheckLayer(clip, layer);
            if (CurrentMusic == clip && IsMusicPlaying) return;
            StartLayered(clip, layer, volume, fadeSeconds, 0, true);
        }

        /// <summary>지금 곡의 층을 seconds 동안 level (0..1) 로 올리거나 내린다. 층이 없는 곡이면 들리는 것이 없다.</summary>
        public void SetMusicLayer(float level, float seconds)
        {
            ref MusicVoice current = ref _music[_currentMusic];
            current.LayerTarget = Mathf.Clamp01(level);
            current.LayerSpeed = seconds > 0f ? Mathf.Abs(current.LayerTarget - current.LayerLevel) / seconds : 0f;
            if (seconds <= 0f) current.LayerLevel = current.LayerTarget;
        }

        /// <summary>지금 곡의 높이와 빠르기를 seconds 동안 바꾼다. 새 곡은 늘 1 에서 시작한다.</summary>
        public void SetMusicPitch(float pitch, float seconds)
        {
            ref MusicVoice current = ref _music[_currentMusic];
            current.PitchTarget = Mathf.Max(MinPitch, pitch);
            current.PitchSpeed = seconds > 0f ? Mathf.Abs(current.PitchTarget - current.Pitch) / seconds : 0f;
            if (seconds <= 0f) current.Pitch = current.PitchTarget;
        }

        /// <summary>
        /// 지금 곡의 크기를 seconds 동안 volume 으로 옮긴다 (실내에 들어가 곡만 작아질 때). 환경음은 그대로다. PlayMusic 이 받은 크기를 바꾸는 것이라 새 곡은 제 크기로 시작한다.
        /// </summary>
        public void SetMusicVolume(float volume, float seconds)
        {
            ref MusicVoice current = ref _music[_currentMusic];
            current.VolumeTarget = volume;
            current.VolumeSpeed = seconds > 0f ? Mathf.Abs(volume - current.Volume) / seconds : 0f;
            if (seconds <= 0f) current.Volume = volume;
        }

        /// <summary>
        /// 큰 소리에 자리를 내준다: 음악과 환경음을 곧바로 scale 배로 낮춰 holdSeconds 동안 두었다가 returnSeconds 에 걸쳐 저절로 돌아온다.
        /// 겹쳐 부르면 더 낮은 쪽과 더 긴 쪽을 따른다. SetMusicDuck, SetBackdropScale 과는 따로 곱한다.
        /// </summary>
        public void DipMusic(float scale, float holdSeconds, float returnSeconds)
        {
            scale = Mathf.Clamp01(scale);
            _dipTarget = _dipHold > 0f ? Mathf.Min(_dipTarget, scale) : Mathf.Min(_dip, scale);
            _dipHold = Mathf.Max(_dipHold, holdSeconds);
            _dipReturnSpeed = returnSeconds > 0f ? (1f - _dipTarget) / returnSeconds : 0f;
        }

        /// <summary>음악을 fadeSeconds 동안 줄여 끝낸다.</summary>
        public void StopMusic(float fadeSeconds)
        {
            ref MusicVoice current = ref _music[_currentMusic];
            current.Target = 0f;
            current.Speed = fadeSeconds > 0f ? 1f / fadeSeconds : 0f;
            if (fadeSeconds <= 0f) ReleaseMusic(ref current);
        }

        /// <summary>음악과 환경음을 잠시 낮춘다 (일시정지, 결과). 1 이 원래 크기다.</summary>
        public void SetMusicDuck(float scale, float seconds)
        {
            _duckTarget = Mathf.Clamp01(scale);
            _duckSpeed = seconds > 0f ? Mathf.Abs(_duckTarget - _duck) / seconds : 0f;
            if (seconds <= 0f) _duck = _duckTarget;
        }

        /// <summary>
        /// 배경(음악과 환경음)을 seconds 동안 scale (0..1) 로 줄이거나 되돌린다. 다른 앱의 음악이 나는 동안 0 으로 비켜 줄 때 쓴다. 효과음은 그대로다.
        /// SetMusicDuck 과 DipMusic 과는 따로 곱해 서로를 풀지 않는다. 곡과 고리는 들리지 않는 채로 흘러, 되돌리면 이어진다.
        /// </summary>
        public void SetBackdropScale(float scale, float seconds)
        {
            _backdropTarget = Mathf.Clamp01(scale);
            _backdropSpeed = seconds > 0f ? Mathf.Abs(_backdropTarget - _backdrop) / seconds : 0f;
            if (seconds <= 0f) _backdrop = _backdropTarget;
        }

        /// <summary>
        /// 그 자리(0 부터)의 환경음을 clip 의 고리로 바꾼다. 앞의 것은 fadeSeconds 동안 줄고 새것은 그동안 커진다.
        /// 이미 그 소리면 끊지 않고 크기만 그동안 volume 으로 옮긴다. 아직 줄고 있는 앞의 소리로 돌아가면 그 자리에서 다시 커진다.
        /// 넘어가는 중에 셋째를 불러도 끊기지 않고, 그 자리에서 줄던 것이 모두 fadeSeconds 안에 끝난다.
        /// 미리 읽지 않은 파일이면 다 읽힌 뒤에 커지기 시작하고, 끝나면 메모리에서 내린다.
        /// </summary>
        public void PlayAmbient(int slot, AudioClip clip, float volume, float fadeSeconds)
        {
            if (clip == null) throw new ArgumentNullException(nameof(clip));
            _ambient.Play(slot, clip, volume, fadeSeconds);
        }

        /// <summary>그 자리의 환경음의 크기를 seconds 동안 바꾼다 (물가에 다가갈 때). 비어 있는 자리면 아무 일도 없다.</summary>
        public void SetAmbientVolume(int slot, float volume, float seconds)
        {
            _ambient.SetVolume(slot, volume, seconds);
        }

        /// <summary>그 자리의 환경음을 fadeSeconds 동안 줄여 끝낸다. 넘어가던 중이면 앞의 것도 그 안에 끝난다.</summary>
        public void StopAmbient(int slot, float fadeSeconds)
        {
            _ambient.Stop(slot, fadeSeconds);
        }

        /// <summary>그 자리의 환경음. 없거나 끝나는 중이면 null.</summary>
        public AudioClip GetAmbient(int slot)
        {
            return _ambient.GetClip(slot);
        }

        /// <summary>그 자리의 환경음이 지금 얼마나 큰가 (부른 크기 × 넘어가는 정도). 설정의 음량과 배경의 물러남은 곱하지 않았다.</summary>
        public float GetAmbientVolume(int slot)
        {
            return _ambient.GetVolume(slot);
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

                voice.Volume = Approach(voice.Volume, voice.VolumeTarget, voice.VolumeSpeed, deltaTime);
                voice.Source.volume = voice.Volume * voice.Fade * Gain(_settings.SfxVolume);
            }
        }

        private void UpdateMusic(float deltaTime)
        {
            _duck = Mathf.MoveTowards(_duck, _duckTarget, _duckSpeed * deltaTime);
            _backdrop = Mathf.MoveTowards(_backdrop, _backdropTarget, _backdropSpeed * deltaTime);
            UpdateDip(deltaTime);
            for (int i = 0; i < _music.Length; i++)
            {
                ref MusicVoice music = ref _music[i];
                if (music.Source.clip == null) continue;
                if (music.IsPending && !TryStart(ref music)) continue;
                music.Volume = Approach(music.Volume, music.VolumeTarget, music.VolumeSpeed, deltaTime);
                music.Level = Approach(music.Level, music.Target, music.Speed, deltaTime);
                music.LayerLevel = Approach(music.LayerLevel, music.LayerTarget, music.LayerSpeed, deltaTime);
                music.Pitch = Approach(music.Pitch, music.PitchTarget, music.PitchSpeed, deltaTime);
                Apply(music);

                // 소리 장치가 바뀌면 이 자리에서 잇는다 (OnAudioConfigurationChanged)
                music.IsSounding = music.Source.isPlaying;
                if (music.IsSounding) music.Sample = music.Source.timeSamples;

                // 다 줄어든 곡은 놓아 준다 (스트리밍하던 파일을 닫는다)
                if (music.Level <= 0f && music.Target <= 0f) ReleaseMusic(ref music);
            }
        }

        private void UpdateDip(float deltaTime)
        {
            if (_dipHold > 0f)
            {
                _dipHold -= deltaTime;
                _dip = Mathf.MoveTowards(_dip, _dipTarget, deltaTime / DipAttackSeconds);
                return;
            }

            _dip = _dipReturnSpeed > 0f ? Mathf.MoveTowards(_dip, 1f, _dipReturnSpeed * deltaTime) : 1f;
        }

        private static void CheckLayer(AudioClip clip, AudioClip layer)
        {
            if (clip == null) throw new ArgumentNullException(nameof(clip));
            if (layer == null) throw new ArgumentNullException(nameof(layer));
            if (layer.samples != clip.samples) throw new ArgumentException($"층의 길이가 곡과 다르다: {layer.name} {layer.samples}, {clip.name} {clip.samples}", nameof(layer));
        }

        private void StartLayered(AudioClip clip, AudioClip layer, float volume, float fadeSeconds, int start, bool isFollowing)
        {
            ref MusicVoice next = ref NextMusic(clip, volume, true, fadeSeconds);
            next.Layer.clip = layer;
            next.Layer.loop = true;
            next.Layer.volume = 0f;
            next.Start = start;
            next.IsFollowing = isFollowing;
            next.IsPending = true;
            clip.LoadAudioData();
            layer.LoadAudioData();
            TryStart(ref next);
        }

        // 앞 곡을 줄이고 다음 자리를 비워 새 곡을 앉힌다. 트는 것은 부른 쪽이 한다. 이미 더 빨리 끝나는 중인 앞 곡(StopMusic)은 그대로 둔다.
        private ref MusicVoice NextMusic(AudioClip clip, float volume, bool loop, float fadeSeconds)
        {
            ref MusicVoice last = ref _music[_currentMusic];
            bool isEndingSooner = fadeSeconds > 0f && last.Target <= 0f && last.Speed * fadeSeconds > 1f;
            if (!isEndingSooner) StopMusic(fadeSeconds);
            _currentMusic = (_currentMusic + 1) % MusicSources;
            ref MusicVoice next = ref _music[_currentMusic];
            ReleaseMusic(ref next);
            next.Volume = volume;
            next.VolumeTarget = volume;
            next.VolumeSpeed = 0f;
            next.Target = 1f;
            next.Level = fadeSeconds > 0f ? 0f : 1f;
            next.Speed = fadeSeconds > 0f ? 1f / fadeSeconds : 0f;
            next.LayerLevel = 0f;
            next.LayerTarget = 0f;
            next.LayerSpeed = 0f;
            next.Pitch = 1f;
            next.PitchTarget = 1f;
            next.PitchSpeed = 0f;
            next.Start = 0;
            next.IsFollowing = false;
            next.Sample = 0;
            next.IsSounding = true;
            next.Source.clip = clip;
            next.Source.loop = loop;
            Apply(next);
            return ref next;
        }

        // 곡과 층이 다 읽혔으면 같은 때에 시작하도록 예약한다
        private bool TryStart(ref MusicVoice music)
        {
            AudioClip clip = music.Source.clip;
            AudioClip layer = music.Layer.clip;
            if (clip.loadState == AudioDataLoadState.Loading || layer.loadState == AudioDataLoadState.Loading) return false;
            music.IsPending = false;
            StartTogether(music, music.IsFollowing ? PlaceAfterLast(clip) : music.Start);
            return true;
        }

        // 예약한 때에 앞 곡이 가 있을 표본. 앞 곡이 이미 끝났으면 처음이다.
        private int PlaceAfterLast(AudioClip clip)
        {
            AudioSource last = _music[(_currentMusic + 1) % MusicSources].Source;
            if (last.clip == null || !last.isPlaying) return 0;
            double seconds = (double)last.timeSamples / last.clip.frequency + ScheduleLead * last.pitch;
            return (int)(seconds * clip.frequency) % clip.samples;
        }

        private static void StartTogether(in MusicVoice music, int sample)
        {
            double at = AudioSettings.dspTime + ScheduleLead;
            music.Source.timeSamples = sample;
            music.Source.PlayScheduled(at);
            if (music.Layer.clip == null) return;
            music.Layer.timeSamples = sample;
            music.Layer.PlayScheduled(at);
        }

        // 설정의 음량(칸)이 실제로 곱하는 크기. 저장된 값은 칸 그대로다
        private static float Gain(float setting)
        {
            return setting * setting;
        }

        // 음악과 환경음에 함께 곱하는 것 전부 (설정의 음량은 서로 다르다)
        private float BackdropGain()
        {
            return _duck * _dip * _backdrop;
        }

        private void Apply(in MusicVoice music)
        {
            float gain = music.Volume * music.Level * BackdropGain() * Gain(_settings.MusicVolume);
            music.Source.volume = gain;
            music.Source.pitch = music.Pitch;
            if (music.Layer.clip == null) return;
            music.Layer.volume = gain * music.LayerLevel;
            music.Layer.pitch = music.Pitch;
        }

        private void ReleaseMusic(ref MusicVoice music)
        {
            AudioClip clip = music.Source.clip;
            AudioClip layer = music.Layer.clip;
            music.Level = 0f;
            music.IsPending = false;
            music.Source.Stop();
            music.Source.clip = null;
            music.Layer.Stop();
            music.Layer.clip = null;
            if (layer == null) return;
            Unload(clip);
            Unload(layer);
        }

        // 층이 있는 곡과 환경음은 통째로 메모리에 올린다. 미리 읽지 않는 파일이면 쓰고 나서 내린다 (같은 소리가 옆자리에서 다시 시작했으면 둔다).
        private void Unload(AudioClip clip)
        {
            if (clip.preloadAudioData) return;
            foreach (MusicVoice music in _music)
            {
                if (music.Source.clip == clip || music.Layer.clip == clip) return;
            }

            if (_ambient.Uses(clip)) return;
            clip.UnloadAudioData();
        }

        internal static float Approach(float value, float target, float speed, float deltaTime)
        {
            return speed > 0f ? Mathf.MoveTowards(value, target, speed * deltaTime) : target;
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

        // 이어폰을 꽂거나 빼면 모든 소리가 멈춘 채 남는다. 음악은 멈춘 자리에서 층과 함께 이어 튼다 (고리 소리는 UpdateVoices 가, 환경음은 AmbientBed 가 잇는다).
        // 고리가 아닌 곡은 이미 끝난 것이면 두고, 나던 중이었으면 잇는다.
        private void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            ref MusicVoice current = ref _music[_currentMusic];
            AudioSource source = current.Source;
            if (CurrentMusic == null || current.IsPending || source.isPlaying || (!source.loop && !current.IsSounding)) return;
            if (current.Layer.clip != null)
            {
                StartTogether(current, current.Sample);
                return;
            }

            source.Play();
            source.timeSamples = current.Sample;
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
            public float VolumeTarget;
            public float VolumeSpeed;
            public float Fade;
            public float FadeSpeed;
            public bool IsHeld;
        }

        private struct MusicVoice
        {
            public AudioSource Source;
            public AudioSource Layer;
            public float Volume;
            public float VolumeTarget;
            public float VolumeSpeed;
            public float Level;
            public float Target;
            public float Speed;
            public float LayerLevel;
            public float LayerTarget;
            public float LayerSpeed;
            public float Pitch;
            public float PitchTarget;
            public float PitchSpeed;
            public int Start;
            public int Sample;
            public bool IsPending;
            public bool IsFollowing;
            public bool IsSounding;
        }

        private sealed class CueMemory
        {
            public int LastClip { get; set; } = NoClip;
            public double LastTime { get; set; }
        }
    }
}
