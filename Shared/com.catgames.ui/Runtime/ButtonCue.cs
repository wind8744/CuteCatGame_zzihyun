using UnityEngine;
using UnityEngine.UI;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.UI
{
    /// <summary>
    /// 단추를 누르면 소리 하나를 낸다. 재생기(SoundPlayer)는 Services 에서 찾고, 없으면 조용하다.
    /// 재생기가 씬을 넘어 살아 있어 씬을 여는 단추의 소리도 잘리지 않는다. 꺼진 단추(interactable)는 눌리지 않으므로 소리도 없다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonCue : MonoBehaviour
    {
        [SerializeField] private SoundCueAsset _sound;

        private Button _button;

        /// <summary>누르면 나는 소리. 비어 있으면 조용하다.</summary>
        public SoundCueAsset Sound
        {
            get => _sound;
            set => _sound = value;
        }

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
            if (_sound != null && Services.TryGet(out SoundPlayer player)) player.Play(_sound.Cue);
        }
    }
}
