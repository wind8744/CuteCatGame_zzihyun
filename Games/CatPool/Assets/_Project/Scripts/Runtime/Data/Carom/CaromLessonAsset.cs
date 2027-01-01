using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>첫 안내의 배치 하나 (M2 §5.8). 에셋 `SO_CaromLesson_<이름>`. 원본은 `Editor/Data/Carom/Lessons` 의 글이다.</summary>
    [CreateAssetMenu(menuName = "CatPool/CaromLesson", fileName = "SO_CaromLesson_New")]
    public sealed class CaromLessonAsset : ScriptableObject
    {
        [SerializeField, TextArea(8, 20)] private string _text;

        /// <summary>글을 읽어 만든다. 할당하므로 판을 열 때 한 번만 부른다.</summary>
        public CaromLesson ToLesson()
        {
            return CaromLessonText.Parse(_text);
        }
    }
}
