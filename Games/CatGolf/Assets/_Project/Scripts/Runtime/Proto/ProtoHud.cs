using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.Proto
{
    /// <summary>
    /// 임시 판의 숫자와 단추 (S1b). 글자는 없다: 위에는 홀 번호와 "타수/파", 아래에는 앞뒤 홀, 남은 덮치기, 저절로 느려지기, 다시 하기.
    /// 정식 HUD 는 S3 에서 만든다.
    /// </summary>
    public sealed class ProtoHud : MonoBehaviour
    {
        private const string BuiltinFont = "LegacyRuntime.ttf";
        private const int NumberSize = 34;
        private const float Side = 30f;
        private const float ButtonGap = 58f;
        private const float ButtonSize = 52f;
        private const float BottomLine = 46f;
        private const float TopLine = -58f;
        private const float DimAlpha = 0.35f;
        private const float PulseSpeed = 6f;
        private const float PulseSize = 0.18f;

        private Text _hole;
        private Text _strokes;
        private CanvasGroup _paw;
        private CanvasGroup _slow;
        private RectTransform _next;
        private GameObject _pause;
        private ProtoShapes _shapes;
        private int _shownStrokes = -1;
        private int _shownPar = -1;

        public event Action RestartPressed;
        public event Action NextPressed;
        public event Action PreviousPressed;
        public event Action SlowPressed;

        private void Awake()
        {
            _shapes = new ProtoShapes();
            var font = Resources.GetBuiltinResource<Font>(BuiltinFont);
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);
            var bottomLeft = Vector2.zero;
            var bottomRight = new Vector2(1f, 0f);

            RectTransform flag = Rect("HoleIcon", transform, topLeft, new Vector2(Side, TopLine), Vector2.one * 30f);
            Picture(flag, _shapes.Square, Color.white, new Vector2(-5f, 0f), new Vector2(3f, 30f), 0f);
            Picture(flag, _shapes.Triangle, ProtoPalette.Flag, new Vector2(5f, 7f), new Vector2(16f, 18f), -90f);
            _hole = Number("HoleNumber", font, topLeft, new Vector2(Side + 58f, TopLine), TextAnchor.MiddleLeft);

            RectTransform ball = Rect("StrokeIcon", transform, topRight, new Vector2(-Side - 86f, TopLine), Vector2.one * 24f);
            Picture(ball, _shapes.Disc, Color.white, Vector2.zero, Vector2.one * 22f, 0f);
            _strokes = Number("Strokes", font, topRight, new Vector2(-Side - 28f, TopLine), TextAnchor.MiddleRight);

            RectTransform previous = Button("PreviousButton", bottomLeft, new Vector2(Side, BottomLine), () => PreviousPressed?.Invoke());
            Picture(previous, _shapes.Triangle, Color.white, Vector2.zero, new Vector2(26f, 22f), 90f);
            _next = Button("NextButton", bottomLeft, new Vector2(Side + ButtonGap, BottomLine), () => NextPressed?.Invoke());
            Picture(_next, _shapes.Triangle, Color.white, Vector2.zero, new Vector2(26f, 22f), -90f);

            RectTransform paw = Rect("PounceLeft", transform, new Vector2(0.5f, 0f), new Vector2(0f, BottomLine), Vector2.one * 40f);
            _paw = paw.gameObject.AddComponent<CanvasGroup>();
            Picture(paw, _shapes.Disc, ProtoPalette.Pink, new Vector2(0f, -7f), new Vector2(24f, 19f), 0f);
            var toe = new Vector2(9f, 12f);
            Picture(paw, _shapes.Disc, ProtoPalette.Pink, new Vector2(-15f, 4f), toe, 24f);
            Picture(paw, _shapes.Disc, ProtoPalette.Pink, new Vector2(-5.5f, 12f), toe, 8f);
            Picture(paw, _shapes.Disc, ProtoPalette.Pink, new Vector2(5.5f, 12f), toe, -8f);
            Picture(paw, _shapes.Disc, ProtoPalette.Pink, new Vector2(15f, 4f), toe, -24f);

            RectTransform slow = Button("SlowButton", bottomRight, new Vector2(-Side - ButtonGap, BottomLine), () => SlowPressed?.Invoke());
            _slow = slow.gameObject.AddComponent<CanvasGroup>();
            Picture(slow, _shapes.Triangle, Color.white, new Vector2(0f, 7f), new Vector2(22f, 14f), 180f);
            Picture(slow, _shapes.Triangle, Color.white, new Vector2(0f, -7f), new Vector2(22f, 14f), 0f);

            RectTransform restart = Button("RestartButton", bottomRight, new Vector2(-Side, BottomLine), () => RestartPressed?.Invoke());
            Picture(restart, _shapes.Arc, Color.white, Vector2.zero, Vector2.one * 36f, 0f);
            Picture(restart, _shapes.Triangle, Color.white, new Vector2(13f, 3f), new Vector2(16f, 13f), 180f);

            RectTransform pause = Rect("Suspended", transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 90f);
            Picture(pause, _shapes.Square, Color.white, new Vector2(-17f, 0f), new Vector2(18f, 70f), 0f);
            Picture(pause, _shapes.Square, Color.white, new Vector2(17f, 0f), new Vector2(18f, 70f), 0f);
            _pause = pause.gameObject;
        }

        private void OnDestroy()
        {
            _shapes.Dispose();
        }

        public void ShowHole(int number)
        {
            _hole.text = number.ToString();
        }

        /// <summary>프레임마다 부른다. 바뀐 것만 고친다.</summary>
        public void Show(HolePlay play, bool canGoOn)
        {
            int strokes = play.Session.Strokes;
            int par = play.Field.Hole.Par;
            if (strokes != _shownStrokes || par != _shownPar)
            {
                _shownStrokes = strokes;
                _shownPar = par;
                _strokes.text = strokes + "/" + par;
            }

            bool isPounceLeft = !play.Session.IsRolling || !play.Session.Stroke.HasPounced;
            SetAlpha(_paw, isPounceLeft ? 1f : DimAlpha);
            SetAlpha(_slow, play.IsAutoSlowOn ? 1f : DimAlpha);
            float pulse = canGoOn ? 1f + PulseSize * (1f + Mathf.Sin(Time.unscaledTime * PulseSpeed)) : 1f;
            _next.localScale = new Vector3(pulse, pulse, 1f);
            if (_pause.activeSelf != play.IsSuspended) _pause.SetActive(play.IsSuspended);
        }

        private static void SetAlpha(CanvasGroup group, float alpha)
        {
            if (group.alpha != alpha) group.alpha = alpha;
        }

        private RectTransform Button(string name, Vector2 anchor, Vector2 position, Action pressed)
        {
            RectTransform rect = Rect(name, transform, anchor, position, Vector2.one * ButtonSize);
            var plate = rect.gameObject.AddComponent<Image>();
            plate.sprite = _shapes.Disc;
            plate.color = new Color(0f, 0f, 0f, 0.28f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.onClick.AddListener(() => pressed());
            return rect;
        }

        private Text Number(string name, Font font, Vector2 anchor, Vector2 position, TextAnchor alignment)
        {
            RectTransform rect = Rect(name, transform, anchor, position, new Vector2(80f, 44f));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = NumberSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = Color.white;
            return text;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Picture(Transform parent, Sprite shape, Color color, Vector2 position, Vector2 size, float degrees)
        {
            RectTransform rect = Rect("Picture", parent, new Vector2(0.5f, 0.5f), position, size);
            rect.localRotation = Quaternion.Euler(0f, 0f, degrees);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = shape;
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
