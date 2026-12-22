using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 단추가 눌렸다고 버스에 알린다 (M10e S4, ButtonPressed). 소리는 듣는 쪽이 낸다. 빌더가 두 씬의 모든 단추에 붙인다.
    /// 꺼진 단추(interactable)는 onClick 이 오지 않아 조용하다. 버스가 없으면 (창만 따로 만든 테스트) 아무것도 하지 않는다. 할당이 없다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour
    {
        [SerializeField] private ButtonKind _kind = ButtonKind.Tap;

        private Button _button;

        /// <summary>이 단추의 갈래.</summary>
        public ButtonKind Kind => _kind;

        private void Awake()
        {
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
            if (Services.TryGet(out EventBus bus))
            {
                bus.Publish(new ButtonPressed(_kind));
            }
        }
    }
}
