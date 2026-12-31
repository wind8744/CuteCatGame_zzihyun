using UnityEngine;
using CatGames.CatPool.Bots;

namespace CatGames.CatPool.Data
{
    /// <summary>손의 오차 한 벌 (허브 §6.5). 에셋 `SO_Hand_<이름>`. 원본은 `Editor/Data/Hands` 의 글이다.</summary>
    [CreateAssetMenu(menuName = "CatPool/Hand", fileName = "SO_Hand_New")]
    public sealed class HandAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public Hand ToHand()
        {
            return HandText.Parse(_text);
        }
    }
}
