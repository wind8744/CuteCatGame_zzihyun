using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 정산 판의 바탕 (M10h S4): 방을 밤처럼 어둡게 덮고 (DaySettings.NightColor) 그 아래의 HUD 를 통째로 끈다. 침대의 고양이가 판 옆에 비친다.
    /// 장면을 가리는 검은 막(ScreenFader)의 바로 아래에 그려진다: 검은 막이 다 가린 사이에 켜고(Show), 검은 막이 걷히면 밤이 보이고, 판이 닫히면 걷힌다(LiftAsync).
    /// HUD 는 요소마다의 묶음(CanvasGroup)의 알파로 끈다. HUD 의 켜짐과 상태는 건드리지 않는다. 캔버스 뿌리의 묶음 하나로는 안 된다:
    /// 뿌리의 알파가 0 이면 그 묶음을 따르지 않는 자식(ignoreParentGroups)까지 캔버스 전체가 그려지지 않는다 (실측).
    /// 켜져 있는 동안 아래의 조작을 막는다. 끄는 곳은 LiftAsync 의 끝과 Hide 이고, 흐름이 어떻게 끝나든 DayCycle 이 Hide 를 부른다.
    /// 오브젝트는 쉬는 동안 꺼져 있다 (화면 전체의 투명한 그림을 그리지 않는다). 매 프레임의 갱신은 할당하지 않는다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NightBackdrop : MonoBehaviour
    {
        [SerializeField] private DaySettings _settings;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _tint;
        [Tooltip("The groups of the HUD elements drawn below the night. The action button and the guide pointer are left out: they hide themselves while the controls are locked.")]
        [SerializeField] private CanvasGroup[] _hud = new CanvasGroup[0];

        private EventBus _bus;

        /// <summary>밤이 덮여 있으면 true (걷히는 중에도 true). 이 동안 HUD 는 다 보이지 않는다.</summary>
        public bool IsShown => gameObject.activeSelf;

        /// <summary>HUD 의 투명도. 평소에는 1, 밤에는 0 이다.</summary>
        public float HudAlpha { get; private set; } = 1f;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        /// <summary>바로 밤을 덮고 HUD 를 끈다. 검은 막이 다 가린 사이에 부른다. 이미 덮여 있으면 아무 일도 없다.</summary>
        public void Show()
        {
            if (IsShown)
            {
                return;
            }

            _tint.color = _settings.NightColor;
            _group.alpha = 1f;
            SetHudAlpha(0f);

            // 처음 켤 때 Awake 가 이 줄 안에서 돈다.
            gameObject.SetActive(true);
            _bus.Publish(new HudShownChanged(false));
        }

        /// <summary>지정한 시간에 걸쳐 밤을 걷으며 HUD 를 되돌린다. 게임 시간 배속의 영향을 받지 않는다. 덮여 있지 않으면 바로 끝난다.</summary>
        public async Awaitable LiftAsync(float duration, CancellationToken cancellationToken)
        {
            float elapsed = 0f;
            while (IsShown && elapsed < duration)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                _group.alpha = 1f - progress;
                SetHudAlpha(progress);
            }

            Hide();
        }

        /// <summary>바로 걷고 HUD 를 되돌린다. 덮여 있지 않으면 아무 일도 없다.</summary>
        public void Hide()
        {
            if (!IsShown)
            {
                return;
            }

            gameObject.SetActive(false);
            SetHudAlpha(1f);
            _bus.Publish(new HudShownChanged(true));
        }

        private void SetHudAlpha(float alpha)
        {
            HudAlpha = alpha;
            for (int i = 0; i < _hud.Length; i++)
            {
                _hud[i].alpha = alpha;
            }
        }
    }
}
