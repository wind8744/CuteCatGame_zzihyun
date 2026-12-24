using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatGolf.UI
{
    /// <summary>도장 하나의 자리: 비어 있으면 테두리만, 받았으면 찍힌 도장이다. 결과 띠와 규칙서가 함께 쓴다.</summary>
    public sealed class StampSlot : MonoBehaviour
    {
        [SerializeField] private Image _empty;
        [SerializeField] private Image _full;

        /// <summary>찍혀 있다.</summary>
        public bool IsFull => _full.enabled;

        public void Show(bool isFull)
        {
            _full.enabled = isFull;
            _empty.enabled = !isFull;
        }

        /// <summary>찍힌 도장의 크기 (찍히는 순간에 눌렸다가 돌아온다).</summary>
        public void SetSize(float size)
        {
            _full.transform.localScale = new Vector3(size, size, 1f);
        }
    }
}
