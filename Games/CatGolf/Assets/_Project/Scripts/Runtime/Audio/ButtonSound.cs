using UnityEngine;
using UnityEngine.UI;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.Audio
{
    /// <summary>단추를 누르면 소리 하나를 낸다. 재생기가 씬을 넘어 살아 있어 씬을 여는 단추의 소리도 잘리지 않는다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour
    {
        [SerializeField] private SoundSetAsset _set;
        [SerializeField] private GolfSoundId _sound = GolfSoundId.UiTap;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnButtonClicked);
        }

        private void OnButtonClicked()
        {
            if (Services.TryGet(out SoundPlayer player)) player.Play(_set.Get(_sound));
        }
    }
}
