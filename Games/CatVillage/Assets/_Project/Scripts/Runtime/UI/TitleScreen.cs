using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>타이틀 화면. 저장이 있으면 Continue 와 New Game, 없으면 Start 하나를 보여 준다.</summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class TitleScreen : MonoBehaviour
    {
        // 씬의 다른 컴포넌트(순서 0)보다 먼저 깨어나 서비스와 언어를 올린다. 순서는 서비스 등록에만 쓴다.
        private const int ExecutionOrder = -100;

        private const string StartLabel = "Start";
        private const string NewGameLabel = "New Game";

        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private TMP_Text _newGameLabel;
        [SerializeField] private ModalPanel _confirm;

        private SaveSystem _saves;
        private ISceneFlow _sceneFlow;
        private bool _isStarting;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _saves = Services.Get<SaveSystem>();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private void OnEnable()
        {
            _continueButton.onClick.AddListener(OnContinueButtonClicked);
            _newGameButton.onClick.AddListener(OnNewGameButtonClicked);
        }

        private void Start()
        {
            // 씬에는 저장이 없을 때의 모습(Continue 꺼짐, "Start")으로 저장돼 있다. 저장이 있을 때만 바꾼다.
            if (_saves.HasSave)
            {
                _continueButton.gameObject.SetActive(true);
                _newGameLabel.text = NewGameLabel;
            }
            else
            {
                _continueButton.gameObject.SetActive(false);
                _newGameLabel.text = StartLabel;
            }
        }

        private void OnDisable()
        {
            _continueButton.onClick.RemoveListener(OnContinueButtonClicked);
            _newGameButton.onClick.RemoveListener(OnNewGameButtonClicked);
        }

        private async void OnContinueButtonClicked()
        {
            if (_isStarting)
            {
                return;
            }

            _isStarting = true;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception, this);
            }
        }

        private async void OnNewGameButtonClicked()
        {
            if (_isStarting)
            {
                return;
            }

            // 파괴된 뒤에는 읽을 수 없으므로 첫 await 전에 지역 변수에 담는다.
            CancellationToken token = destroyCancellationToken;
            _isStarting = true;
            try
            {
                if (_saves.HasSave && !await _confirm.ShowAsync(token))
                {
                    _isStarting = false;
                    return;
                }

                // 메모리의 섹션만 비운다. 디스크의 이전 파일은 새 게임의 첫 저장 때 백업으로 밀린다.
                _saves.Clear();
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (OperationCanceledException)
            {
                // 확인을 기다리는 동안 씬이 내려갔다. 할 일이 없다.
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception, this);
            }
        }
    }
}
