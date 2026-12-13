using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 탭한 프레임에 열리는 창(가게, 게시판, 대사, 지도…)이 켜진 뒤 잠깐(GameSettings.WindowTapGuardSeconds, 실제 시간) 창 안의 버튼을 누르지 못하게 한다.
    /// 광클의 둘째 탭이 막 뜬 창의 버튼(사기, 닫기, 주기)을 누르지 않게 하려는 것이다. 창의 가장 위에 깔린 투명한 막(_shield)이 그동안 탭을 받아 버린다.
    /// 막은 쉬는 동안 그림도 탭 받기도 꺼져 있다 (그리지 않고, 저장된 씬에서 탭을 받는 것으로 세지 않는다).
    /// 버튼의 그림을 바꾸지 않으므로(꺼짐 회색이 깜빡이지 않는다) 눈에 보이지 않는다. 이 컴포넌트는 창과 함께 켜지고 꺼지는 오브젝트에 붙는다.
    /// </summary>
    public sealed class WindowTapGuard : MonoBehaviour
    {
        [SerializeField] private Graphic _shield;
        [SerializeField] private GameSettings _settings;

        private float _openedAt;

        /// <summary>막이 떠 있어 창 안의 버튼이 탭을 받지 않으면 true.</summary>
        public bool IsGuarding => _shield.enabled;

        private void OnEnable()
        {
            _openedAt = Time.unscaledTime;
            SetShield(_settings.WindowTapGuardSeconds > 0f);
        }

        private void Update()
        {
            // 막이 걷힌 뒤에는 비교 하나뿐이다. 할당이 없다.
            if (_shield.enabled && Time.unscaledTime - _openedAt >= _settings.WindowTapGuardSeconds)
            {
                SetShield(false);
            }
        }

        private void SetShield(bool isOn)
        {
            _shield.enabled = isOn;
            _shield.raycastTarget = isOn;
        }
    }
}
