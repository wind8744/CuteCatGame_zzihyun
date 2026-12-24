using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>도장 하나의 자리: 비어 있으면 테두리만, 받았으면 찍힌 도장이다. 고양이의 한 수(발바닥)는 비어 있는 동안 몇 타에 넣으면 되는지를 안에 적는다 (허브 §6.5).</summary>
    public sealed class StampSlot : MonoBehaviour
    {
        [SerializeField] private Image _empty;
        [SerializeField] private Image _full;
        [Tooltip("The strokes to aim for, written in the empty stamp. Only the paw has one.")]
        [SerializeField] private TMP_Text _target;

        private bool _hasTarget;

        /// <summary>찍혀 있다.</summary>
        public bool IsFull => _full.enabled;

        public void Show(bool isFull)
        {
            _full.enabled = isFull;
            _empty.enabled = !isFull;
            if (_target != null) _target.enabled = _hasTarget && !isFull;
        }

        /// <summary>비어 있는 동안 적어 둘 타수. Show 보다 먼저 부른다.</summary>
        public void SetTarget(int strokes)
        {
            _hasTarget = true;
            _target.text = strokes.ToString();
        }

        /// <summary>찍힌 도장의 크기 (찍히는 순간에 눌렸다가 돌아온다).</summary>
        public void SetSize(float size)
        {
            _full.transform.localScale = new Vector3(size, size, 1f);
        }
    }
}
