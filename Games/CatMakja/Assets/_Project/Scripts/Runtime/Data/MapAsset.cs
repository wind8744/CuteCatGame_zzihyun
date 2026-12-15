using System;
using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 맵 하나의 그림과 장식 (허브 §9). 벽과 틈의 자리는 코스 데이터가 정하고, 여기에는 무엇으로 그릴지만 있다.
    /// 에셋 `SO_Map_<맵>` 은 빌더가 만든다.
    /// </summary>
    public sealed class MapAsset : ScriptableObject
    {
        [SerializeField] private MapKind _kind;

        // 바닥. 아래에서 위로 차례로 적고 구간의 경계에는 이음매를 깐다.
        [SerializeField] private GroundBand[] _ground = Array.Empty<GroundBand>();
        [SerializeField] private Sprite _groundSeam;

        // 담 밖 풍경: 왼쪽 기준 그림이고 아래에서 위로 되풀이한다. 오른쪽은 뒤집는다.
        [SerializeField] private Sprite[] _sides = Array.Empty<Sprite>();

        // 난간 없는 가장자리. 떨어질 수 있는 자리에만 이 그림이 온다 (옥상).
        [SerializeField] private Sprite _openSide;
        [SerializeField] private Color _outsideColor = Color.gray;

        // 길목의 벽. 길목마다 차례로 쓰고, 벽이 그림의 양끝보다 좁으면 막다른 벽의 그림으로 그린다.
        [SerializeField] private Sprite[] _walls = Array.Empty<Sprite>();

        // 출발선 뒤와 결승선 너머의 막다른 벽
        [SerializeField] private Sprite _endWall;

        // 벽 대신 빈 곳과 다리로 된 길목 (옥상)
        [SerializeField] private Sprite _gapVoid;
        [SerializeField] private Sprite _bridge;

        // 장치의 바닥 자국: 젖은 바닥과 그 반짝임, 순찰 청소기의 길
        [SerializeField] private Sprite _wetFloor;
        [SerializeField] private Sprite _wetShine;
        [SerializeField] private Sprite _trail;

        // 한눈을 팔게 하는 좌판 앞의 생선
        [SerializeField] private Sprite _stall;
        [SerializeField] private Sprite[] _boxStages = Array.Empty<Sprite>();
        [SerializeField] private Sprite _startLine;
        [SerializeField] private Sprite _finishLine;

        [SerializeField] private MapPlacement[] _placements = Array.Empty<MapPlacement>();

        public MapKind Kind => _kind;
        public int GroundCount => _ground.Length;
        public Sprite GroundSeam => _groundSeam;
        public int SideCount => _sides.Length;

        /// <summary>그림이 닿지 않는 곳의 색 (카메라의 배경).</summary>
        public Color OutsideColor => _outsideColor;
        public Sprite OpenSide => _openSide;
        public Sprite EndWall => _endWall;
        public Sprite GapVoid => _gapVoid;
        public Sprite Bridge => _bridge;
        public Sprite WetFloor => _wetFloor;
        public Sprite WetShine => _wetShine;
        public Sprite Trail => _trail;
        public Sprite Stall => _stall;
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

        /// <summary>그 길목의 폭 width 짜리 벽을 그릴 그림.</summary>
        public Sprite GetWall(int choke, float width)
        {
            Sprite wall = _walls[choke % _walls.Length];
            return (wall.border.x + wall.border.z) / wall.pixelsPerUnit <= width ? wall : _endWall;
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
