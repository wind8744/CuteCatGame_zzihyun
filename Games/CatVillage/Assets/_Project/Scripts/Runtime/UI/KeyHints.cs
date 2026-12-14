using UnityEngine;
using UnityEngine.InputSystem;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 조작 뭉치의 키 표시 (M10d S6b, 설계 2.9): 마지막 입력이 키보드면 동작 버튼·든 것 칸·지도 버튼에 작은 글쇠 이름(스페이스, I, M)을 보이고,
    /// 화면을 누르거나 마우스를 누르면 숨긴다. 처음에는 숨어 있다 (터치 기기에서는 끝까지 보이지 않는다).
    /// 글자는 씬 라벨이 표에서 받는다 (LocalizeStringEvent). Update 는 비교와 켜고 끄기뿐이라 할당하지 않는다.
    /// </summary>
    public sealed class KeyHints : MonoBehaviour
    {
        [SerializeField] private GameObject[] _hints = new GameObject[0];

        /// <summary>키 표시가 보이면 true.</summary>
        public bool IsShown { get; private set; }

        private void Awake()
        {
            SetShown(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (!IsShown && keyboard != null && keyboard.anyKey.wasPressedThisFrame)
            {
                SetShown(true);
                return;
            }

            Pointer pointer = Pointer.current;
            if (IsShown && pointer != null && pointer.press.wasPressedThisFrame)
            {
                SetShown(false);
            }
        }

        private void SetShown(bool isShown)
        {
            IsShown = isShown;
            for (int i = 0; i < _hints.Length; i++)
            {
                if (_hints[i] != null)
                {
                    _hints[i].SetActive(isShown);
                }
            }
        }
    }
}
