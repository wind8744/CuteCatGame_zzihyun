using UnityEngine;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 씬의 효과음이 모두 지나는 곳. 한 프레임의 청을 모아 두었다가 그 끝(LateUpdate)에 하나만 튼다 (M10e §2.1).
    /// - 겹치면 층이 높은 것 하나, 같은 층이면 나중 것이다. 덧붙는 소리(IsExtra)만 함께 난다.
    /// - 단추의 톡은 한 프레임 기다린다. 그 단추가 한 일(창, 동전, 거절)의 소리가 이 프레임이나 다음 프레임에 나면 톡은 나지 않는다
    ///   (확인 창은 답을 누른 다음 프레임에 닫힌다).
    /// - 큰 소리 바로 다음 프레임의 UI 소리도 같은 누름의 뒤끝이라 나지 않는다 (지도의 휙 뒤에 닫히는 창).
    /// - 이어 하기는 짧은 틈 안의 다음 것이 한 칸 오른다.
    /// - 정산의 징글은 자장가 위에 얹히고, 아침이 오면 둘 다 줄어 사라진다.
    /// 시간은 실제 시간이라 멈춘 시계(창)에서도 난다. 할당이 없다.
    /// </summary>
    public sealed class SoundBoard : MonoBehaviour
    {
        // 누름 하나가 이어지는 프레임. 창은 답을 받은 다음 프레임에 닫힌다
        private const int SamePressFrames = 1;

        // 아침이 끊을 수 있는 것: 잠과 정산
        private const int DayJingleSlots = 2;

        private readonly SoundHandle[] _dayJingles = new SoundHandle[DayJingleSlots];

        [SerializeField] private AudioSetAsset _audio;

        private SoundPlayer _player;
        private SoundId _pick;
        private SoundId _extra;
        private double _chainTime;
        private int _chainStep;
        private int _tapFrame;
        private int _loudFrame;
        private int _nextDayJingle;
        private bool _hasPick;
        private bool _hasExtra;
        private bool _hasTap;
        private bool _hasChain;

        /// <summary>이 씬이 쓰는 소리와 수치.</summary>
        public AudioSetAsset Audio => _audio;

        private void Awake()
        {
            _loudFrame = -SamePressFrames - 1;
            _player = Services.Get<SoundPlayer>();
            _audio.Prepare(_player);
        }

        // 이 프레임의 사건이 다 온 뒤에 고른다
        private void LateUpdate()
        {
            if (_hasPick)
            {
                _hasPick = false;
                _hasTap = false;
                PlayPick();
            }
            else if (_hasTap && Time.frameCount - _tapFrame >= SamePressFrames)
            {
                _hasTap = false;
                Play(SoundId.UiTap);
            }

            if (_hasExtra)
            {
                _hasExtra = false;
                Play(_extra);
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

        private void PlayPick()
        {
            SoundTier tier = _audio.Get(_pick).Tier;
            if (tier <= SoundTier.Ui)
            {
                if (Time.frameCount - _loudFrame > SamePressFrames)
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
            if (_audio.Get(_pick).EndsDayJingles)
            {
                for (int i = 0; i < _dayJingles.Length; i++)
                {
                    _player.Stop(_dayJingles[i], _audio.JingleCutSeconds);
                }
            }

            _dayJingles[_nextDayJingle] = Play(_pick);
            _nextDayJingle = (_nextDayJingle + 1) % _dayJingles.Length;
        }

        private SoundHandle Play(SoundId id)
        {
            SoundEntry entry = _audio.Get(id);
            SoundCue cue = entry.GetCue(entry.CueCount > 1 ? NextChainStep(entry.CueCount) : 0);
            SoundHandle handle = _player.Play(cue);
            if (entry.Tier == SoundTier.Mid)
            {
                _player.DipMusic(_audio.MidDipScale, _audio.MidDipSeconds, _audio.DipReturnSeconds);
            }
            else if (entry.Tier == SoundTier.Big)
            {
                _player.DipMusic(_audio.BigDipScale, cue.GetClip(0).length, _audio.DipReturnSeconds);
            }

            return handle;
        }

        // 거두다가 주워도 이어진다: 이어 하기는 종류를 가리지 않고 하나다
        private int NextChainStep(int count)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            bool isLinked = _hasChain && now - _chainTime <= _audio.ChainSeconds;
            _chainStep = isLinked ? Mathf.Min(_chainStep + 1, count - 1) : 0;
            _chainTime = now;
            _hasChain = true;
            return _chainStep;
        }
    }
}
