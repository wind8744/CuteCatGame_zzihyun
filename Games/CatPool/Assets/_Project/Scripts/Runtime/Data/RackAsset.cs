using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>여는 그림 하나 (허브 §7). 에셋 `SO_Rack_<이름>`. 원본은 `Editor/Data/Racks` 의 글이다.</summary>
    [CreateAssetMenu(menuName = "CatPool/Rack", fileName = "SO_Rack_New")]
    public sealed class RackAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public Rack ToRack()
        {
            return RackText.Parse(_text);
        }
    }
}
