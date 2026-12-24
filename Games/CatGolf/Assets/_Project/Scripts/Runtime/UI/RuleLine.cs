using UnityEngine;
using UnityEngine.Localization.Components;
using CatGames.CatGolf.Core;

namespace CatGames.CatGolf.UI
{
    /// <summary>규칙서의 조문 한 줄. 아직 못 얻은 것은 번호와 빈 자리만 옅게 보인다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RuleLine : MonoBehaviour
    {
        private const float UnwrittenAlpha = 0.45f;

        [SerializeField] private LocalizeStringEvent _number;
        [SerializeField] private LocalizeStringEvent _text;
        [SerializeField] private GameObject _new;

        /// <summary>새 표시가 켜져 있다.</summary>
        public bool IsNewShown => _new.activeSelf;

        /// <param name="textKey">얻은 조문의 글의 키. 못 얻었으면 null 이다.</param>
        public void Show(string numberKey, int number, string textKey, bool isNew)
        {
            LabelText.Show(_number, numberKey, number);
            LabelText.Show(_text, textKey ?? GameText.BookUnwritten);
            GetComponent<CanvasGroup>().alpha = textKey == null ? UnwrittenAlpha : 1f;
            _new.SetActive(isNew);
        }
    }
}
