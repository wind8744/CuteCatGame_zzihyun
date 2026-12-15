using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatMakja.UI
{
    /// <summary>타이틀 화면의 임시 배치 (M1 S2): 이름, 시작, 언어. 글자는 씬의 LocalizeStringEvent 가 표에서 채운다.</summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class TitleScreen : MonoBehaviour
    {
        // 라벨과 글꼴 컴포넌트(순서 0)보다 먼저 깨어나 서비스와 언어를 올린다.
        private const int ExecutionOrder = -100;

        private const string ConfirmName = "Confirm";

        [SerializeField] private Button _startButton;

        private ISceneFlow _sceneFlow;
        private InputAction _confirm;
        private bool _isStarting;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _sceneFlow = Services.Get<ISceneFlow>();

            // 키보드의 확인 (허브 §6.1). UI 의 액션 에셋(IA_UI)에는 키보드를 넣지 않으므로 따로 듣는다.
            _confirm = new InputAction(ConfirmName, InputActionType.Button, "<Keyboard>/enter");
            _confirm.AddBinding("<Keyboard>/numpadEnter");
        }

        private void OnEnable()
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
            _confirm.performed += OnConfirmPerformed;
            _confirm.Enable();
        }

        private void OnDisable()
        {
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
            _confirm.performed -= OnConfirmPerformed;
            _confirm.Disable();
        }

        private void OnDestroy()
        {
            _confirm?.Dispose();
        }

        private void OnConfirmPerformed(InputAction.CallbackContext context)
        {
            OnStartButtonClicked();
        }

        private async void OnStartButtonClicked()
        {
            if (_isStarting) return;
            _isStarting = true;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception);
            }
        }
    }
}
