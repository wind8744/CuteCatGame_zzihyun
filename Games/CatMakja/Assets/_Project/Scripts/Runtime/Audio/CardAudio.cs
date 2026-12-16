using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Audio
{
    /// <summary>
    /// 경기 씬의 카드와 화면의 소리: 결과 카드의 달리기와 승패의 곡, 새 소식, 얻은 소품, 연습의 장면, 중계 자막. 카드를 모르고 EventBus 만 듣는다.
    /// </summary>
    public sealed class CardAudio : MonoBehaviour
    {
        private const float RaceStopSeconds = 0.04f;

        // 왕관 말고 소식의 갈래 수
        private const int SmallNews = 3;

        [SerializeField] private AudioSetAsset _set;

        private readonly SoundId[] _news = new SoundId[SmallNews];
        private SoundPlayer _player;
        private EventBus _bus;
        private SoundHandle _race;
        private MatchNews _latest;
        private int _newsCount;
        private int _newsPlayed;
        private bool _isCrownDue;
        private bool _isShown;
        private bool _isRevealed;
        private float _sinceReveal;
        private int _results;
        private bool _isNewScene;
        private int _lastScene = -1;

        private void OnEnable()
        {
            GameServices.EnsureRegistered();
            _player = GameAudio.EnsureStarted();
            _bus = Services.Get<EventBus>();
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<ResultReady>(OnResultReady);
            _bus.Subscribe<MatchEnded>(OnMatchEnded);
            _bus.Subscribe<ResultRevealed>(OnResultRevealed);
            _bus.Subscribe<RewardShown>(OnRewardShown);
            _bus.Subscribe<PracticeStep>(OnPracticeStep);
            _bus.Subscribe<CommentaryShown>(OnCommentaryShown);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<ResultReady>(OnResultReady);
            _bus.Unsubscribe<MatchEnded>(OnMatchEnded);
            _bus.Unsubscribe<ResultRevealed>(OnResultRevealed);
            _bus.Unsubscribe<RewardShown>(OnRewardShown);
            _bus.Unsubscribe<PracticeStep>(OnPracticeStep);
            _bus.Unsubscribe<CommentaryShown>(OnCommentaryShown);
            if (_player != null) _player.Stop(_race);
        }

        private void Update()
        {
            if (!_isShown) return;

            // 결과의 짧은 곡이 끝나면 잔잔한 곡으로 이어, 화면을 오래 봐도 조용해지지 않는다
            if (!_player.IsMusicPlaying) _player.PlayMusic(_set.TitleMusic, _set.MusicVolume, true, _set.MusicFadeSeconds);
            if (!_isRevealed) return;
            _sinceReveal += Time.unscaledDeltaTime;
            if (_newsPlayed < _newsCount && _sinceReveal >= _set.NewsDelay + _set.NewsGap * _newsPlayed) Play(_news[_newsPlayed++]);
            if (_isCrownDue && _sinceReveal >= _set.CrownDelay)
            {
                _isCrownDue = false;
                Announce(SoundId.NewsCrown);
            }
        }

        private void Play(SoundId id)
        {
            _player.Play(_set.Get(id));
        }

        // 나팔이 끝까지 들리게 음악이 물러난다
        private void Announce(SoundId id)
        {
            _set.CallDip.Apply(_player);
            Play(id);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _player.Stop(_race);
            _isShown = false;
            _isRevealed = false;
            _isNewScene = true;
        }

        private void OnResultReady(ResultReady ready)
        {
            _latest = ready.News;
        }

        // 카드가 뜨는 순간 승패가 보인다. 곡도 그때 나오고, 달리는 동안의 북은 그 밑에 낮게 깔린다.
        private void OnMatchEnded(MatchEnded message)
        {
            _isShown = true;
            _isRevealed = false;
            _player.PlayMusic(_set.GetResultMusic(message.PlayerWon, _results++), _set.MusicVolume, false, 0f);
            _race = _player.Play(_set.Get(SoundId.RaceRoll));
        }

        private void OnResultRevealed(ResultRevealed message)
        {
            // 두 기록이 찍힌다. 높이가 없는 소리라 흐르는 곡과 부딪치지 않는다.
            _player.Stop(_race, RaceStopSeconds);
            Play(SoundId.RaceEnd);

            // 같은 갈래는 몇 개여도 한 번만 울린다
            _newsCount = 0;
            _newsPlayed = 0;
            _sinceReveal = 0f;
            _isRevealed = true;
            _isCrownDue = _latest.IsCrowned;
            if (!_latest.Stickers.IsEmpty) _news[_newsCount++] = SoundId.NewsSticker;
            if (_latest.IsStamped) _news[_newsCount++] = SoundId.NewsStamp;
            if (_latest.IsRunRecord || _latest.IsHoldRecord) _news[_newsCount++] = SoundId.NewsRecord;
        }

        private void OnRewardShown(RewardShown message)
        {
            Announce(SoundId.ItemGet);
            Play(SoundId.Confetti);
        }

        // 장면을 여는 MatchBegan 이 먼저 온다
        private void OnPracticeStep(PracticeStep step)
        {
            if (_isNewScene) Play(step.Index == _lastScene ? SoundId.PracticeRetry : SoundId.PracticeNext);
            else if (step.IsDone && step.Index == step.Count - 1) Announce(SoundId.PracticeDone);
            else if (step.IsDone) Play(SoundId.PracticeGood);
            _isNewScene = false;
            _lastScene = step.Index;
        }

        private void OnCommentaryShown(CommentaryShown line)
        {
            Play(SoundId.UiCaption);
        }
    }
}
