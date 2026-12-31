using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 둘이서 칠 때 폰을 넘기는 동안 쉬는 세기 띠의 자리에 서는 판: 받을 편의 표시와 말 (허브 §10.3). 편마다 하나씩 만들어 두고 비치기만 바꾼다.
    /// 누름은 받지 않는다: 화면의 어디를 눌러도 받은 것이다.
    /// </summary>
    public sealed class PassBar : MonoBehaviour
    {
        [SerializeField] private Graphic[] _parts;

        /// <summary>보이거나 숨긴다. 할당하지 않는다.</summary>
        public void Show(bool isShown)
        {
            foreach (Graphic part in _parts) part.canvasRenderer.SetAlpha(isShown ? 1f : 0f);
        }
    }
}
