using UnityEngine;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 씬의 효과음이 모두 지나는 곳. 한 프레임의 청을 모아 두었다가 그 끝(LateUpdate)에 하나만 튼다 (M10e §2.1).
    /// - 겹치면 층이 높은 것 하나, 같은 층이면 나중 것이다. 덧붙는 소리(IsExtra)만 함께 난다.
    /// - 단추의 톡은 한 프레임 기다린다. 그 단추가 한 일(창, 동전, 거절)의 소리가 이 프레임이나 다음 프레임에 나면 톡은 나지 않는다
    ///   (확인 창은 답을 누른 다음 프레임에 닫힌다).
    /// - 큰 소리 바로 다음 프레임의 UI 소리도 같은 누름의 뒤끝이라 나지 않는다 (지도의 휙 뒤에 닫히는 창).
    /// - 이어 하기는 짧은 틈 안의 다음 것이 한 칸 오른다. 꼭대기에 닿은 뒤로는 위의 세 음을 오르내린다.
    /// - 목소리는 고르기에서 겨루지 않고 효과음 위에 얹힌다: 하트와 음메, 냠냠과 냐앙은 함께 난다. 입마다 하나씩 나는 규칙은 VoiceMouths 에 있다.
    ///   다만 누름에 답한 목소리가 난 프레임과 그 다음 프레임에는 UI 소리와 톡이 비켜 준다 (말을 걸면 창 여는 소리 대신 "브릅").
    /// - 걸음은 맨 뒤다: 같은 프레임에 다른 것이 나면 걸음이 빠지고, 걸음은 아무것도 밀어내지 않는다.
    /// - 정산의 징글이 나면 자장가가 크게 물러나고, 아침이 오면 둘 다 줄어 사라진다.
    /// - 큰 징글은 하나씩이다: 새것이 나면 앞의 것이 줄어 사라진다. 두 가락이 섞이지 않고, 겹쳐 넘치지도 않는다.
    /// - 중간과 큰 소리가 들리면 곡이 물러난다. 나지 않았거나 효과음 음량이 0 이면 그대로다.
    /// - 진동은 실제로 난 소리의 값을 따른다 (SoundEntry.Vibration). 효과음 음량이 0 이어도 난다 (다른 설정이다).
    /// 시간은 실제 시간이라 멈춘 시계(창)에서도 난다. 할당이 없다.
    /// </summary>
    public sealed class SoundBoard : MonoBehaviour
    {
        // 누름 하나가 이어지는 프레임. 창은 답을 받은 다음 프레임에 닫힌다
        private const int SamePressFrames = 1;

        // 아침이 끊을 수 있는 것: 잠과 정산
        private const int DayJingleSlots = 2;

        // 이어 하기가 꼭대기에 닿은 뒤 오르내리는 폭 (칸). 위의 세 음이다
        private const int ChainSwing = 2;

        private readonly SoundHandle[] _dayJingles = new SoundHandle[DayJingleSlots];

        [SerializeField] private AudioSetAsset _audio;

        private SoundHandle _bigJingle;
        private SoundPlayer _player;
        private VoiceMouths _mouths;
        private PacedHaptics _haptics;
        private DeviceSettings _settings;
        private SoundId _pick;
        private SoundId _extra;
        private SoundId _step;
        private double _chainTime;
        private int _chainCount;
        private int _tapFrame;
        private int _loudFrame;
        private int _voiceFrame;
        private int _nextDayJingle;
        private bool _hasPick;
        private bool _hasExtra;
        private bool _hasTap;
        private bool _hasStep;
        private bool _hasChain;

        /// <summary>이 씬이 쓰는 소리와 수치.</summary>
        public AudioSetAsset Audio => _audio;

        private void Awake()
        {
            _loudFrame = -SamePressFrames - 1;
            _voiceFrame = -SamePressFrames - 1;
            _player = Services.Get<SoundPlayer>();
            _audio.Prepare(_player);
            _mouths = new VoiceMouths(_player, _audio);
            _settings = Services.Get<DeviceSettings>();
            _haptics = new PacedHaptics(Services.Get<IHaptics>(), _settings, _audio.HapticGapSeconds);
        }

        // 이 프레임의 사건이 다 온 뒤에 고른다. 목소리가 먼저다: 답했는지에 따라 UI 소리가 비켜 준다
        private void LateUpdate()
        {
            if (_mouths.Tick(Time.realtimeSinceStartupAsDouble))
            {
                _voiceFrame = Time.frameCount;
            }

            bool isQuiet = !_hasPick && !_hasExtra && _voiceFrame != Time.frameCount;
            if (_hasPick)
            {
                _hasPick = false;
                _hasTap = false;
                PlayPick();
            }
            else if (_hasTap && IsSamePress(_voiceFrame))
            {
                _hasTap = false;
            }
            else if (_hasTap && Time.frameCount - _tapFrame >= SamePressFrames)
            {
                _hasTap = false;
                isQuiet = false;
                Play(SoundId.UiTap);
            }

            if (_hasExtra)
            {
                _hasExtra = false;
                Play(_extra);
            }

            if (_hasStep)
            {
                _hasStep = false;
                if (isQuiet)
                {
                    Play(_step);
                }
            }
        }

        // 재생기는 씬을 넘어 산다. 끝내 줄 이가 사라지는 골골 고리가 타이틀까지 따라오지 않게 한다
        private void OnDisable()
        {
            // 앱이 꺼지거나 시험이 치우는 중이면 재생기가 먼저 사라졌을 수 있다
            if (_player != null)
            {
                _mouths.HushAll();
            }
        }

        /// <summary>그 소리를 청한다. 이 프레임의 끝에 겹친 것들과 견주어 난다.</summary>
        public void Request(SoundId id)
        {
            SoundEntry entry = _audio.Get(id);
            if (entry.IsExtra)
            {
                _extra = id;
                _hasExtra = true;
                return;
            }

            if (_hasPick && entry.Tier < _audio.Get(_pick).Tier)
            {
                return;
            }

            _pick = id;
            _hasPick = true;
        }

        /// <summary>단추의 톡을 청한다. 같은 누름이 낸 다른 소리가 있으면 나지 않는다.</summary>
        public void RequestTap()
        {
            _tapFrame = Time.frameCount;
            _hasTap = true;
        }

        /// <summary>그 입으로 말한다. 말하는 중이거나 쉬는 중이면 더 무거운 말만 나온다. 이 프레임의 끝이나, 미룬 만큼 뒤에 난다.</summary>
        public void Say(in VoiceLine line)
        {
            _mouths.Say(line, Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>그 id 의 입만 남기고 모두 조용히 한다.</summary>
        public void HushExcept(string id)
        {
            _mouths.HushExcept(id);
        }

        /// <summary>걸음 하나를 청한다. 같은 프레임에 다른 소리가 나면 나지 않는다.</summary>
        public void RequestStep(SoundId id)
        {
            _step = id;
            _hasStep = true;
        }

        private static bool IsSamePress(int frame)
        {
            return Time.frameCount - frame <= SamePressFrames;
        }

        private void PlayPick()
        {
            SoundTier tier = _audio.Get(_pick).Tier;
            if (tier <= SoundTier.Ui)
            {
                if (!IsSamePress(_loudFrame) && !IsSamePress(_voiceFrame))
                {
                    Play(_pick);
                }

                return;
            }

            _loudFrame = Time.frameCount;
            if (tier == SoundTier.Day)
            {
                PlayDayJingle();
                return;
            }

            Play(_pick);
        }

        private void PlayDayJingle()
        {
            bool isEnding = _audio.Get(_pick).EndsDayJingles;
            SoundHandle jingle = Play(_pick);
            for (int i = 0; i < _dayJingles.Length; i++)
            {
                if (isEnding)
                {
                    _player.Stop(_dayJingles[i], _audio.JingleCutSeconds);
                }
                else if (jingle.IsValid)
                {
                    _player.SetSoundVolume(_dayJingles[i], _audio.DayJingleUnderScale, _audio.JingleCutSeconds);
                }
            }

            _dayJingles[_nextDayJingle] = jingle;
            _nextDayJingle = (_nextDayJingle + 1) % _dayJingles.Length;
        }

        private SoundHandle Play(SoundId id)
        {
            SoundEntry entry = _audio.Get(id);
            SoundCue cue = entry.GetCue(entry.CueCount > 1 ? NextChainStep(entry.CueCount) : 0);
            SoundHandle handle = _player.Play(cue);
            if (!handle.IsValid)
            {
                // 연타에 걸러져 나지 않은 소리는 곡도 손도 건드리지 않는다
                return handle;
            }

            if (entry.Tier == SoundTier.Big)
            {
                _player.Stop(_bigJingle, _audio.JingleCutSeconds);
                _bigJingle = handle;
            }

            MakeRoom(entry.Tier, cue);
            Vibrate(entry.Vibration);
            return handle;
        }

        // 들리지 않는 소리에 곡만 작아졌다 돌아오면 까닭을 알 수 없다
        private void MakeRoom(SoundTier tier, SoundCue cue)
        {
            if (_settings.SfxVolume <= 0f)
            {
                return;
            }

            if (tier == SoundTier.Mid)
            {
                _player.DipMusic(_audio.MidDipScale, _audio.MidDipSeconds, _audio.DipReturnSeconds);
            }
            else if (tier == SoundTier.Big)
            {
                _player.DipMusic(_audio.BigDipScale, cue.GetClip(0).length, _audio.DipReturnSeconds);
            }
        }

        private void Vibrate(SoundVibration vibration)
        {
            if (vibration != SoundVibration.None)
            {
                HapticKind kind = vibration == SoundVibration.Success ? HapticKind.Success : HapticKind.Light;
                _haptics.Play(kind, Time.realtimeSinceStartupAsDouble);
            }
        }

        // 거두다가 주워도 이어진다: 이어 하기는 종류를 가리지 않고 하나다
        private int NextChainStep(int count)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            bool isLinked = _hasChain && now - _chainTime <= _audio.ChainSeconds;
            _chainCount = isLinked ? _chainCount + 1 : 0;
            _chainTime = now;
            _hasChain = true;

            int top = count - 1;
            if (_chainCount <= top)
            {
                return _chainCount;
            }

            // 꼭대기에서 같은 종소리만 되풀이되지 않게 내려갔다 올라온다: 6, 5, 4, 5, 6 …
            int swing = Mathf.Min(ChainSwing, top);
            return top - Mathf.RoundToInt(Mathf.PingPong(_chainCount - top, swing));
        }
    }
}
