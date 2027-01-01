using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>구멍 없는 당구대와 난간의 자리 (M2 §3.1). 에셋 `SO_CaromTable_Main`. 원본은 `Editor/Data/Carom/CaromTable.txt` 다.</summary>
    [CreateAssetMenu(menuName = "CatPool/CaromTable", fileName = "SO_CaromTable_Main")]
    public sealed class CaromTableAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public CaromTable ToTable()
        {
            return CaromTableText.Parse(_text);
        }
    }
}
