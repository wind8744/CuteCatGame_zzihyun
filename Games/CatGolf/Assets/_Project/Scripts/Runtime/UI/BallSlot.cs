using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.UI
{
    /// <summary>공 모음의 한 칸. 못 얻은 공은 그 공의 검은 그림자다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class BallSlot : MonoBehaviour
    {
        [SerializeField] private Image _plate;
        [SerializeField] private Sprite _plain;
        [SerializeField] private Sprite _chosen;
        [SerializeField] private Sprite _missing;
        [SerializeField] private Image _icon;
        [SerializeField] private Color _shadow = Color.black;
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private GameObject _new;

        private Button _button;

        public event Action<BallSlot> Pressed;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        /// <param name="isNew">얻고 아직 보지 않은 공이다.</param>
        public void Show(BallKind ball, bool isOwned, bool isChosen, bool isNew)
        {
            _plate.sprite = isChosen ? _chosen : isOwned ? _plain : _missing;
            _icon.color = isOwned ? Color.white : _shadow;
            _new.SetActive(isNew);
            LabelText.Show(_name, GameText.Ball(ball));
        }

        private void OnClicked()
        {
            Pressed?.Invoke(this);
        }
    }
}
