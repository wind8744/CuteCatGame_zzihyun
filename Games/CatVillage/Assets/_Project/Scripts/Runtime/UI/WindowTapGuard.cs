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
    /// 으뜸 버튼이 재화를 쓰는 확인 창(넓히기)은 더 길게 막는다 (GameSettings.SpendGuardSeconds). 화면 전체가 버튼인 정산 판은 제 시간이 있다 (SummaryGuardSeconds). 키보드(HudKeys)도 이 창의 Seconds 만큼 기다린다.
    /// </summary>
    public sealed class WindowTapGuard : MonoBehaviour
    {
        [SerializeField] private Graphic _shield;
        [SerializeField] private GameSettings _settings;
        [Tooltip("Spending: a confirm window whose primary button spends coins (GameSettings.SpendGuardSeconds). Summary: the day summary (SummaryGuardSeconds).")]
        [SerializeField] private WindowGuardKind _kind;

        private float _openedAt;

        /// <summary>이 창이 켜진 뒤 누름을 막는 시간 (실제 시간, 초).</summary>
        public float Seconds => _kind switch
        {
            WindowGuardKind.Spending => _settings.SpendGuardSeconds,
            WindowGuardKind.Summary => _settings.SummaryGuardSeconds,
            _ => _settings.WindowTapGuardSeconds,
        };

        /// <summary>막이 떠 있어 창 안의 버튼이 탭을 받지 않으면 true.</summary>
        public bool IsGuarding => _shield.enabled;

        private void OnEnable()
        {
            _openedAt = Time.unscaledTime;
            SetShield(Seconds > 0f);
        }

        private void Update()
        {
            // 막이 걷힌 뒤에는 비교 하나뿐이다. 할당이 없다.
            if (_shield.enabled && Time.unscaledTime - _openedAt >= Seconds)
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
