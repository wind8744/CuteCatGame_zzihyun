using System;
using System.Text;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.Core;
using CatGames.Net;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 친구와 온라인의 들머리 (M2 S6b): 처음 안내, 방 만들기와 코드로 들어가기, 코드 적기, 기다림, 그리고 들어가지 못했거나 방이 닫힌 까닭.
    /// 무엇을 보일지는 방의 주인 (RoomDesk) 의 단계가 정한다. 기다림에는 늘 취소가 있고, 까닭에는 늘 한 줄과 다음 행동이 있다.
    /// 코드의 모양 (길이, 숫자뿐인가) 은 방 서비스가 알려 준다. 붙여 넣은 코드의 앞뒤 빈칸은 받는다.
    /// </summary>
    public sealed class OnlinePage : MonoBehaviour
    {
        [SerializeField] private OnlineKitAsset _kit;

        [Header("Views")]
        [SerializeField] private GameObject _intro;
        [SerializeField] private GameObject _door;
        [SerializeField] private GameObject _code;
        [SerializeField] private GameObject _wait;
        [SerializeField] private GameObject _trouble;

        [Header("Intro and door")]
        [SerializeField] private Button _introButton;
        [SerializeField] private Button _createButton;
        [SerializeField] private Button _joinButton;
        [SerializeField] private Button _backButton;

        [Header("Code")]
        [SerializeField] private TMP_InputField _codeInput;
        [SerializeField] private LocalizeStringEvent _codeHint;
        [SerializeField] private Button _pasteButton;
        [SerializeField] private Button _enterButton;
        [SerializeField] private Button _codeBackButton;

        [Header("Wait")]
        [SerializeField] private LocalizeStringEvent _waitLine;
        [SerializeField] private Button _cancelButton;

        [Header("Trouble")]
        [SerializeField] private LocalizeStringEvent _troubleLine;
        [SerializeField] private Button _troubleButton;
        [SerializeField] private LocalizeStringEvent _troubleLabel;
        [SerializeField] private Button _troubleBackButton;

        [Header("Keys")]
        [SerializeField] private string _digitsHintKey;
        [SerializeField] private string _lettersHintKey;
        [SerializeField] private string _badShapeKey;
        [SerializeField] private string _noPasteKey;
        [SerializeField] private string _preparingKey;
        [SerializeField] private string _creatingKey;
        [SerializeField] private string _joiningKey;
        [SerializeField] private string _greetingKey;

        // RoomTrouble 의 차례 (None 의 자리는 비어 있다)
        [SerializeField] private string[] _troubleKeys = Array.Empty<string>();

        // TroubleNext 의 차례 (None 의 자리는 비어 있다)
        [SerializeField] private string[] _nextKeys = Array.Empty<string>();

        private readonly StringBuilder _clean = new StringBuilder();
        private RoomDesk _desk;
        private bool _isTyping;

        /// <summary>메뉴로 돌아간다.</summary>
        public event Action Closed;

        private void OnEnable()
        {
            _desk = RoomDeskRunner.Ensure();
            _desk.Equip(_kit);
            _desk.Changed += Refresh;
            _introButton.onClick.AddListener(OnIntroButtonClicked);
            _createButton.onClick.AddListener(OnCreateButtonClicked);
            _joinButton.onClick.AddListener(OnJoinButtonClicked);
            _backButton.onClick.AddListener(OnBackButtonClicked);
            _codeInput.onValueChanged.AddListener(OnCodeChanged);
            _pasteButton.onClick.AddListener(OnPasteButtonClicked);
            _enterButton.onClick.AddListener(OnEnterButtonClicked);
            _codeBackButton.onClick.AddListener(OnCodeBackButtonClicked);
            _cancelButton.onClick.AddListener(OnCancelButtonClicked);
            _troubleButton.onClick.AddListener(OnTroubleButtonClicked);
            _troubleBackButton.onClick.AddListener(OnTroubleBackButtonClicked);
            _isTyping = false;
            Refresh();
        }

        private void OnDisable()
        {
            _desk.Changed -= Refresh;
            _introButton.onClick.RemoveListener(OnIntroButtonClicked);
            _createButton.onClick.RemoveListener(OnCreateButtonClicked);
            _joinButton.onClick.RemoveListener(OnJoinButtonClicked);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
            _codeInput.onValueChanged.RemoveListener(OnCodeChanged);
            _pasteButton.onClick.RemoveListener(OnPasteButtonClicked);
            _enterButton.onClick.RemoveListener(OnEnterButtonClicked);
            _codeBackButton.onClick.RemoveListener(OnCodeBackButtonClicked);
            _cancelButton.onClick.RemoveListener(OnCancelButtonClicked);
            _troubleButton.onClick.RemoveListener(OnTroubleButtonClicked);
            _troubleBackButton.onClick.RemoveListener(OnTroubleBackButtonClicked);
        }

        private void Refresh()
        {
            DeskStage stage = _desk.Stage;
            bool isWaiting = stage == DeskStage.Preparing || stage == DeskStage.Entering || stage == DeskStage.Greeting || stage == DeskStage.Joined;
            bool isFailed = stage == DeskStage.Failed;
            bool isIdle = stage == DeskStage.Idle;
            _intro.SetActive(isIdle && !_desk.IsIntroSeen);
            _door.SetActive(isIdle && _desk.IsIntroSeen && !_isTyping);
            _code.SetActive(isIdle && _desk.IsIntroSeen && _isTyping);
            _wait.SetActive(isWaiting);
            _trouble.SetActive(isFailed);
            if (isWaiting) ShowWait(stage);
            if (isFailed) ShowTrouble();
        }

        private void ShowWait(DeskStage stage)
        {
            if (stage == DeskStage.Preparing) LineText.Write(_waitLine, _preparingKey);
            else if (stage == DeskStage.Greeting || stage == DeskStage.Joined) LineText.Write(_waitLine, _greetingKey);
            else LineText.Write(_waitLine, _desk.IsHost ? _creatingKey : _joiningKey);
        }

        private void ShowTrouble()
        {
            RoomTrouble trouble = _desk.Trouble;
            TroubleNext next = RoomTroubles.NextOf(trouble);
            LineText.Write(_troubleLine, _troubleKeys[(int)trouble]);
            _troubleButton.gameObject.SetActive(next != TroubleNext.None);
            if (next != TroubleNext.None) LineText.Write(_troubleLabel, _nextKeys[(int)next]);
        }

        private void ShowCode(string code)
        {
            _isTyping = true;

            // 기기의 자판을 코드의 모양에 맞춘다: 숫자뿐인 코드면 숫자판이 뜬다
            _codeInput.contentType = _desk.CodeShape.IsDigitsOnly ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.Alphanumeric;
            _codeInput.SetTextWithoutNotify(Clean(code));
            ShowHint();
            Refresh();
        }

        private void ShowHint()
        {
            RoomCodeShape shape = _desk.CodeShape;
            LineText.Write(_codeHint, shape.IsDigitsOnly ? _digitsHintKey : _lettersHintKey, NumberText.Whole(shape.MaxLength));
        }

        // 적은 글에서 코드가 될 수 없는 것을 뺀다: 빈칸, 숫자뿐인 코드의 글자, 넘치는 길이. 소문자는 대문자로 본다.
        private string Clean(string text)
        {
            RoomCodeShape shape = _desk.CodeShape;
            _clean.Clear();
            for (int i = 0; i < text.Length && _clean.Length < shape.MaxLength; i++)
            {
                char c = char.ToUpperInvariant(text[i]);
                bool isDigit = c >= '0' && c <= '9';
                bool isLetter = c >= 'A' && c <= 'Z';
                if (isDigit || (isLetter && !shape.IsDigitsOnly)) _clean.Append(c);
            }

            return _clean.ToString();
        }

        private void OnIntroButtonClicked()
        {
            _desk.IsIntroSeen = true;
            Refresh();
        }

        private void OnCreateButtonClicked()
        {
            _desk.Create();
            Refresh();
        }

        private void OnJoinButtonClicked()
        {
            ShowCode(_desk.LastCode);
        }

        private void OnBackButtonClicked()
        {
            Closed?.Invoke();
        }

        private void OnCodeChanged(string value)
        {
            string clean = Clean(value);
            if (clean != value) _codeInput.SetTextWithoutNotify(clean);
            ShowHint();
        }

        // 메신저에서 복사해 온 코드: 앞뒤에 빈칸이나 줄바꿈이 붙어 있어도, 초대 문장을 통째로 복사했어도 받는다 (RoomCodeShape.Find).
        // 코드로 볼 것이 없거나 여럿이면 넣지 않는다: 짐작한 코드로 남의 방을 두드리지 않는다.
        private void OnPasteButtonClicked()
        {
            string copied = _desk.CodeShape.Find(Services.Get<IClipboard>().Text);
            if (copied == null)
            {
                LineText.Write(_codeHint, _noPasteKey);
                return;
            }

            _codeInput.SetTextWithoutNotify(Clean(copied));
            ShowHint();
        }

        private void OnEnterButtonClicked()
        {
            string code = _codeInput.text;
            if (!_desk.CodeShape.Fits(code))
            {
                LineText.Write(_codeHint, _badShapeKey, NumberText.Whole(_desk.CodeShape.MaxLength));
                return;
            }

            _desk.Join(code);
            Refresh();
        }

        private void OnCodeBackButtonClicked()
        {
            _isTyping = false;
            Refresh();
        }

        private void OnCancelButtonClicked()
        {
            _desk.Leave();
            Refresh();
        }

        private void OnTroubleButtonClicked()
        {
            switch (RoomTroubles.NextOf(_desk.Trouble))
            {
                case TroubleNext.Retry:
                    // 하던 일을 그대로 다시 한다: 만들던 사람은 만들고, 들어가던 사람은 같은 코드로 들어간다
                    if (_desk.IsHost) _desk.Create();
                    else _desk.Join(_desk.LastCode);
                    Refresh();
                    break;
                case TroubleNext.EditCode:
                    _desk.Dismiss();
                    ShowCode(_desk.LastCode);
                    break;
                case TroubleNext.Create:
                    _desk.Create();
                    Refresh();
                    break;
            }
        }

        private void OnTroubleBackButtonClicked()
        {
            _desk.Dismiss();
            _isTyping = false;
            Refresh();
        }
    }
}
