using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 컷을 하나씩 보여 준다 (엔딩, 크레딧). 화면 어디든 누르면 다음 컷이고, 언제든 건너뛴다.
    /// 컷이 막 바뀐 뒤의 누름은 조금 받지 않는다: 두드리던 손이 글을 읽기 전에 넘기지 않게.
    /// </summary>
    public sealed class CutShow : MonoBehaviour
    {
        [SerializeField] private GameObject[] _cuts = Array.Empty<GameObject>();

        // 컷이 열릴 때의 고양이 소리. 없으면 비어 있다.
        [SerializeField] private CatVoice[] _voices = Array.Empty<CatVoice>();
        [SerializeField] private CatVoiceId[] _voiceIds = Array.Empty<CatVoiceId>();
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _skipButton;
        [SerializeField] private CanvasGroup _hint;
        [SerializeField] private float _minSeconds = 0.6f;

        private int _index;
        private float _age;

        /// <summary>다 봤거나 건너뛰었다.</summary>
        public event Action Finished;

        public int Index => _index;

        private void OnEnable()
        {
            _nextButton.onClick.AddListener(OnNextButtonClicked);
            _skipButton.onClick.AddListener(OnSkipButtonClicked);
            Show(0);
        }

        private void OnDisable()
        {
            _nextButton.onClick.RemoveListener(OnNextButtonClicked);
            _skipButton.onClick.RemoveListener(OnSkipButtonClicked);
        }

        private void Update()
        {
            _age += ScreenClock.Delta;
            _hint.alpha = _age >= _minSeconds ? 1f : 0f;
        }

        private void Show(int index)
        {
            _index = index;
            _age = 0f;
            for (int i = 0; i < _cuts.Length; i++) _cuts[i].SetActive(i == index);
            if (_voices[index] != null && Services.TryGet(out SoundPlayer player)) player.Play(_voices[index].Get(_voiceIds[index]));
        }

        private void OnNextButtonClicked()
        {
            if (_age < _minSeconds) return;
            if (_index + 1 < _cuts.Length) Show(_index + 1);
            else Finished?.Invoke();
        }

        private void OnSkipButtonClicked()
        {
            Finished?.Invoke();
        }
    }
}
