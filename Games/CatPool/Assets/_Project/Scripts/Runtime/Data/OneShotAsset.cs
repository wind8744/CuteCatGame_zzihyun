using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>한 수 하나 (허브 §9). 에셋 `SO_OneShot_<번호>_<이름>`. 원본은 `Editor/Data/OneShots` 의 글이고 당구대는 빌더가 이어 둔다.</summary>
    [CreateAssetMenu(menuName = "CatPool/One Shot", fileName = "SO_OneShot_New")]
    public sealed class OneShotAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;
        [SerializeField] private PoolTableAsset _table;
        [SerializeField] private int _hour;
        [SerializeField] private string _lineKey;

        /// <summary>이 문제가 수업으로 나오는 판의 시각.</summary>
        public int Hour => _hour;

        /// <summary>칠판 한 줄의 키 (GameText 표).</summary>
        public string LineKey => _lineKey;

        /// <summary>글을 읽어 만든다. 할당하므로 문제를 놓을 때 한 번만 부른다.</summary>
        public OneShot ToOneShot() => OneShotText.Parse(_text);

        public PoolTable ToTable() => _table.ToTable();
    }
}
