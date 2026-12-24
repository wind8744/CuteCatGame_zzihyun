using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 단추 위에서 시작한 당김을 판으로 넘긴다. 짧게 누르면 단추고, 취소 거리(3 mm)를 넘게 움직이면 단추는 없던 일이 되고 처음 누른 자리에서 당기기 시작한 것이 된다.
    /// 엄지가 쉬는 구석에 있는 "다시" 가 당기려던 손가락을 삼켜 판을 되돌리지 않게 한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class PullThrough : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private HoleRunner _runner;
        [SerializeField] private AimPad _pad;
        [SerializeField] private FeelSettingsAsset _feel;

        private Button _button;
        private Press _press;
        private int _pointerId;

        private enum Press
        {
            None,
            Button,
            Pull,

            // 넘을 때 판을 다른 손가락이 쥐고 있었다. 그 손가락이 떨어져도 이 누름은 끝까지 단추다.
            ButtonForGood,
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnDisable()
        {
            _press = Press.None;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_press != Press.None || eventData.button != PointerEventData.InputButton.Left) return;
            _press = Press.Button;
            _pointerId = eventData.pointerId;
        }

        /// <summary>끌기 문턱을 없앤다. 넘기는 거리는 여기서 mm 로 잰다.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsMine(eventData)) return;
            if (_press == Press.Pull) _pad.OnDrag(eventData);
            if (_press != Press.Button) return;
            float moved = (eventData.position - eventData.pressPosition).magnitude;
            if (moved <= _feel.CancelDistance * _runner.PixelsPerMillimeter) return;
            if (!_pad.TryAdopt(eventData))
            {
                _press = Press.ButtonForGood;
                return;
            }

            // 단추는 눌리지 않은 것이 된다: 모습이 돌아오고, 떼어도 단추의 일이 일어나지 않는다
            _press = Press.Pull;
            eventData.eligibleForClick = false;
            _button.OnPointerUp(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsMine(eventData)) return;
            if (_press == Press.Pull) _pad.OnPointerUp(eventData);
            _press = Press.None;
        }

        private bool IsMine(PointerEventData eventData)
        {
            return _press != Press.None && eventData.pointerId == _pointerId && eventData.button == PointerEventData.InputButton.Left;
        }
    }
}
