using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>판을 처음 이겨 새 소품을 얻은 순간. 챙기면 대진표로 간다.</summary>
    public sealed class RewardCard : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Image _picture;

        // 아이콘의 자리는 ItemKind 의 번호 − 1 이다
        [SerializeField] private Sprite[] _icons = Array.Empty<Sprite>();
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private LocalizeStringEvent _note;
        [SerializeField] private string _nameKeyPrefix;
        [SerializeField] private string _noteKeyPrefix;
        [SerializeField] private Button _takeButton;
        [SerializeField] private AudioSetAsset _audio;

        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<RewardShown>(OnRewardShown);
            _takeButton.onClick.AddListener(OnTakeButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RewardShown>(OnRewardShown);
            _takeButton.onClick.RemoveListener(OnTakeButtonClicked);
        }

        private void OnRewardShown(RewardShown message)
        {
            _picture.sprite = _icons[(int)message.Item - 1];
            string item = message.Item.ToString();
            _name.SetEntry(_nameKeyPrefix + item);
            _note.SetEntry(_noteKeyPrefix + item);
            _content.SetActive(true);
            if (Services.TryGet(out SoundPlayer player)) player.Play(_audio.Get(SoundId.Confetti));
        }

        private void OnTakeButtonClicked()
        {
            _bus.Publish(new RewardTaken());
        }
    }
}
