using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.Cats;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 화면에 뜬 이모트 하나 (M2 §3.7): 보낸 고양이의 자세 그림이 말풍선에서 톡 튀어나왔다가 사라진다. 글이 없다.
    /// 자세 그림은 넷 가운데 셋뿐이라 (서기, 기쁨, 시무룩) 놀람은 선 그림에 느낌표를 붙이고 움직임으로 가른다:
    /// 인사는 갸웃, 기쁨은 두 번 통통, 놀람은 한 번 펄쩍, 시무룩은 천천히 가라앉는다. 켜고 끄는 것은 투명도다.
    /// </summary>
    public sealed class EmoteBubble : MonoBehaviour
    {
        private const float Gone = -1f;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _body;
        [SerializeField] private Image _cat;

        // 놀람에만 켜는 느낌표
        [SerializeField] private GameObject _startleMark;

        // 고양이가 보는 쪽: 내 것은 상대 쪽을, 상대의 것은 내 쪽을 본다
        [SerializeField] private CatFacing _facing;

        [Header("Feel")]
        [SerializeField] private float _popSeconds = 0.14f;
        [SerializeField] private float _holdSeconds = 1.5f;
        [SerializeField] private float _outSeconds = 0.25f;
        [SerializeField] private float _popFrom = 0.5f;
        [SerializeField] private float _hopHeight = 30f;
        [SerializeField] private float _hopSeconds = 0.3f;
        [SerializeField] private int _happyHops = 2;
        [SerializeField] private float _startleHop = 1.5f;
        [SerializeField] private float _tiltDegrees = 10f;
        [SerializeField] private float _tiltSeconds = 0.7f;
        [SerializeField] private float _sinkDepth = 14f;

        private EmoteKind _kind;
        private Vector2 _rest;
        private float _age = Gone;

        /// <summary>떠 있는가.</summary>
        public bool IsShown => _age >= 0f;

        private void Awake()
        {
            _rest = _cat.rectTransform.anchoredPosition;
            _group.alpha = 0f;
        }

        private void Update()
        {
            if (_age < 0f) return;
            _age += ScreenClock.Delta;
            float life = _popSeconds + _holdSeconds + _outSeconds;
            if (_age >= life)
            {
                _age = Gone;
                _group.alpha = 0f;
                return;
            }

            Draw();
        }

        /// <summary>그 고양이의 이모트를 띄운다. 떠 있던 것은 새것으로 바뀐다.</summary>
        public void Show(EmoteKind kind, CatLookAsset look)
        {
            CatPose pose = PoseOf(kind);
            _kind = kind;
            _cat.sprite = look.GetPicture(pose);
            _cat.rectTransform.localScale = new Vector3(look.GetPictureFacing(pose) == _facing ? 1f : -1f, 1f, 1f);
            _startleMark.SetActive(kind == EmoteKind.Startle);
            _age = 0f;
            Draw();
        }

        /// <summary>그 이모트의 자세 그림. 놀람의 그림은 따로 없어 선 그림을 쓴다.</summary>
        public static CatPose PoseOf(EmoteKind kind)
        {
            switch (kind)
            {
                case EmoteKind.Happy:
                    return CatPose.Happy;
                case EmoteKind.Sad:
                    return CatPose.Sad;
                default:
                    return CatPose.Stand;
            }
        }

        private void Draw()
        {
            float pop = Mathf.Clamp01(_age / _popSeconds);
            float left = _popSeconds + _holdSeconds + _outSeconds - _age;
            _group.alpha = Mathf.Clamp01(left / _outSeconds);
            float scale = Mathf.LerpUnclamped(_popFrom, 1f, EaseOutBack(pop));
            _body.localScale = new Vector3(scale, scale, 1f);
            float y = 0f;
            float tilt = 0f;
            switch (_kind)
            {
                case EmoteKind.Happy:
                    if (_age < _hopSeconds * _happyHops) y = Hop(Mathf.Repeat(_age, _hopSeconds) / _hopSeconds) * _hopHeight;
                    break;
                case EmoteKind.Startle:
                    if (_age < _hopSeconds) y = Hop(_age / _hopSeconds) * _hopHeight * _startleHop;
                    break;
                case EmoteKind.Sad:
                    y = -_sinkDepth * Mathf.Clamp01(_age / _holdSeconds);
                    break;
                default:
                    if (_age < _tiltSeconds) tilt = Mathf.Sin(_age / _tiltSeconds * Mathf.PI * 2f) * _tiltDegrees;
                    break;
            }

            _cat.rectTransform.anchoredPosition = new Vector2(_rest.x, _rest.y + y);
            _cat.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        // 0 에서 떠서 1 에서 내려앉는 포물선 (가운데가 1)
        private static float Hop(float t)
        {
            const float Peak = 4f;
            return Peak * t * (1f - t);
        }

        private static float EaseOutBack(float t)
        {
            const float Overshoot = 1.70158f;
            float u = t - 1f;
            return 1f + (Overshoot + 1f) * u * u * u + Overshoot * u * u;
        }
    }
}
