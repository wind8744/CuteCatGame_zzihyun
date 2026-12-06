using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>축제의 설정. 날, 시간, 주사위의 씨앗, 표, 계절마다의 축제, 그림. 런타임에 고치지 않는다.</summary>
    [CreateAssetMenu(fileName = "SO_FestivalSettings_New", menuName = "CatGames/CatVillage/Festival Settings")]
    public sealed class FestivalSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int _dayOfSeason = 20;
        [SerializeField, Min(0)] private int _openMinute = 600;
        [SerializeField, Min(1)] private int _closeMinute = 1200;
        [SerializeField] private int _seed = 4471;
        [SerializeField, Min(1)] private int _maxTickets = 99;
        [Tooltip("Tickets by rank: 1st, 2nd, 3rd, 4th.")]
        [SerializeField] private int[] _rankTickets = { 12, 9, 7, 5 };
        [Tooltip("Rival names in resident order.")]
        [SerializeField] private string[] _rivalNames = new string[0];
        [Tooltip("One festival per Season (Spring, Summer, Autumn, Winter).")]
        [SerializeField] private FestivalDefinition[] _festivals = new FestivalDefinition[0];
        [SerializeField] private Sprite _ticketIcon;
        [SerializeField] private TileBase _closedTile;
        [SerializeField] private TileBase _openTile;

        /// <summary>축제가 열리는 계절 안의 날 (1 부터).</summary>
        public int DayOfSeason => _dayOfSeason;

        /// <summary>부스가 여는 분 (하루의 0시부터).</summary>
        public int OpenMinute => _openMinute;

        /// <summary>부스가 닫는 분. 이 분부터는 끝난 것이다.</summary>
        public int CloseMinute => _closeMinute;

        /// <summary>경쟁자의 점수를 내는 주사위의 씨앗.</summary>
        public int Seed => _seed;

        /// <summary>표의 상한.</summary>
        public int MaxTickets => _maxTickets;

        /// <summary>경쟁자의 수.</summary>
        public int RivalCount => _rivalNames.Length;

        /// <summary>축제의 줄의 수.</summary>
        public int FestivalCount => _festivals.Length;

        /// <summary>표의 그림.</summary>
        public Sprite TicketIcon => _ticketIcon;

        /// <summary>닫힌 부스의 타일 (지역 프리팹에 놓인 것).</summary>
        public TileBase ClosedTile => _closedTile;

        /// <summary>열린 부스의 타일.</summary>
        public TileBase OpenTile => _openTile;

        /// <summary>rival 번째 경쟁자의 이름. 범위 밖이면 null.</summary>
        public string GetRivalName(int rival)
        {
            return rival < 0 || rival >= _rivalNames.Length ? null : _rivalNames[rival];
        }

        /// <summary>그 등수(1 부터)가 받는 표. 범위 밖이면 0.</summary>
        public int GetRankTickets(int rank)
        {
            return rank < 1 || rank > _rankTickets.Length ? 0 : _rankTickets[rank - 1];
        }

        /// <summary>그 계절의 축제. 줄이 없으면 null.</summary>
        public FestivalDefinition GetFestival(Season season)
        {
            int index = (int)season;
            return index < 0 || index >= _festivals.Length ? null : _festivals[index];
        }
    }
}
