using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 맵 하나의 그림과 장식 (허브 §9). 벽과 틈의 자리는 코스 데이터가 정하고, 여기에는 무엇으로 그릴지만 있다.
    /// 에셋 `SO_Map_<맵>` 은 빌더가 만든다.
    /// </summary>
    public sealed class MapAsset : ScriptableObject
    {
        // 바닥. 아래에서 위로 차례로 적고 구간의 경계에는 이음매를 깐다.
        [SerializeField] private GroundBand[] _ground = Array.Empty<GroundBand>();
        [SerializeField] private Sprite _groundSeam;

        // 담 밖 풍경: 왼쪽 기준 그림이고 아래에서 위로 되풀이한다. 오른쪽은 뒤집는다.
        [SerializeField] private Sprite[] _sides = Array.Empty<Sprite>();
        [SerializeField] private Color _outsideColor = Color.gray;

        // 길목
        [SerializeField] private Sprite _wall;
        [SerializeField] private Sprite[] _boxStages = Array.Empty<Sprite>();
        [SerializeField] private Sprite _startLine;
        [SerializeField] private Sprite _finishLine;

        [SerializeField] private MapPlacement[] _placements = Array.Empty<MapPlacement>();

        public int GroundCount => _ground.Length;
        public Sprite GroundSeam => _groundSeam;
        public int SideCount => _sides.Length;

        /// <summary>그림이 닿지 않는 곳의 색 (카메라의 배경).</summary>
        public Color OutsideColor => _outsideColor;
        public Sprite Wall => _wall;
        public int BoxStageCount => _boxStages.Length;
        public Sprite StartLine => _startLine;
        public Sprite FinishLine => _finishLine;
        public int PlacementCount => _placements.Length;

        public GroundBand GetGround(int index)
        {
            return _ground[index];
        }

        public Sprite GetSide(int index)
        {
            return _sides[index % _sides.Length];
        }

        /// <summary>상자 더미의 단계: 0 멀쩡, 1 기욺, 마지막은 무너져 바닥에 깔린 것.</summary>
        public Sprite GetBoxStage(int stage)
        {
            return _boxStages[stage];
        }

        public MapPlacement GetPlacement(int index)
        {
            return _placements[index];
        }
    }
}
