using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Sim;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>하던 판이 있는데 다른 판을 시작할 때 접을지 묻는 쪽지 (벽시계의 것과 같은 꼴). 구슬판과 둘이서의 판 고르기가 저마다 하나씩 갖는다.</summary>
    public sealed class CaromFold : MonoBehaviour
    {
        [SerializeField] private TMP_Text _line;
        [SerializeField] private Button _yes;
        [SerializeField] private Button _no;

        [Tooltip("What steps aside while this asks.")]
        [SerializeField] private GameObject[] _behind;

        // 답은 물음을 부른 단추와 같은 자리에 선다
        [SerializeField] private TapGuard _guard;

        /// <summary>접겠다고 답했다.</summary>
        public event Action Folded;

        private void OnEnable()
        {
            _yes.onClick.AddListener(OnYesClicked);
            _no.onClick.AddListener(OnNoClicked);
        }

        private void OnDisable()
        {
            _yes.onClick.RemoveListener(OnYesClicked);
            _no.onClick.RemoveListener(OnNoClicked);
        }

        /// <summary>그 놀이의 하던 판을 접을지 묻는다.</summary>
        public void Ask(CaromGame game)
        {
            _line.text = string.Format(GameText.Find(GameText.CaromFold), GameText.Find(GameText.NameOf(game)));
            Show(true);
            _guard.Hold();
        }

        public void Close() => Show(false);

        private void Show(bool isAsking)
        {
            gameObject.SetActive(isAsking);
            foreach (GameObject one in _behind) one.SetActive(!isAsking);
        }

        private void OnNoClicked()
        {
            Close();
            _guard.Hold();
        }

        private void OnYesClicked()
        {
            Close();
            Folded?.Invoke();
        }
    }
}
