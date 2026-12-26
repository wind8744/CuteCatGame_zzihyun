using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Net;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기의 사람 일 (M2 S4c): 나가기 창, 이모트, 접힌 까닭, 대진 카드의 소품 고르기. 화면은 EventBus 로 청하고 여기서 답한다.
    /// 나가기 창은 경기를 멈추지 않는다: 열려 있는 동안 내 손만 빈 입력이 된다. 상대의 이모트를 끄는 것은 이 경기 동안만 살고 어디에도 적지 않는다.
    /// 고른 소품도 이 경기의 것이다: 혼자 하는 경기의 고른 소품 (저장) 과 섞이지 않는다. 저장을 모른다.
    /// </summary>
    internal sealed class OnlinePeople
    {
        private readonly OnlineDirector _match;
        private readonly EventBus _bus;
        private readonly OnlineCast _cast;
        private bool _isListening;

        /// <summary>cast 는 이 경기의 배역이다: 이모트를 보낸 사람의 얼굴을 거기서 찾는다.</summary>
        public OnlinePeople(OnlineDirector match, EventBus bus, OnlineCast cast)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cast = cast ?? throw new ArgumentNullException(nameof(cast));
        }

        /// <summary>나가기 창이 떠 있는가.</summary>
        public bool IsMenuOpen { get; private set; }

        /// <summary>남의 이모트를 꺼 두었는가.</summary>
        public bool IsMuted { get; private set; }

        /// <summary>이 경기의 결과에 붙는 한마디. 혼자 끝낸 것이 먼저다: 그 결과는 상대의 것과 다를 수 있다.</summary>
        public ResultNote Note
        {
            get
            {
                if (_match.IsAlone) return ResultNote.FinishedAlone;
                if (_match.IsRivalGone) return ResultNote.RivalGone;
                return _match.IsAllyGone ? ResultNote.AllyGone : ResultNote.None;
            }
        }

        public void Listen()
        {
            if (_isListening) return;
            _isListening = true;
            _match.EmoteHeard += OnEmoteHeard;
            _match.PicksChanged += OnPicksChanged;
            _bus.Subscribe<EmoteRequested>(OnEmoteRequested);
            _bus.Subscribe<EmoteMuteRequested>(OnEmoteMuteRequested);
            _bus.Subscribe<ItemPicked>(OnItemPicked);
            _bus.Subscribe<PickLockRequested>(OnPickLockRequested);
        }

        public void Forget()
        {
            if (!_isListening) return;
            _isListening = false;
            _match.EmoteHeard -= OnEmoteHeard;
            _match.PicksChanged -= OnPicksChanged;
            _bus.Unsubscribe<EmoteRequested>(OnEmoteRequested);
            _bus.Unsubscribe<EmoteMuteRequested>(OnEmoteMuteRequested);
            _bus.Unsubscribe<ItemPicked>(OnItemPicked);
            _bus.Unsubscribe<PickLockRequested>(OnPickLockRequested);
        }

        /// <summary>소품 고르기의 지금 모습을 화면에 건넨다. 대진 카드가 차려진 (LineupReady) 뒤에 부른다: 카드가 그 전의 것을 지운다.</summary>
        public void ShowPicks()
        {
            OnPicksChanged();
        }

        public void ToggleMenu()
        {
            if (IsMenuOpen) CloseMenu();
            else OpenMenu();
        }

        /// <summary>나가기 창을 연다. 접힌 경기에는 접힌 까닭의 창이 이미 떠 있다.</summary>
        public void OpenMenu()
        {
            if (IsMenuOpen || _match.IsFolded) return;
            IsMenuOpen = true;
            _match.IsHandsOff = true;
            _bus.Publish(new OnlineMenuChanged(true, _match.Plan.PeopleOn(_match.MyTeam) > 1));
        }

        public void CloseMenu()
        {
            if (!IsMenuOpen) return;
            IsMenuOpen = false;
            _match.IsHandsOff = false;
            _bus.Publish(new OnlineMenuChanged(false));
        }

        /// <summary>
        /// 경기가 접혔다: 나가기 창을 닫고 까닭을 화면에 건넨다. 화면이 보인 뒤에 나가기를 청한다.
        /// goesToRoom 은 그 나가기가 방으로 돌아가는 것인가다 (단추의 글이 된다). canRetry 는 같은 판을 다시 할 수 있는가 ("다시 하기" 단추),
        /// isRetryWaiting 은 그것을 이미 골라 남들을 기다리는가다. 떠 있는 동안 바뀌면 다시 부른다.
        /// </summary>
        public void ShowFold(bool goesToRoom, bool canRetry = false, bool isRetryWaiting = false)
        {
            CloseMenu();
            _bus.Publish(new MatchFolded(CauseOf(_match.FoldReason), goesToRoom, canRetry, isRetryWaiting));
        }

        /// <summary>세션이 끝난 까닭을 화면이 알릴 까닭으로.</summary>
        public static FoldCause CauseOf(SessionOutcome reason)
        {
            switch (reason)
            {
                case SessionOutcome.Replaced:
                    return FoldCause.Replaced;
                case SessionOutcome.Desync:
                    return FoldCause.Desync;
                case SessionOutcome.SetupMismatch:
                    return FoldCause.Mismatch;
                default:
                    return FoldCause.Disconnected;
            }
        }

        private void OnEmoteRequested(EmoteRequested request)
        {
            if (IsMenuOpen || !_match.SendEmote(request.Emote)) return;
            _bus.Publish(new EmoteShown(true, request.Emote, _cast.LookOfPlace(_match.MyPlace)));
        }

        private void OnEmoteHeard(int place, EmoteKind emote)
        {
            if (!IsMuted) _bus.Publish(new EmoteShown(false, emote, _cast.LookOfPlace(place)));
        }

        private void OnEmoteMuteRequested(EmoteMuteRequested request)
        {
            IsMuted = !IsMuted;
            _bus.Publish(new EmoteMuteChanged(IsMuted));
        }

        // 대진 카드의 소품 줄. 나가기 창이 떠 있으면 듣지 않는다 (창 뒤의 카드가 눌린 것이다).
        private void OnItemPicked(ItemPicked pick)
        {
            if (!IsMenuOpen) _match.PickItem(pick.Kind);
        }

        private void OnPickLockRequested(PickLockRequested request)
        {
            if (!IsMenuOpen) _match.LockPick();
        }

        private void OnPicksChanged()
        {
            _bus.Publish(new PickChanged(
                _match.IsPicking, _match.IsPickLocked, _match.HasRival, _match.IsRivalPickLocked, _match.RivalItem, _match.RivalMateItem, _match.IsAllyPickLocked,
                _match.AllyItem));
        }
    }
}
