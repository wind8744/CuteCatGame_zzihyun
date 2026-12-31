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
    /// 층마다 그림 하나라, S8a 의 그림은 그 자리에 갈아 끼우면 된다.
    /// </summary>
    public sealed class TitleRoom : MonoBehaviour
    {
        [SerializeField] private NightAsset _night;
        [SerializeField] private CatLooksAsset _cats;
        [SerializeField] private TableArtAsset _art;
        [SerializeField] private Image _sky;
        [SerializeField] private RectTransform _sash;
        [SerializeField] private float _openHeight = 34f;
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
            _cat.sprite = _cats.Mine(worn.Fur).Poses.GetSprite(CatPose.Stand);
            _chalk.sprite = _art.Chalk(worn.Chalk);
            IsOpen = night.IsEndingSeen;
            _shut ??= _sash.anchoredPosition;
            _sash.anchoredPosition = _shut.Value + Vector2.up * (IsOpen ? _openHeight : 0f);
        }
    }
}
