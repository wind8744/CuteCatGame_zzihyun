using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Audio
{
    /// <summary>두 씬이 함께 쓰는 화면의 소리: 단추, 탭 넘김, 창 열기·닫기, 고른 음량의 본보기 (M10e §2.5). UI 를 모르고 버스만 듣는다.</summary>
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
            _bus.Subscribe<VolumeChanged>(OnVolumeChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ButtonPressed>(OnButtonPressed);
            _bus.Unsubscribe<WindowToggled>(OnWindowToggled);
            _bus.Unsubscribe<VolumeChanged>(OnVolumeChanged);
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

        // 톡은 다른 소리보다 작아 톡으로 고르면 실제 놀이가 크다. 효과음은 가장 자주 듣는 작은 층의 소리로 고르게 한다.
        // 음악은 곡이 들려준다 (쉬는 동안은 MusicDirector 가 잠깐 튼다). 칸을 바로 누른 것에도 단추처럼 톡이 난다
        private void OnVolumeChanged(VolumeChanged message)
        {
            if (message.Kind == VolumeKind.Sfx)
            {
                _board.Request(SoundId.HeartPop);
                return;
            }

            _board.RequestTap();
        }
    }
}
