using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 단추 위에서 시작한 당김을 판으로 넘긴다. 짧게 누르면 단추고, 취소 거리(3 mm)를 넘게 움직이면 단추는 언제나 없던 일이 되고 처음 누른 자리에서 당기기 시작한 것이 된다.
    /// 다른 손가락이 겨누는 중이거나 누른 뒤에 판이 끊겼으면(멈춤, 다시 하기, 새 홀) 넘기지 않는다: 당김도 단추도 아니다.
    /// 엄지가 쉬는 구석에 있는 "다시" 가 당기려던 손가락을 삼켜 판을 되돌리지 않게 한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class PullThrough : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private HoleRunner _runner;
        [SerializeField] private AimPad _pad;
        [SerializeField] private FeelSettingsAsset _feel;

        private Button _button;
        private PressSink _sink;
        private Press _press;
        private int _pointerId;
        private int _turn;

        private enum Press
        {
            None,
            Button,
            Pull,

            // 3 mm 를 넘었는데 넘길 수 없었다. 뗄 때까지 아무것도 아니다.
            Void,
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _sink = GetComponent<PressSink>();
        }

        // 꺼질 때가 아니라 켜질 때 지운다: 넘기는 도중에 단추가 꺼질 수 있다 (공이 들어간 뒤 당기면 결과 띠가 올라온다)
        private void OnEnable()
        {
            _press = Press.None;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_press != Press.None || eventData.button != PointerEventData.InputButton.Left) return;
            _press = Press.Button;
            _pointerId = eventData.pointerId;
            _turn = _runner.Turn;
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
            else HandOverWhenFar(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsMine(eventData)) return;

            // 이벤트 모듈은 떼는 프레임의 움직임을 OnDrag 로 알리지 않는다. 빠르게 튕긴 당김은 여기서 처음 3 mm 를 넘는다.
            HandOverWhenFar(eventData);
            if (_press == Press.Pull) _pad.OnPointerUp(eventData);
            _press = Press.None;
        }

        private void HandOverWhenFar(PointerEventData eventData)
        {
            if (_press != Press.Button) return;
            float moved = (eventData.position - eventData.pressPosition).magnitude;
            if (moved <= _feel.CancelDistance * _runner.PixelsPerMillimeter) return;

            // 단추는 눌리지 않은 것이 된다: 모습이 돌아오고, 떼어도 단추의 일이 일어나지 않는다.
            // 모듈은 OnPointerUp 을 부르기 전에 클릭인지를 정해 두므로, 누를 것까지 지워야 떼는 프레임에도 막힌다.
            eventData.eligibleForClick = false;
            eventData.pointerClick = null;
            _button.OnPointerUp(eventData);
            if (_sink != null) _sink.OnPointerUp(eventData);

            _press = _turn == _runner.Turn && _pad.TryAdopt(eventData) ? Press.Pull : Press.Void;
        }

        private bool IsMine(PointerEventData eventData)
        {
            return _press != Press.None && eventData.pointerId == _pointerId && eventData.button == PointerEventData.InputButton.Left;
        }
    }
}
