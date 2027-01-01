using UnityEngine;
using CatGames.CatPool.Bots;

namespace CatGames.CatPool.Data
{
    /// <summary>옆 당구대의 상대 하나 (M2 §4). 에셋 `SO_CaromRival_<이름>`. 원본은 `Editor/Data/Carom/Rivals` 의 글이다.</summary>
    [CreateAssetMenu(menuName = "CatPool/CaromRival", fileName = "SO_CaromRival_New")]
    public sealed class CaromRivalAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public CaromRival ToRival()
        {
            return CaromRivalText.Parse(_text);
        }
    }
}
