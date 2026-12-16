using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기의 중계 자막 (허브 §12.1). 경기의 사건과 시간을 중계석(Commentator)에 건네고, 고른 줄의 글을 표에서 읽어 EventBus 로 낸다.
    /// 다시 보기의 사건은 MatchRunner 가 내지 않으므로 두 번 말하지 않는다. 연습에는 중계가 없다.
    /// 글은 대진 카드가 떠 있는 동안 미리 만들어 둔다 (CommentaryTexts): 달리는 동안에는 할당이 없다.
    /// 멈춘 동안 설정에서 말투나 언어를 바꾸면 이어 하는 순간 다시 만든다. 떠 있던 줄은 그대로 두고 다음 줄부터 바뀐다.
    /// </summary>
    public sealed class MatchCommentary : MonoBehaviour
    {
        [SerializeField] private MatchRunner _match;
        [SerializeField] private CommentarySetAsset _set;

        // 고양이 이름의 키 앞부분 (빌더가 채운다)
        [SerializeField] private string _nameKeyPrefix;

        private CommentaryTexts _texts;
        private EventBus _bus;
        private CommentarySettings _settings;
        private CommentaryDesk _desk;
        private Commentator _commentator;
        private MatchDirector _watched;
        private float _lastElapsed;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            _bus = Services.Get<EventBus>();
            _settings = Services.Get<CommentarySettings>();
            _texts = new CommentaryTexts(_set, _nameKeyPrefix);
            _desk = new CommentaryDesk(_set, Services.Get<CommentaryBags>(), Show);
        }

        private void OnEnable()
        {
            _desk.Cleared += OnDeskCleared;
            _match.MatchBegan += OnMatchBegan;
            _match.StageChanged += OnStageChanged;
            _match.SimEventRaised += OnSimEventRaised;
            _match.Advanced += OnAdvanced;
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            _desk.Cleared -= OnDeskCleared;
            _match.MatchBegan -= OnMatchBegan;
            _match.StageChanged -= OnStageChanged;
            _match.SimEventRaised -= OnSimEventRaised;
            _match.Advanced -= OnAdvanced;
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
        }

        private float Show(CommentaryLine line)
        {
            string text = _texts.Get(line, _match.GetPersona(line.Cat));
            _bus.Publish(new CommentaryShown(text));
            return _set.SecondsFor(text);
        }

        // 코스나 상대가 바뀌면 경기(MatchDirector)도 새것이다
        private void EnsureCommentator()
        {
            if (_watched == _match.Director) return;
            _watched = _match.Director;
            _commentator = new Commentator(_watched, _set, _desk, _match.Feel.RushSeconds);
        }

        private void OnMatchBegan()
        {
            _desk.Reset();
            _lastElapsed = _match.Elapsed;
            PrepareTexts();
        }

        private void PrepareTexts()
        {
            if (_match.IsPractice) return;
            if (!_texts.Prepare(_match.Player, _match.Partner, _match.EnemyRunner, _match.EnemyMate, _settings.Tone)) return;
            _bus.Publish(new CommentaryPrepared(_texts.AllLetters()));
        }

        private void OnPauseChanged(PauseChanged change)
        {
            if (!change.IsPaused) PrepareTexts();
        }

        private void OnStageChanged()
        {
            if (_match.IsPractice) return;
            EnsureCommentator();
            _commentator.OnStageChanged();
        }

        private void OnSimEventRaised(SimEvent e)
        {
            if (_match.IsPractice) return;
            EnsureCommentator();
            _commentator.OnSimEvent(e);
        }

        private void OnAdvanced()
        {
            float delta = _match.Elapsed - _lastElapsed;
            _lastElapsed = _match.Elapsed;
            if (_match.IsPractice || delta <= 0f) return;
            EnsureCommentator();
            _commentator.Tick(delta);
        }

        private void OnDeskCleared()
        {
            _bus.Publish(new CommentaryCleared());
        }
    }
}
