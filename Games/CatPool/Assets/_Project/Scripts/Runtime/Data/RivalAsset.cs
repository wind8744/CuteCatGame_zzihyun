using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>
    /// 하룻밤의 상대 하나와 그 판의 당구대, 그림 (허브 §8). 에셋 `SO_Rival_<번호>_<시각>`. 원본은 `Editor/Data/Rivals` 의 글이고,
    /// 글이 이름으로 가리키는 당구대와 그림, 이름의 번호로 정해지는 시각과 창밖, 칠판 줄의 키는 빌더가 이어 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "CatPool/Rival", fileName = "SO_Rival_New")]
    public sealed class RivalAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;
        [SerializeField] private PoolTableAsset _table;
        [SerializeField] private RackAsset _rack;
        [SerializeField] private NightSky _sky;
        [SerializeField] private int _hour;
        [SerializeField] private string _lineKey;

        /// <summary>그 시각의 창밖.</summary>
        public NightSky Sky => _sky;

        /// <summary>벽시계의 시각 (NightHours).</summary>
        public int Hour => _hour;

        /// <summary>칠판 한 줄의 키 (GameText 표).</summary>
        public string LineKey => _lineKey;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public Rival ToRival()
        {
            return RivalText.Parse(_text);
        }

        /// <summary>사람이 0번, 이 상대가 1번 편인 판의 약속.</summary>
        public MatchSetup ToSetup(PoolTuning tuning, Rival rival)
        {
            return new MatchSetup(tuning, _table.ToTable(), _rack.ToRack(), tuning.PawReach, rival.Reach);
        }

        /// <summary>같은 당구대와 공으로 사람 둘이 치는 판의 약속. 앞발은 둘 다 사람의 것이다.</summary>
        public MatchSetup ToDuoSetup(PoolTuning tuning)
        {
            return new MatchSetup(tuning, _table.ToTable(), _rack.ToRack(), tuning.PawReach, tuning.PawReach);
        }
    }
}
