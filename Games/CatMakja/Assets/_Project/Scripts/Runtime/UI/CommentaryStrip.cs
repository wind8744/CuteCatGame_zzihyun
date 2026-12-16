using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 중계 자막의 띠 (허브 §6.3, §12.1). 위 띠 바로 아래에 서서 골목의 맨 위쪽만 덮는다. 무엇을 언제 말할지는 MatchCommentary 가 정하고 여기서는 보이기만 한다.
    /// 바탕은 글의 너비만큼만 펼치고, 고양이가 뒤로 들어오면 비친다 (CatPeek). 글은 줄이 바뀔 때만 다시 짠다. 켜고 끄는 것은 투명도다.
    /// </summary>
    public sealed class CommentaryStrip : MonoBehaviour
    {
        // 가장 긴 자막(두 줄, 80자 안팎)보다 글자도 낱말도 많은 글
        private const string Widest =
            "aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa";

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _body;
        [SerializeField] private RectTransform _plate;
        [SerializeField] private TMP_Text _text;

        // 글자 뒤에 조금씩 비켜 선 짙은 같은 글. 바탕이 옅어져도 글자마다 제 테두리가 있어 밝은 벽돌 위에서도 읽힌다.
        [SerializeField] private TMP_Text[] _rims = System.Array.Empty<TMP_Text>();

        // 글의 양옆에 남기는 바탕, 그리고 짧은 글에도 지키는 너비
        [SerializeField] private float _margin = 34f;
        [SerializeField] private float _minWidth = 300f;

        [Header("Feel")]
        [SerializeField] private float _inSeconds = 0.16f;
        [SerializeField] private float _outSeconds = 0.12f;
        [SerializeField] private float _dropFrom = 26f;

        private EventBus _bus;
        private string _letters;
        private float _restY;
        private float _shown;
        private bool _isShown;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _restY = _body.anchoredPosition.y;
        }

        private void OnEnable()
        {
            _bus.Subscribe<CommentaryPrepared>(OnCommentaryPrepared);
            _bus.Subscribe<CommentaryShown>(OnCommentaryShown);
            _bus.Subscribe<CommentaryCleared>(OnCommentaryCleared);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<CommentaryPrepared>(OnCommentaryPrepared);
            _bus.Unsubscribe<CommentaryShown>(OnCommentaryShown);
            _bus.Unsubscribe<CommentaryCleared>(OnCommentaryCleared);
        }

        private void Update()
        {
            if (_letters != null) DrawLetters();
            float target = _isShown ? 1f : 0f;
            if (_shown == target) return;
            _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime / (_isShown ? _inSeconds : _outSeconds));
            Draw();
        }

        // 위 띠에서 내려와 선다
        private void Draw()
        {
            _group.alpha = _shown;
            float left = 1f - _shown;
            _body.anchoredPosition = new Vector2(_body.anchoredPosition.x, _restY + _dropFrom * left * left);
        }

        // 글꼴은 처음 보는 글자를 그때 그린다 (동적 글꼴). 달리는 도중에 멈칫하지 않게 카드가 떠 있을 때 다 그려 둔다.
        private void OnCommentaryPrepared(CommentaryPrepared message)
        {
            _letters = message.Letters;
            Widen();
            DrawLetters();
        }

        // 여태 가장 긴 줄이 뜰 때마다 TMP 가 글자의 그물을 새로 잡는다 (실측: 1–9번의 할당). 역시 카드가 떠 있을 때 넓혀 둔다.
        private void Widen()
        {
            string current = _text.text;
            _text.text = Widest;
            _text.ForceMeshUpdate();
            _text.text = current;
            foreach (TMP_Text rim in _rims)
            {
                rim.text = Widest;
                rim.ForceMeshUpdate();
                rim.text = current;
            }
        }

        // 언어의 글꼴은 씬이 열린 뒤에 온다. 그때까지는 글자를 그릴 수 없는 기본 글꼴이 걸려 있다.
        private void DrawLetters()
        {
            if (_text.font.atlasPopulationMode == AtlasPopulationMode.Static) return;
            _text.font.TryAddCharacters(_letters);
            _letters = null;
        }

        private void OnCommentaryShown(CommentaryShown line)
        {
            _text.text = line.Text;
            foreach (TMP_Text rim in _rims) rim.text = line.Text;
            _text.ForceMeshUpdate();
            float width = Mathf.Min(_text.textBounds.size.x + _margin * 2f, _body.rect.width);
            _plate.sizeDelta = new Vector2(Mathf.Max(width, _minWidth), _plate.sizeDelta.y);
            _isShown = true;
            _shown = 0f;
            Draw();
        }

        private void OnCommentaryCleared(CommentaryCleared message)
        {
            _isShown = false;
        }
    }
}
