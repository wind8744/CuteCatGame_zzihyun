using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 글자 딱지 하나 (퍽!, 쾅!). 프리팹 `P_WordSticker`. 낱말마다 표에 묶인 라벨이 하나씩 있고 그중 하나만 그린다.
    /// 라벨의 오브젝트는 끄지 않는다: 켤 때마다 현지화가 표를 다시 읽는다.
    /// </summary>
    public sealed class WordSticker : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _plate;
        [SerializeField] private Sprite _burst;
        [SerializeField] private Sprite _puff;

        // WordKind 의 번호 순서
        [SerializeField] private MeshRenderer[] _words;

        private ImpactFxAsset _fx;
        private float _age;
        private float _size;
        private int _word;
        private CatBody _first;
        private CatBody _second;
        private float _x;
        private float _y;

        /// <summary>보이는 중이면 true.</summary>
        public bool IsShown { get; private set; }

        /// <summary>지금(또는 마지막에) 보인 낱말.</summary>
        public WordKind Word => (WordKind)_word;

        /// <summary>씬에 한 번만 부른다.</summary>
        public void Build(ImpactFxAsset fx, int order)
        {
            _fx = fx;
            _plate.sortingOrder = order;
            foreach (MeshRenderer word in _words) word.sortingOrder = order + 1;
            Hide();
        }

        /// <summary>두 고양이(혼자면 같은 것 둘)의 머리 위에 낱말을 띄운다.</summary>
        public void Show(WordKind word, CatBody first, CatBody second, float x, float size, float tilt)
        {
            _first = first;
            _second = second;
            _x = x;
            _y = float.MinValue;
            _words[_word].enabled = false;
            _word = (int)word;
            _age = 0f;
            _size = size;
            IsShown = true;
            _plate.sprite = word == WordKind.Whiff ? _puff : _burst;
            _plate.enabled = true;
            _words[_word].enabled = true;
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Draw();
        }

        public void Hide()
        {
            IsShown = false;
            _plate.enabled = false;
            foreach (MeshRenderer word in _words) word.enabled = false;
        }

        public void Render(float deltaTime)
        {
            if (!IsShown) return;
            _age += deltaTime;
            if (_age >= _fx.WordSeconds) Hide();
            else Draw();
        }

        // 커졌다 제 크기로 붙고, 끝에서 작아진다
        private void Draw()
        {
            float pop = _age / _fx.WordPopSeconds;
            float scale = pop < 1f ? Mathf.Lerp(0f, _fx.WordPopScale, pop) : Mathf.Lerp(_fx.WordPopScale, 1f, pop - 1f);
            float left = (_fx.WordSeconds - _age) / _fx.WordOutSeconds;

            // 치고 나가는 고양이와 날아가는 고양이보다 늘 위에 있다. 내려오지는 않는다.
            _y = Mathf.Max(_y, Mathf.Max(_first.Y, _second.Y) + _fx.WordLift);
            transform.localPosition = new Vector3(_x, _y, 0f);
            transform.localScale = Vector3.one * (_size * scale * Mathf.Clamp01(left));
        }
    }
}
