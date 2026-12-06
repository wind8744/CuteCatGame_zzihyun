using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>축제 날에 HUD 윗줄에 뜨는 깃발. 열기 전에는 반투명, 열린 동안은 또렷, 그 밖에는 숨는다. 이 컴포넌트는 늘 켜져 버스를 듣고 판만 켰다 끈다.</summary>
    public sealed class FestivalHud : MonoBehaviour
    {
        private const float OpenAlpha = 1f;

        [SerializeField] private GameObject _plate;
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Range(0f, 1f)] private float _soonAlpha = 0.5f;

        private EventBus _bus;

        /// <summary>깃발이 켜져 있으면 true.</summary>
        public bool IsShown => _plate.activeSelf;

        /// <summary>깃발의 투명도.</summary>
        public float Alpha => _group.alpha;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<FestivalPhaseChanged>(OnFestivalPhaseChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<FestivalPhaseChanged>(OnFestivalPhaseChanged);
        }

        // 단계가 바뀔 때만 온다 (하루에 많아야 세 번).
        private void OnFestivalPhaseChanged(FestivalPhaseChanged message)
        {
            switch (message.Phase)
            {
                case FestivalPhase.Soon:
                    _group.alpha = _soonAlpha;
                    _plate.SetActive(true);
                    break;
                case FestivalPhase.Open:
                    _group.alpha = OpenAlpha;
                    _plate.SetActive(true);
                    break;
                default:
                    _plate.SetActive(false);
                    break;
            }
        }
    }
}
