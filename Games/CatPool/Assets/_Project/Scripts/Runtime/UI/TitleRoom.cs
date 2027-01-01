using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 타이틀의 그림: 당구장의 창가 (허브 §12). 창밖은 지금 시각의 하늘이고, 창턱에 내 고양이와 내 초크가 있다. 엔딩을 본 뒤로는 창이 늘 조금 열려 있다 (허브 §10.2).
    /// 
    /// 불을 끄고 문을 닫은 가게라 창가의 물건은 그 하늘의 빛깔로 어둡고, 벽시계는 지금 시각이다. 밑의 당구대는 내가 고른 천이다.
    /// </summary>
    public sealed class TitleRoom : MonoBehaviour
    {
        [SerializeField] private NightAsset _night;
        [SerializeField] private CatLooksAsset _cats;
        [SerializeField] private TableArtAsset _art;
        [SerializeField] private Image _sky;
        [SerializeField] private Image _moon;
        [SerializeField] private RectTransform _sash;
        [SerializeField] private float _openHeight = 34f;
        [SerializeField] private RectTransform _clockHand;
        [SerializeField] private Image _table;
        [Tooltip("Everything that the light of the sky dims.")]
        [SerializeField] private Graphic[] _dim;
        [SerializeField] private Image[] _prints;
        [SerializeField] private Image _cat;
        [SerializeField] private Image _chalk;

        private Vector2? _shut;

        /// <summary>창이 조금 열려 있나.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>지금의 밤과 꾸미기대로 놓는다.</summary>
        public void Refresh()
        {
            var night = Services.Get<NightBook>();
            WornLooks worn = WornLooks.Now();
            NightSky sky = _night.TryGet(night.Now, out RivalAsset rival) ? rival.Sky : NightSky.Dawn;
            _sky.sprite = _art.Sky(sky, Services.Get<DeviceSettings>().IsReduceShakeOn);
            _sky.rectTransform.anchoredPosition = new Vector2(ShiftOf(sky), 0f);
            HangMoon(_art.Moon(sky));
            foreach (Graphic one in _dim) one.color = LightOf(sky);
            const float DegreesPerHour = 30f;
            const int Closing = 7;
            _clockHand.localRotation = Quaternion.Euler(0f, 0f, -DegreesPerHour * (night.Now == NightHours.None ? Closing : night.Now));
            _table.sprite = _art.Table(worn.Cloth);
            foreach (Image print in _prints) print.color = PoolPalette.ChalkOf(worn.Chalk);
            _cat.sprite = _cats.Mine(worn.Fur).Poses.GetSprite(CatPose.Stand);
            _chalk.sprite = _art.Chalk(worn.Chalk);
            IsOpen = night.IsEndingSeen;
            _shut ??= _sash.anchoredPosition;
            _sash.anchoredPosition = _shut.Value + Vector2.up * (IsOpen ? _openHeight : 0f);
        }

        // 달의 피벗은 하늘의 피벗 (아래의 한가운데) 과 같은 자리다
        private void HangMoon(Sprite moon)
        {
            _moon.gameObject.SetActive(moon != null);
            if (moon == null) return;
            _moon.sprite = moon;
            float point = _sky.rectTransform.rect.height / _sky.sprite.rect.height;
            _moon.rectTransform.sizeDelta = moon.rect.size * point;
            _moon.rectTransform.anchoredPosition = (moon.rect.size * 0.5f - moon.pivot) * point;
        }

        // 하늘의 그림은 창보다 넓다. 달이 유리에 들게 옆으로 민다.
        private static float ShiftOf(NightSky sky)
        {
            const float Side = 88f;
            switch (sky)
            {
                case NightSky.Night: return Side;
                case NightSky.Rain: return 0f;
                default: return -Side;
            }
        }

        private static Color LightOf(NightSky sky)
        {
            switch (sky)
            {
                case NightSky.Dusk: return new Color32(0xDE, 0xC4, 0xC8, 0xFF);
                case NightSky.Night: return new Color32(0x96, 0x9C, 0xC4, 0xFF);
                case NightSky.Rain: return new Color32(0xB2, 0xBC, 0xC8, 0xFF);
                default: return new Color32(0xE2, 0xE8, 0xEE, 0xFF);
            }
        }
    }
}
