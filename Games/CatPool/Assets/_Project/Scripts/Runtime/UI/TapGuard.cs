using UnityEngine;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 두 번째 톡을 막는다. 화면이나 묻는 쪽지가 막 바뀐 때의 톡은 앞 화면을 보고 누른 것이라, 잠깐은 이 밑의 아무것도 눌리지 않는다.
    /// 그 사이에 댄 손가락은 나중에 떼어도 누른 것이 아니다. 모양은 그대로 둔다 (interactable 을 끄면 단추의 색이 깜박인다).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TapGuard : MonoBehaviour
    {
        // 두 번 두드리는 틈보다 길고, 읽고 누르는 사람은 못 느낀다 (초). 넘기는 때의 것 (TableHand.PassGuard) 과 같다.
        private const float Seconds = 0.4f;

        // 화면을 바꾼 프레임은 길 수 있다. 그 한 프레임이 막는 시간을 다 먹지 않게 한다 (초).
        private const float LongestFrame = 0.1f;

        [SerializeField] private CanvasGroup _group;

        private float _left;
        private bool _isShut;

        /// <summary>지금 누름을 듣지 않는가.</summary>
        public bool IsHolding => _isShut || _left > 0f;

        private void OnDisable()
        {
            _left = 0f;
            _isShut = false;
            Apply();
        }

        private void Update()
        {
            if (_left <= 0f) return;
            _left -= Mathf.Min(LongestFrame, Time.unscaledDeltaTime);
            Apply();
        }

        /// <summary>지금부터 잠깐 누름을 듣지 않는다.</summary>
        public void Hold()
        {
            _left = Seconds;
            Apply();
        }

        /// <summary>다시 열 때까지 누름을 듣지 않는다. 다른 씬을 부르는 동안이다.</summary>
        public void Shut(bool isShut)
        {
            _isShut = isShut;
            Apply();
        }

        private void Apply() => _group.blocksRaycasts = !IsHolding;
    }
}
