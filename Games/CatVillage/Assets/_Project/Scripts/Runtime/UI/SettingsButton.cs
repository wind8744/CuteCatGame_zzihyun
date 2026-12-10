using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// Game 의 HUD 에 놓인 톱니 버튼. 눌리면 설정 창을 열어 달라는 요청만 버스에 싣는다 (창을 직접 열지 않는다).
    /// 흐름을 잠그고 시계를 멈추는 것은 요청을 받는 쪽의 몫이라 다른 흐름 중의 요청은 거기서 버려진다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class SettingsButton : MonoBehaviour
    {
        private EventBus _bus;
        private Button _button;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnButtonClicked);
        }

        private void OnButtonClicked()
        {
            _bus.Publish(new SettingsRequested());
        }
    }
}
