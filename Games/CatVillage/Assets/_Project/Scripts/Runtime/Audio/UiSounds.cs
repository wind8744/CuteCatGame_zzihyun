using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Audio
{
    /// <summary>두 씬이 함께 쓰는 화면의 소리: 단추, 탭 넘김, 창 열기·닫기 (M10e §2.5). UI 를 모르고 버스만 듣는다.</summary>
    [RequireComponent(typeof(SoundBoard))]
    public sealed class UiSounds : MonoBehaviour
    {
        private SoundBoard _board;
        private EventBus _bus;

        private void Awake()
        {
            _board = GetComponent<SoundBoard>();
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<ButtonPressed>(OnButtonPressed);
            _bus.Subscribe<WindowToggled>(OnWindowToggled);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ButtonPressed>(OnButtonPressed);
            _bus.Unsubscribe<WindowToggled>(OnWindowToggled);
        }

        private void OnButtonPressed(ButtonPressed message)
        {
            if (message.Kind == ButtonKind.Page)
            {
                _board.Request(SoundId.UiPage);
                return;
            }

            _board.RequestTap();
        }

        private void OnWindowToggled(WindowToggled message)
        {
            _board.Request(message.IsOpen ? SoundId.UiOpen : SoundId.UiClose);
        }
    }
}
