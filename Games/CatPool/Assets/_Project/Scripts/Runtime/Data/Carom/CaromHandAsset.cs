using UnityEngine;
using CatGames.CatPool.Bots;

namespace CatGames.CatPool.Data
{
    /// <summary>옆 당구대의 손 (M2 §3.6): 포켓볼의 손에 당점의 떨림을 더한다. 에셋 `SO_CaromHand_<이름>`. 원본은 `Editor/Data/Carom/Hands` 의 글이고 이름이 같은 손은 빌더가 이어 둔다.</summary>
    [CreateAssetMenu(menuName = "CatPool/CaromHand", fileName = "SO_CaromHand_New")]
    public sealed class CaromHandAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;
        [SerializeField] private HandAsset _hand;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public CaromHand ToHand()
        {
            return CaromHandText.Parse(_text, _hand.ToHand());
        }
    }
}
