using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>표시로 쓰는 도형의 묶음. 에셋 `SO_PoolShapes_Main`. 빌더가 채운다. 흰 그림이라 색을 입혀 쓴다. 지름이나 변이 1 이다.</summary>
    public sealed class PoolShapesAsset : ScriptableObject
    {
        [SerializeField] private Material _material;
        [SerializeField] private Sprite _square;
        [SerializeField] private Sprite _disc;
        [SerializeField] private Sprite _ring;
        [SerializeField] private Sprite _glow;
        [SerializeField] private Sprite _markDisc;
        [SerializeField] private Sprite _markTriangle;
        [SerializeField] private Sprite _chevron;
        [SerializeField] private Sprite _arm;
        [SerializeField] private Sprite _pawPrint;
        [SerializeField] private Sprite _star;
        [SerializeField] private Sprite _plate;
        [SerializeField] private Sprite _ringInk;
        [SerializeField] private Sprite _ghostRing;
        [SerializeField] private Sprite _dashRing;
        [SerializeField] private Sprite _aimRing;
        [SerializeField] private Sprite _rays;
        [SerializeField] private Sprite _cross;
        [SerializeField] private Sprite _chalkRing;
        [SerializeField] private Sprite _dust;
        [SerializeField] private Sprite _seatRim;
        [SerializeField] private Sprite _seatFront;
        [SerializeField] private Sprite _seatWindow;

        public Material Material => _material;
        public Sprite Square => _square;
        public Sprite Disc => _disc;
        public Sprite Ring => _ring;
        public Sprite Glow => _glow;

        /// <summary>먹선이 있는 편의 표시: 내 것은 둥근 점, 상대는 위를 보는 세모.</summary>
        public Sprite MarkOf(int side) => side == 0 ? _markDisc : _markTriangle;

        /// <summary>오른쪽을 보는 꺾쇠.</summary>
        public Sprite Chevron => _chevron;

        /// <summary>늘이는 둥근 막대.</summary>
        public Sprite Arm => _arm;
        public Sprite PawPrint => _pawPrint;
        public Sprite Star => _star;

        /// <summary>늘이는 둥근 네모. 먹선이 없다.</summary>
        public Sprite Plate => _plate;

        /// <summary>먹선이 있는 고리: 앞발이 떨어뜨릴 공.</summary>
        public Sprite RingInk => _ringInk;

        /// <summary>안팎에 먹선이 있는 가는 고리: 흰 공이 가서 닿을 자리. 흰 공 위에서도 보인다.</summary>
        public Sprite GhostRing => _ghostRing;

        /// <summary>끊긴 고리: 아직 거기 없는 것 (앉아 볼 자리, 떠난 자리, 공이 설 자리).</summary>
        public Sprite DashRing => _dashRing;

        /// <summary>네 토막의 고리: 상대가 노리는 공과 구멍.</summary>
        public Sprite AimRing => _aimRing;

        /// <summary>빛살: 방금 열린 구멍.</summary>
        public Sprite Rays => _rays;

        /// <summary>가위표: 흰 공을 잃는다.</summary>
        public Sprite Cross => _cross;

        /// <summary>분필로 그은 고리: 공을 삼킨 구멍.</summary>
        public Sprite ChalkRing => _chalkRing;

        /// <summary>초크 가루 한 뭉치.</summary>
        public Sprite Dust => _dust;

        /// <summary>앉은 구멍의 테. 편의 색을 입힌다. 앞쪽 절반은 고양이의 목 앞에 한 번 더 선다.</summary>
        public Sprite SeatRim => _seatRim;
        public Sprite SeatFront => _seatFront;

        /// <summary>앉은 고양이가 보이는 데: 구멍의 앞 테 밑으로는 안 보인다.</summary>
        public Sprite SeatWindow => _seatWindow;
    }
}
