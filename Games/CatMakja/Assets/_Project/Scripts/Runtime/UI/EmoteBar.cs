using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 온라인 경기의 이모트 줄 (M2 §3.7): 단추 넷 (야옹 인사, 기쁨, 놀람, 시무룩) 과 두 사람의 말풍선. 글이 없다: 내 고양이의 자세 그림과 목소리뿐이다.
    /// 손이 쉬는 구간 (MatchFrame.CanEmote: 대진 카드, 전반 끝과 교대, 경기 끝과 결과) 에만 보인다. 달리는 동안과 혼자 하는 경기에는 없다.
    /// 보내기를 청할 뿐이다 (EmoteRequested). 보냈거나 받은 것은 EmoteShown 으로 돌아오고 그때 그림과 소리를 낸다. 하나를 보내면 줄이 1 초 쉰다.
    /// 응원 (M2 S7b): 이번 턴을 쉬는 사람에게는 달리는 동안에도 줄이 열린다 (조작이 없으니 줄은 아래 자리에 선다).
    /// 뛰는 사람이 받은 응원은 화면 위 구석의 작은 말풍선과 낮춘 소리로만 온다: 고양이도 엄지도 가리지 않는다.
    /// </summary>
    public sealed class EmoteBar : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;

        // EmoteKind 의 차례
        [SerializeField] private Button[] _buttons = Array.Empty<Button>();
        [SerializeField] private Image[] _faces = Array.Empty<Image>();
        [SerializeField] private EmoteBubble _mine;
        [SerializeField] private EmoteBubble _theirs;

        // 내 손이 바쁜 동안 (달리는 중) 받은 응원의 말풍선: 화면 위 구석에 작게 뜬다
        [SerializeField] private EmoteBubble _cheer;

        // 사람이 모는 고양이의 목소리 (둘 다 주인공의 몸이다)
        [SerializeField] private CatVoice _voice;

        // 줄과 두 말풍선. 조작 단추가 화면에 있는 구간 (전반 끝, 경기 끝) 에는 그 위로 올라가고, 카드가 뜬 구간에는 카드 아래에 있다.
        // 이들의 자리는 Safe Area 를 맞추는 쪽이 쥐고 있어, 옮길 때는 그쪽을 거친다.
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private RectTransform[] _movers = Array.Empty<RectTransform>();
        [SerializeField] private float _cardY = 196f;
        [SerializeField] private float _fieldY = 520f;

        [Header("Feel")]
        [SerializeField] private float _fadeSeconds = 0.12f;

        // 줄이 뜬 뒤 이만큼은 눌리지 않는다: 달리기의 끝에 밀치기를 누르던 손가락이 이모트를 보내지 않게
        [SerializeField] private float _settleSeconds = 0.35f;

        // 하나를 보낸 뒤 줄이 쉬는 시간과 그동안의 옅기. 링크가 지키는 간격 (1 초에 하나) 과 같다.
        [SerializeField] private float _restSeconds = 1f;
        [SerializeField] private float _restAlpha = 0.45f;

        // 두 사람의 목소리가 같아 자리와 높이로 가른다: 내 것은 왼쪽, 상대의 것은 오른쪽에서 조금 높게
        [SerializeField] private float _pan = 0.35f;
        [SerializeField] private float _theirPitch = 1.12f;

        // 달리는 중에 받은 응원의 소리 크기: 판의 소리 (밀치기, 장치) 를 덮지 않는다
        [SerializeField] private float _cheerVolume = 0.45f;

        private EventBus _bus;
        private Action _place;
        private bool _canEmote;
        private bool _isOverField;
        private float _shown;
        private float _openFor;
        private float _restLeft;

        /// <summary>줄이 떠서 누를 수 있게 자리를 잡았는가 (쉬는 1 초는 따로다).</summary>
        public bool IsSettled => _canEmote && _openFor >= _settleSeconds;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _place = Place;
            Draw();
        }

        private void OnEnable()
        {
            _bus.Subscribe<LineupReady>(OnLineupReady);
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _bus.Subscribe<EmoteShown>(OnEmoteShown);
            _buttons[(int)EmoteKind.Meow].onClick.AddListener(OnMeowButtonClicked);
            _buttons[(int)EmoteKind.Happy].onClick.AddListener(OnHappyButtonClicked);
            _buttons[(int)EmoteKind.Startle].onClick.AddListener(OnStartleButtonClicked);
            _buttons[(int)EmoteKind.Sad].onClick.AddListener(OnSadButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<EmoteShown>(OnEmoteShown);
            _buttons[(int)EmoteKind.Meow].onClick.RemoveListener(OnMeowButtonClicked);
            _buttons[(int)EmoteKind.Happy].onClick.RemoveListener(OnHappyButtonClicked);
            _buttons[(int)EmoteKind.Startle].onClick.RemoveListener(OnStartleButtonClicked);
            _buttons[(int)EmoteKind.Sad].onClick.RemoveListener(OnSadButtonClicked);
        }

        private void Update()
        {
            float target = _canEmote ? 1f : 0f;
            bool isSettling = _canEmote && _openFor < _settleSeconds;
            if (_shown == target && _restLeft <= 0f && !isSettling) return;
            _shown = Mathf.MoveTowards(_shown, target, ScreenClock.Delta / _fadeSeconds);
            _restLeft = Mathf.Max(0f, _restLeft - ScreenClock.Delta);
            if (isSettling) _openFor += ScreenClock.Delta;
            Draw();
        }

        private void Draw()
        {
            bool isResting = _restLeft > 0f;
            _group.alpha = _shown * (isResting ? _restAlpha : 1f);
            _group.blocksRaycasts = _canEmote;
            _group.interactable = IsSettled && !isResting;
        }

        private void Place()
        {
            float y = _isOverField ? _fieldY : _cardY;
            for (int i = 0; i < _movers.Length; i++)
            {
                Vector2 at = _movers[i].anchoredPosition;
                at.y = y;
                _movers[i].anchoredPosition = at;
            }
        }

        private void Request(EmoteKind emote)
        {
            if (IsSettled && _restLeft <= 0f) _bus.Publish(new EmoteRequested(emote));
        }

        private static CatVoiceId VoiceOf(EmoteKind emote)
        {
            switch (emote)
            {
                case EmoteKind.Happy:
                    return CatVoiceId.Happy;
                case EmoteKind.Startle:
                    return CatVoiceId.Startle;
                case EmoteKind.Sad:
                    return CatVoiceId.Sad;
                default:
                    return CatVoiceId.Meow;
            }
        }

        // 단추의 그림은 내 고양이다 (고른 털)
        private void OnLineupReady(LineupReady lineup)
        {
            if (lineup.HeroLook == null) return;
            for (int i = 0; i < _faces.Length; i++) _faces[i].sprite = lineup.HeroLook.GetPicture(EmoteBubble.PoseOf((EmoteKind)i));
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            _canEmote = frame.CanEmote;
            if (!_canEmote) _openFor = 0f;
            bool isOverField = MatchControls.ShowsControls(frame.Stage) && !frame.IsResting;
            if (isOverField == _isOverField) return;

            // 사라지는 중에는 옮기지 않는다 (카드가 닫힐 때 옅어지는 줄과 떠 있던 말풍선이 화면 가운데로 튀지 않게). 줄이 떠야 할 때나 다 사라진 뒤에 옮긴다.
            bool isGone = _shown <= 0f && !_mine.IsShown && !_theirs.IsShown;
            if (!_canEmote && !isGone) return;
            _isOverField = isOverField;
            _fitter.Rebase(_place);
        }

        private void OnEmoteShown(EmoteShown shown)
        {
            // 줄이 닫힌 동안 온 남의 것은 쉬는 사람의 응원이다 (나는 뛰는 중이다)
            bool isCheer = !shown.IsMine && !_canEmote;
            (shown.IsMine ? _mine : (isCheer ? _cheer : _theirs)).Show(shown.Emote, shown.Look);
            if (shown.IsMine) _restLeft = _restSeconds;
            if (Services.TryGet(out SoundPlayer player))
            {
                player.Play(_voice.Get(VoiceOf(shown.Emote)), isCheer ? _cheerVolume : 1f, shown.IsMine ? 1f : _theirPitch, shown.IsMine ? -_pan : _pan);
            }

            Draw();
        }

        private void OnMeowButtonClicked()
        {
            Request(EmoteKind.Meow);
        }

        private void OnHappyButtonClicked()
        {
            Request(EmoteKind.Happy);
        }

        private void OnStartleButtonClicked()
        {
            Request(EmoteKind.Startle);
        }

        private void OnSadButtonClicked()
        {
            Request(EmoteKind.Sad);
        }
    }
}
