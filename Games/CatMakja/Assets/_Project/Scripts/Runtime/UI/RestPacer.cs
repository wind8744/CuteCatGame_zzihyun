using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 아무도 만지지 않는 메뉴와 일시정지 화면을 절반만 그린다 (60 → 30. 발열과 배터리). 입력과 Update 는 계속 60 이라, 손이 닿은 그 프레임부터 다시 다 그린다.
    /// 경기와 엔딩처럼 움직임을 보는 화면에서는 끈다.
    /// </summary>
    public sealed class RestPacer : MonoBehaviour
    {
        [SerializeField] private float _restAfterSeconds = 4f;
        [SerializeField] private int _restInterval = 2;

        private float _idle;

        private void OnEnable()
        {
            _idle = 0f;
        }

        private void Update()
        {
            _idle = IsTouched() ? 0f : _idle + ScreenClock.Delta;
            int interval = _idle >= _restAfterSeconds ? _restInterval : 1;
            if (OnDemandRendering.renderFrameInterval != interval) OnDemandRendering.renderFrameInterval = interval;
        }

        private void OnDisable()
        {
            OnDemandRendering.renderFrameInterval = 1;
        }

        private static bool IsTouched()
        {
            Pointer pointer = Pointer.current;
            if (pointer != null && (pointer.press.isPressed || pointer.delta.ReadValue() != Vector2.zero)) return true;
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.anyKey.isPressed;
        }
    }
}
