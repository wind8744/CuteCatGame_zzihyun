using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Net;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기의 사람 일 (M2 S4c): 나가기 창, 이모트, 접힌 까닭. 화면은 EventBus 로 청하고 여기서 답한다.
    /// 나가기 창은 경기를 멈추지 않는다: 열려 있는 동안 내 손만 빈 입력이 된다. 상대의 이모트를 끄는 것은 이 경기 동안만 살고 어디에도 적지 않는다.
    /// 저장을 모른다.
    /// </summary>
    internal sealed class OnlinePeople
    {
        private readonly OnlineDirector _match;
        private readonly EventBus _bus;
        private readonly CatLookAsset _myLook;
        private readonly CatLookAsset _rivalLook;
        private bool _isListening;

        public OnlinePeople(OnlineDirector match, EventBus bus, CatLookAsset myLook, CatLookAsset rivalLook)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _myLook = myLook;
            _rivalLook = rivalLook;
        }

        /// <summary>나가기 창이 떠 있는가.</summary>
        public bool IsMenuOpen { get; private set; }

        /// <summary>상대의 이모트를 꺼 두었는가.</summary>
        public bool IsMuted { get; private set; }

        /// <summary>이 경기의 결과에 붙는 한마디. 혼자 끝낸 것이 먼저다: 그 결과는 상대의 것과 다를 수 있다.</summary>
        public ResultNote Note
        {
            get
            {
                if (_match.IsAlone) return ResultNote.FinishedAlone;
                return _match.IsRivalGone ? ResultNote.RivalGone : ResultNote.None;
            }
        }

        public void Listen()
        {
            if (_isListening) return;
            _isListening = true;
            _match.EmoteHeard += OnEmoteHeard;
            _bus.Subscribe<EmoteRequested>(OnEmoteRequested);
            _bus.Subscribe<EmoteMuteRequested>(OnEmoteMuteRequested);
        }

        public void Forget()
        {
            if (!_isListening) return;
            _isListening = false;
            _match.EmoteHeard -= OnEmoteHeard;
            _bus.Unsubscribe<EmoteRequested>(OnEmoteRequested);
            _bus.Unsubscribe<EmoteMuteRequested>(OnEmoteMuteRequested);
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
            _bus.Publish(new OnlineMenuChanged(true));
        }

        public void CloseMenu()
        {
            if (!IsMenuOpen) return;
            IsMenuOpen = false;
            _match.IsHandsOff = false;
            _bus.Publish(new OnlineMenuChanged(false));
        }

        /// <summary>경기가 접혔다: 나가기 창을 닫고 까닭을 화면에 건넨다. 화면이 보인 뒤에 나가기를 청한다.</summary>
        public void ShowFold()
        {
            CloseMenu();
            _bus.Publish(new MatchFolded(CauseOf(_match.FoldReason)));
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
            _bus.Publish(new EmoteShown(true, request.Emote, _myLook));
        }

        private void OnEmoteHeard(EmoteKind emote)
        {
            if (!IsMuted) _bus.Publish(new EmoteShown(false, emote, _rivalLook));
        }

        private void OnEmoteMuteRequested(EmoteMuteRequested request)
        {
            IsMuted = !IsMuted;
            _bus.Publish(new EmoteMuteChanged(IsMuted));
        }
    }
}
