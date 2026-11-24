using System.Threading;
using UnityEngine;

namespace CatGames.CatVillage.UI
{
    /// <summary>화면 전체를 덮는 검은 막의 투명도를 바꿔 장면 전환을 가린다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenFader : MonoBehaviour
    {
        private CanvasGroup _group;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        /// <summary>지정한 시간에 걸쳐 투명도를 바꾼다. 게임 시간 배속의 영향을 받지 않는다.</summary>
        public async Awaitable FadeAsync(float targetAlpha, float duration, CancellationToken cancellationToken = default)
        {
            float startAlpha = _group.alpha;
            float elapsed = 0f;

            // 화면이 가려지는 동안에는 아래의 조작을 막는다.
            _group.blocksRaycasts = true;

            while (elapsed < duration)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
                elapsed += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
            }

            _group.alpha = targetAlpha;
            _group.blocksRaycasts = targetAlpha > 0f;
        }
    }
}
