using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatPool.UI
{
    /// <summary>꾸미기 (허브 §10.3): 털, 초크, 천. 고르면 위의 천 조각에 그대로 보이고 곧바로 저장된다. 못 얻은 것을 누르면 얻는 법을 한 줄로 말한다.</summary>
    public sealed class LooksPanel : MonoBehaviour
    {
        [SerializeField] private CatLooksAsset _cats;
        [SerializeField] private TableArtAsset _art;
        [SerializeField] private Button _back;
        [SerializeField] private SaveNotice _notice;

        [Header("Preview")]
        [SerializeField] private Image _cloth;
        [SerializeField] private Image _cat;
        [SerializeField] private Image _chalk;
        [SerializeField] private Image[] _prints;

        [Header("In the order of the choices")]
        [SerializeField] private LooksRow _furs;
        [SerializeField] private LooksRow _chalks;
        [SerializeField] private LooksRow _cloths;

        private LooksChoice _choice;
        private NightBook _night;
        private OneShotBook _oneShots;

        /// <summary>돌아가기를 눌렀다.</summary>
        public event Action Left;

        private void OnEnable()
        {
            _back.onClick.AddListener(OnBackClicked);
            _furs.Pressed += OnFurPressed;
            _chalks.Pressed += OnChalkPressed;
            _cloths.Pressed += OnClothPressed;
        }

        private void OnDisable()
        {
            _back.onClick.RemoveListener(OnBackClicked);
            _furs.Pressed -= OnFurPressed;
            _chalks.Pressed -= OnChalkPressed;
            _cloths.Pressed -= OnClothPressed;
        }

        public void Open()
        {
            _choice = Services.Get<LooksChoice>();
            _night = Services.Get<NightBook>();
            _oneShots = Services.Get<OneShotBook>();
            gameObject.SetActive(true);
            Refresh();
            _notice.Refresh();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void OnBackClicked() => Left?.Invoke();

        private void OnFurPressed(int index) => Pick(() => _choice.Fur = (FurChoice)index);

        private void OnChalkPressed(int index)
        {
            var chalk = (ChalkChoice)index;
            if (EarnedLooks.Has(chalk, _night)) Pick(() => _choice.Chalk = chalk);
            else _chalks.Say(string.Format(GameText.Find(GameText.LooksByHour), EarnedLooks.HourOf(chalk)));
        }

        private void OnClothPressed(int index)
        {
            var cloth = (ClothChoice)index;
            if (EarnedLooks.Has(cloth, _night, _oneShots)) Pick(() => _choice.Cloth = cloth);
            else if (cloth == ClothChoice.Navy) _cloths.Say(GameText.Find(GameText.LooksByEnding));
            else _cloths.Say(string.Format(GameText.Find(GameText.LooksByShots), EarnedLooks.SolvedFor(cloth), _oneShots.SolvedCount));
        }

        private void Pick(Action change)
        {
            change();
            Services.Get<SaveSystem>().Save();
            _notice.Refresh();
            Refresh();
        }

        private void Refresh()
        {
            WornLooks worn = WornLooks.Of(_choice, _night, _oneShots);
            for (int i = 0; i < _furs.Count; i++) _furs.Show(i, i == (int)worn.Fur, false);
            for (int i = 0; i < _chalks.Count; i++) _chalks.Show(i, i == (int)worn.Chalk, !EarnedLooks.Has((ChalkChoice)i, _night));
            for (int i = 0; i < _cloths.Count; i++) _cloths.Show(i, i == (int)worn.Cloth, !EarnedLooks.Has((ClothChoice)i, _night, _oneShots));
            _furs.Say(GameText.Find(GameText.NameOf(worn.Fur)));
            _chalks.Say(GameText.Find(GameText.NameOf(worn.Chalk)));
            _cloths.Say(GameText.Find(GameText.NameOf(worn.Cloth)));

            CatLooksAsset.Look mine = _cats.Mine(worn.Fur);
            _cat.sprite = mine.Poses.GetSprite(CatPose.Stand);
            _cloth.color = PoolPalette.ClothOf(worn.Cloth);
            _chalk.sprite = _art.Chalk(worn.Chalk);
            Color powder = PoolPalette.ChalkOf(worn.Chalk);
            powder.a = PrintView.Loud;
            foreach (Image print in _prints) print.color = powder;
        }
    }
}
