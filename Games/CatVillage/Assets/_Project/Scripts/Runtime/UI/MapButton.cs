using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// Game 의 HUD 에 놓인 지도 버튼. 눌리면 지도 창을 열어 달라는 요청만 버스에 싣는다 (창을 직접 열지 않는다).
    /// 흐름을 잠그고 시계를 멈추는 것은 요청을 받는 쪽의 몫이라 다른 흐름 중의 요청은 거기서 버려진다.
    /// 줄을 드리운 동안에는 지도가 열리지 않으므로 꺼진 모습이다 (할 일 없는 동작 버튼과 같은 원판, M10e S10b). 꺼져 있어도 누름은 받아 버려 밑의 월드로 새지 않는다.
    /// 낚시 중인지는 동작 버튼의 제안(ActionOfferChanged)으로 안다: 그동안의 제안은 늘 거두기다. 게임플레이를 모른다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class MapButton : MonoBehaviour
    {
        [SerializeField] private Image _disc;
        [SerializeField] private Sprite _discSprite;
        [Tooltip("The muted disc while a line is out and the map cannot open.")]
        [SerializeField] private Sprite _offDiscSprite;
        [SerializeField] private Graphic _icon;
        [SerializeField] private Color _iconColor = Color.white;
        [SerializeField] private Color _offIconColor = new Color(1f, 1f, 1f, 0.35f);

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
            _bus.Subscribe<ActionOfferChanged>(OnActionOfferChanged);
            _bus.Publish(new ActionOfferRequested());
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnButtonClicked);
            _bus.Unsubscribe<ActionOfferChanged>(OnActionOfferChanged);
        }

        private void OnActionOfferChanged(ActionOfferChanged changed)
        {
            bool isUsable = changed.Kind != ActionKind.Reel && changed.Kind != ActionKind.ReelBite;
            if (_button.interactable == isUsable)
            {
                return;
            }

            _button.interactable = isUsable;
            _disc.sprite = isUsable ? _discSprite : _offDiscSprite;
            _icon.color = isUsable ? _iconColor : _offIconColor;
        }

        private void OnButtonClicked()
        {
            _bus.Publish(new MapRequested());
        }
    }
}
