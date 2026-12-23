using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Data
{
    /// <summary>
    /// 홀 하나 (`SO_Hole_NN_Name`). 원천은 저장소의 글(Editor/Data/Holes)이고 빌더가 옮겨 담는다: 여기서 고치지 않는다.
    /// 이름은 문구 표에 있다 (GameText.HoleName).
    /// </summary>
    public sealed class HoleAsset : ScriptableObject
    {
        [SerializeField] private int _number;
        [Tooltip("The white dots go all the way (the teaching holes).")]
        [SerializeField] private bool _showsWholePath;
        [Tooltip("Hash of the layout and the tuning that the bots solved.")]
        [SerializeField] private string _stamp;
        [Tooltip("The painted room. Empty until the course is painted: then the room is drawn with plain shapes.")]
        [SerializeField] private Sprite _picture;
        [TextArea(3, 30)]
        [SerializeField] private string _text;

        public int Number => _number;

        /// <summary>흰 점을 끝까지 보이는가 (가르치는 홀).</summary>
        public bool ShowsWholePath => _showsWholePath;

        /// <summary>검증 도장: 봇이 푼 배치와 수치의 해시 (허브 §16.2).</summary>
        public string Stamp => _stamp;

        /// <summary>구운 방의 그림. 피벗이 홀의 원점이다. 아직 그리지 않은 홀은 null 이고 도형으로 그린다.</summary>
        public Sprite Picture => _picture;

        /// <summary>배치의 글. 저장소의 파일과 같다.</summary>
        public string Text => _text;

        /// <summary>글을 배치로 읽는다. 부를 때마다 새로 만든다.</summary>
        public HoleData ToHole()
        {
            return HoleText.Parse(_text);
        }
    }
}
