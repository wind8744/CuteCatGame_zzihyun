using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Cats;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>벽시계 밑의 카드: 그 시각에 누가 있고, 버릇이 무엇이고, 앞발이 나보다 긴지, 몇 칸을 채우면 이기는지. 판을 열기 전에 다 보인다.</summary>
    public sealed class ClockCard : MonoBehaviour
    {
        // 앞발의 길이를 견주는 막대: 당구대 폭의 1 이 몇 pt 인가
        private const float LegPoints = 330f;

        [SerializeField] private CatLooksAsset _looks;
        [SerializeField] private PoolTuningAsset _tuning;
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _clock;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private TMP_Text _closed;
        [SerializeField] private Image _myLeg;
        [SerializeField] private Image _theirLeg;
        [SerializeField] private TMP_Text _reach;
        [SerializeField] private Image[] _slots;

        /// <summary>그 판을 말한다.</summary>
        public void Show(RivalAsset asset, bool isHard)
        {
            SayClosed(null);
            Rival rival = asset.ToRival();
            PoolTuning tuning = _tuning.ToTuning();
            FurChoice fur = WornLooks.Now().Fur;
            CatLooksAsset.Look mine = _looks.Mine(fur);
            CatLooksAsset.Look look = _looks.Find(rival.Cat, fur);
            _portrait.sprite = look.Poses.GetSprite(CatPose.Stand);
            _portrait.color = look.Tint;
            _portrait.rectTransform.localScale = new Vector3(look.IsFlipped ? -1f : 1f, 1f, 1f);
            _name.text = GameText.Find(GameText.CatOf(rival.Cat));
            _clock.text = asset.Hour + ":00";
            _line.text = GameText.Find(isHard ? GameText.ClockHardLine : asset.LineKey);
            _theirLeg.sprite = look.Leg;
            _theirLeg.color = look.Tint;
            _myLeg.sprite = mine.Leg;
            _myLeg.color = mine.Tint;
            Stretch(_myLeg.rectTransform, tuning.PawReach);
            Stretch(_theirLeg.rectTransform, rival.Reach);
            _reach.text = GameText.Find(rival.Reach < tuning.PawReach ? GameText.ClockShorter : rival.Reach > tuning.PawReach ? GameText.ClockLonger : GameText.ClockSame);
            int target = asset.ToSetup(tuning, rival).Rack.Target;
            for (int i = 0; i < _slots.Length; i++) _slots[i].gameObject.SetActive(i < target);
        }

        /// <summary>버릇의 줄 대신 아직 안 열린 시각의 까닭을 말한다. null 이면 버릇의 줄로 돌아간다.</summary>
        public void SayClosed(string why)
        {
            _closed.gameObject.SetActive(why != null);
            _line.gameObject.SetActive(why == null);
            if (why != null) _closed.text = why;
        }

        private static void Stretch(RectTransform leg, double reach)
        {
            leg.sizeDelta = new Vector2((float)reach * LegPoints, leg.sizeDelta.y);
        }
    }
}
