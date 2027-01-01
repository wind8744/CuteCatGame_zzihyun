using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Play;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 엔딩의 사장님 손 (허브 §10.2): 전등의 줄을 당기고, 난간에 얹혀 천을 내려다보고, 창턱의 초크를 집어 두 줄을 쓰고, 돌려놓고 나간다.
    /// 자리는 때에서만 나온다 (EndingBeats): 누르면 다음 마디로 건너뛰어도 어긋나지 않는다. 그림의 피벗이 쥔 것의 자리다.
    /// </summary>
    public sealed class OwnerHand : MonoBehaviour
    {
        private const float PullTilt = 32f;
        private const float RestTilt = 24f;
        private const float WriteTilt = 46f;

        [SerializeField] private Image _hand;
        [SerializeField] private Image _chalk;
        [SerializeField] private RectTransform _cord;
        [SerializeField] private Sprite _pull;
        [SerializeField] private Sprite _rest;
        [SerializeField] private Sprite _write;

        // 줄의 끝: 화면의 한가운데에서 오른쪽으로, 위에서 아래로 (pt)
        [SerializeField] private Vector2 _cordEnd = new Vector2(64f, -168f);
        [SerializeField] private float _tug = 16f;

        private RectTransform _panel;
        private Canvas _canvas;
        private bool _isCalm;

        /// <summary>손이 화면에 있나.</summary>
        public bool IsShown => _hand.gameObject.activeSelf;

        /// <summary>고른 초크를 쥐고 처음으로 돌아간다.</summary>
        public void Open(Sprite chalk)
        {
            _panel = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
            _chalk.sprite = chalk;
            _isCalm = Services.Get<DeviceSettings>().IsReduceShakeOn;
        }

        /// <param name="sillChalk">창턱의 초크 (픽셀).</param>
        /// <param name="first">첫 줄에서 초크가 닿은 자리 (이 판의 좌표). 쓰기 전에는 줄의 앞이다.</param>
        /// <param name="second">둘째 줄의 그것.</param>
        public void Draw(float time, TableLayout layout, Vector2 sillChalk, Vector2 first, Vector2 second)
        {
            bool isShown = time > EndingBeats.Reach && time < EndingBeats.Gone;
            _hand.gameObject.SetActive(isShown);
            bool isHolding = time >= EndingBeats.Pick && time < EndingBeats.PutBack;
            _chalk.gameObject.SetActive(isShown && isHolding);
            Vector2 cord = DrawCord(time);
            if (!isShown || layout.PixelsPerUnit <= 0f) return;

            const float Aside = 110f;
            Rect area = _panel.rect;
            var outside = new Vector2(area.xMax + Aside, area.center.y);
            Vector2 rail = ToPanel(layout.ToPixel(0.74, 0.02));
            Vector2 sill = ToPanel(sillChalk);
            if (time < EndingBeats.LetGo) Put(_pull, Vector2.Lerp(outside, cord, Ease(time, EndingBeats.Reach, EndingBeats.Grip)), PullTilt);
            else if (time < EndingBeats.Rise) Put(_rest, Vector2.Lerp(cord, rail, Ease(time, EndingBeats.LetGo, EndingBeats.Rest)), Mathf.Lerp(PullTilt, RestTilt, Ease(time, EndingBeats.LetGo, EndingBeats.Rest)));
            else if (time < EndingBeats.Pick) Put(_write, Vector2.Lerp(rail, sill, Ease(time, EndingBeats.Rise, EndingBeats.Pick)), Mathf.Lerp(RestTilt, WriteTilt, Ease(time, EndingBeats.Rise, EndingBeats.Pick)));
            else if (time < EndingBeats.First) Put(_write, Vector2.Lerp(sill, first, Ease(time, EndingBeats.Pick, EndingBeats.First)), WriteTilt);
            else if (time < EndingBeats.FirstDone) Put(_write, first + Scribble(time), WriteTilt);
            else if (time < EndingBeats.Second) Put(_write, Vector2.Lerp(first, second, Ease(time, EndingBeats.FirstDone, EndingBeats.Second)), WriteTilt);
            else if (time < EndingBeats.SecondDone) Put(_write, second + Scribble(time), WriteTilt);
            else if (time < EndingBeats.PutBack) Put(_write, Vector2.Lerp(second, sill, Ease(time, EndingBeats.SecondDone, EndingBeats.PutBack)), WriteTilt);
            else Put(_rest, Vector2.Lerp(sill, outside, Ease(time, EndingBeats.PutBack, EndingBeats.Gone)), WriteTilt);
        }

        // 줄은 손이 오기 전에 내려와 있고, 놓으면 위로 튕겨 올라간다
        private Vector2 DrawCord(float time)
        {
            const float Down = 1.2f;
            const float Away = 420f;
            const float Fast = 0.5f;
            bool isShown = time > Down && time < EndingBeats.LetGo + Fast;
            _cord.gameObject.SetActive(isShown);
            float pulled = Ease(time, EndingBeats.Grip, EndingBeats.Light - 0.2f) - Ease(time, EndingBeats.Light - 0.1f, EndingBeats.LetGo);
            float gone = 1f - Ease(time, Down, EndingBeats.Reach) + Ease(time, EndingBeats.LetGo, EndingBeats.LetGo + Fast);
            Vector2 end = _cordEnd + Vector2.down * (_tug * pulled) + Vector2.up * (Away * gone);
            _cord.anchoredPosition = end;
            return new Vector2(_panel.rect.center.x + end.x, _panel.rect.yMax + end.y);
        }

        private void Put(Sprite pose, Vector2 place, float tilt)
        {
            if (_hand.sprite != pose)
            {
                _hand.sprite = pose;
                _hand.rectTransform.pivot = pose.pivot / pose.rect.size;
            }

            _hand.rectTransform.localPosition = place;
            _hand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _chalk.rectTransform.localPosition = place;
        }

        // 쓰는 동안의 잔손질. 흔들림을 줄이면 줄만 따라간다.
        private Vector2 Scribble(float time)
        {
            const float Speed = 21f;
            const float Reach = 2.2f;
            return _isCalm ? Vector2.zero : new Vector2(0f, Reach * Mathf.Sin(time * Speed));
        }

        private Vector2 ToPanel(Vector2 pixel)
        {
            Camera eye = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_panel, pixel, eye, out Vector2 place);
            return place;
        }

        private static float Ease(float time, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, time));
    }
}
