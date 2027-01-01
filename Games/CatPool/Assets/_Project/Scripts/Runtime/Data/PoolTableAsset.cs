using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>당구대 하나: 크기, 시작 점, 구멍, 자는 고양이 (허브 §6.1, §7). 에셋 `SO_PoolTable_<이름>`. 원본은 `Editor/Data/Tables` 의 글이다.</summary>
    [CreateAssetMenu(menuName = "CatPool/PoolTable", fileName = "SO_PoolTable_New")]
    public sealed class PoolTableAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public PoolTable ToTable()
        {
            return PoolTableText.Parse(_text);
        }
    }
}
