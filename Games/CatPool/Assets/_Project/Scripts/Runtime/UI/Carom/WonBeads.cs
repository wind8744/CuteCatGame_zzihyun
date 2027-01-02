using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Progress;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatPool.UI
{
    /// <summary>결과 띠에 선 그 고양이의 구슬 셋 (M2 §5.2). 이 판에서 얻은 구슬은 칠판에서 제 자리로 날아온다. 흔들림 줄이기면 날지 않고 그 자리에 있다.</summary>
    public sealed class WonBeads : MonoBehaviour
    {
        private const float FlySeconds = 0.7f;
        private const float WaitSeconds = 0.25f;

        // 길의 가운데에서 구슬이 부푸는 배율과 옆으로 휘는 몫
        private const float Swell = 1.2f;
        private const float Bend = 0.18f;

        [Tooltip("One for every step.")]
        [SerializeField] private Image[] _full;
        [SerializeField] private Image[] _empty;
        [SerializeField] private RectTransform _flying;

        [Tooltip("Where the bead leaves from: the board at the top.")]
        [SerializeField] private RectTransform _from;

        private int _step;
        private float _time = float.PositiveInfinity;

        /// <summary>구슬이 날고 있나.</summary>
        public bool IsFlying => _time < FlySeconds;

        private void Update()
        {
            if (!IsFlying) return;
            _time += Time.deltaTime;
            Place();
        }

        /// <summary>그 칸의 고양이의 구슬을 보인다.</summary>
        /// <param name="isNew">이 판에서 그 칸의 구슬을 얻었다.</param>
        public void Show(CaromBook book, CaromCell cell, bool isNew)
        {
            gameObject.SetActive(true);
            _step = cell.Step;
            for (int step = 0; step < CaromRival.Steps; step++)
            {
                var one = new CaromCell(cell.Game, cell.Rival, step);
                _full[step].enabled = book.HasBead(one);
                _empty[step].enabled = book.IsOpen(one) && !book.HasBead(one);
            }

            bool isFlying = isNew && !Services.Get<DeviceSettings>().IsReduceShakeOn;
            _time = isFlying ? -WaitSeconds : float.PositiveInfinity;
            _flying.gameObject.SetActive(isFlying);
            if (isFlying) Place();
        }

        public void Hide()
        {
            _time = float.PositiveInfinity;
            _flying.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void Place()
        {
            bool isFlying = IsFlying;
            _full[_step].enabled = !isFlying;
            _empty[_step].enabled = isFlying;
            _flying.gameObject.SetActive(isFlying);
            if (!isFlying) return;
            float way = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_time / FlySeconds));
            Vector3 from = _from.position;
            Vector3 to = _full[_step].transform.position;
            float arc = Mathf.Sin(way * Mathf.PI);
            _flying.position = Vector3.Lerp(from, to, way) + Vector3.left * (Mathf.Abs(from.y - to.y) * Bend * arc);
            _flying.localScale = Vector3.one * (1f + (Swell - 1f) * arc);
        }
    }
}
