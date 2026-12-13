using UnityEngine;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 이 오브젝트가 켜져 있는 동안 다른 HUD 묶음(CanvasGroup)을 보이지 않게 한다 (M10c R2: 대사 창이 떠 있는 동안 아래의 안내를 숨긴다).
    /// 대상의 켜짐과 그 주인의 상태(안내의 시간, 글자)는 건드리지 않고 알파만 바꾼다. 꺼지면 되돌린다.
    /// </summary>
    public sealed class HideWhileShown : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _target;

        private void OnEnable()
        {
            _target.alpha = 0f;
        }

        private void OnDisable()
        {
            if (_target != null)
            {
                _target.alpha = 1f;
            }
        }
    }
}
