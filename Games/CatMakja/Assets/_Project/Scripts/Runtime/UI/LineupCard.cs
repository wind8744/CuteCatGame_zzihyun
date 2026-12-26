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
    /// 방에서 하는 시리즈 (M2 S7b) 에는 승수의 자리에 몇째 판인지와 승수가 서고, 같은 편에 사람이 또 있으면 이 판에 누가 달리는지를 한 줄로 알린다.
    /// 카드가 꺼져 있는 동안에도 들어야 하므로 캔버스에 붙는다. 카드를 켜고 끄는 것은 MatchCards 다.
    /// </summary>
    public sealed class LineupCard : MonoBehaviour
    {
        [SerializeField] private LineupFace[] _faces = Array.Empty<LineupFace>();
        [SerializeField] private ItemPicker _items;

        // 머리글: 대회면 판의 이름, 아니면 "오늘의 대진", 오늘의 골목이면 그 이름
        [SerializeField] private LocalizeStringEvent _plainTitle;
        [SerializeField] private string _freeTitleKey;
        [SerializeField] private string _dailyTitleKey;
        [SerializeField] private LocalizeStringEvent _roundTitle;
        [SerializeField] private string _roundKeyPrefix;
        [SerializeField] private GameObject _gentleMark;

        // 결승의 승수와 그 판
        [SerializeField] private GameObject _seriesPlate;
        [SerializeField] private LocalizeStringEvent _series;
        [SerializeField] private string _seriesKey;
        [SerializeField] private string _roomSeriesKey;
        [SerializeField] private GameObject _runFirst;
        [SerializeField] private GameObject _blockFirst;

        // 같은 편에 사람이 또 있을 때 먼저 달리는지의 자리에 서는 한 줄: 이 판에 내가 달리는가 짝꿍이 달리는가, 그리고 먼저 달리는가.
        // 글의 차례: 내가 달리고 먼저, 내가 달리고 나중, 짝꿍이 달리고 먼저, 짝꿍이 달리고 나중.
        [SerializeField] private LocalizeStringEvent _turns;
        [SerializeField] private string[] _turnKeys = Array.Empty<string>();

        // 변형 규칙의 이름과 한 줄 풀이. 카드의 위 가장자리에 걸린다 (변형 규칙이 있는 판에는 승수가 없다).
        [SerializeField] private GameObject _mutatorPlate;
        [SerializeField] private LocalizeStringEvent _mutatorName;
        [SerializeField] private LocalizeStringEvent _mutatorNote;
        [SerializeField] private string _mutatorKeyPrefix;
        [SerializeField] private string _mutatorNoteKeyPrefix;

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
            _plainTitle.gameObject.SetActive(!isCup);
            if (!isCup) _plainTitle.SetEntry(lineup.Mode == MatchMode.Daily ? _dailyTitleKey : _freeTitleKey);
            _roundTitle.gameObject.SetActive(isCup);
            _gentleMark.SetActive(isCup && lineup.IsGentle);
            if (isCup) _roundTitle.SetEntry(_roundKeyPrefix + lineup.Round.RoundName);

            bool isSeries = isCup && lineup.Round.Games > 1;
            bool isRoomSeries = lineup.RoomGames > 1;
            _seriesPlate.SetActive(isSeries || isRoomSeries);
            if (isSeries) SeriesText.Write(_series, _seriesKey, lineup.OurWins, lineup.TheirWins);
            else if (isRoomSeries) SeriesText.Write(_series, _roomSeriesKey, lineup.OurWins, lineup.TheirWins, lineup.Game + 1);

            bool hasTurns = lineup.RoomGames > 0 && lineup.PartnerLook != null;
            _turns.gameObject.SetActive(hasTurns);
            if (hasTurns) LineText.Write(_turns, _turnKeys[(lineup.PlayerRests ? 2 : 0) + (lineup.PlayerRunsFirst ? 0 : 1)]);
            _runFirst.SetActive(lineup.PlayerRunsFirst && !hasTurns);
            _blockFirst.SetActive(!lineup.PlayerRunsFirst && !hasTurns);

            bool hasMutator = lineup.Mutator != null;
            _mutatorPlate.SetActive(hasMutator);
            if (!hasMutator) return;
            _mutatorName.SetEntry(_mutatorKeyPrefix + lineup.Mutator.MutatorName);
            _mutatorNote.SetEntry(_mutatorNoteKeyPrefix + lineup.Mutator.MutatorName);
        }
    }
}
