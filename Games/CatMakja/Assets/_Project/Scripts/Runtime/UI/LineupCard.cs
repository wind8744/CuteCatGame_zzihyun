using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 대진 카드의 내용: 두 팀의 얼굴과 이름과 소품, 대회의 어느 판인지, 결승의 승수, 누가 먼저 달리는지, 잠긴 소품.
    /// 카드가 꺼져 있는 동안에도 들어야 하므로 캔버스에 붙는다. 카드를 켜고 끄는 것은 MatchCards 다.
    /// </summary>
    public sealed class LineupCard : MonoBehaviour
    {
        [SerializeField] private LineupFace[] _faces = Array.Empty<LineupFace>();
        [SerializeField] private ItemPicker _items;

        // 머리글: 대회면 판의 이름, 아니면 "오늘의 대진"
        [SerializeField] private GameObject _plainTitle;
        [SerializeField] private LocalizeStringEvent _roundTitle;
        [SerializeField] private string _roundKeyPrefix;
        [SerializeField] private GameObject _gentleMark;

        // 결승의 승수와 그 판
        [SerializeField] private GameObject _seriesPlate;
        [SerializeField] private LocalizeStringEvent _series;
        [SerializeField] private GameObject _runFirst;
        [SerializeField] private GameObject _blockFirst;

        // 맵과 상대를 바꾸는 딱지 (시험용 판에만)
        [SerializeField] private GameObject[] _chips = Array.Empty<GameObject>();

        private EventBus _bus;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<LineupReady>(OnLineupReady);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
        }

        private void OnLineupReady(LineupReady lineup)
        {
            if (lineup.Mode == MatchMode.Practice) return;
            foreach (LineupFace face in _faces) face.Show(lineup);
            _items.SetLocked(lineup.LockedItems);

            bool isCup = lineup.Round != null;
            _plainTitle.SetActive(!isCup);
            _roundTitle.gameObject.SetActive(isCup);
            _gentleMark.SetActive(isCup && lineup.IsGentle);
            if (isCup) _roundTitle.SetEntry(_roundKeyPrefix + lineup.Round.RoundName);

            bool isSeries = isCup && lineup.Round.Games > 1;
            _seriesPlate.SetActive(isSeries);
            if (isSeries) SeriesText.Write(_series, lineup.OurWins, lineup.TheirWins);
            _runFirst.SetActive(lineup.PlayerRunsFirst);
            _blockFirst.SetActive(!lineup.PlayerRunsFirst);
            foreach (GameObject chip in _chips) chip.SetActive(lineup.Mode == MatchMode.Free);
        }
    }
}
