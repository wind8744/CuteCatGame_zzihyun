using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>시제품이 그리는 도형의 묶음. 에셋 `SO_PoolShapes_Main`. 빌더가 채운다. 흰 그림이라 색을 입혀 쓴다. 지름이나 변이 1 이다.</summary>
    public sealed class PoolShapesAsset : ScriptableObject
    {
        [SerializeField] private Material _material;
        [SerializeField] private Sprite _square;
        [SerializeField] private Sprite _disc;
        [SerializeField] private Sprite _ring;
        [SerializeField] private Sprite _glow;
        [SerializeField] private Sprite _ball;
        [SerializeField] private Sprite _markDisc;
        [SerializeField] private Sprite _markTriangle;
        [SerializeField] private Sprite _chevron;
        [SerializeField] private Sprite _paw;
        [SerializeField] private Sprite _arm;
        [SerializeField] private Sprite _pawPrint;
        [SerializeField] private Sprite _star;
        [SerializeField] private Sprite _panel;
        [SerializeField] private Sprite _plate;
        [SerializeField] private Sprite _ringInk;
        [SerializeField] private Sprite _dashRing;
        [SerializeField] private Sprite _aimRing;
        [SerializeField] private Sprite _rays;
        [SerializeField] private Sprite _cross;
        [SerializeField] private Sprite _foreleg;

        public Material Material => _material;
        public Sprite Square => _square;
        public Sprite Disc => _disc;
        public Sprite Ring => _ring;
        public Sprite Glow => _glow;

        /// <summary>먹선과 빛이 있는 공.</summary>
        public Sprite Ball => _ball;

        /// <summary>먹선이 있는 편의 표시: 내 것은 둥근 점, 상대는 위를 보는 세모.</summary>
        public Sprite MarkOf(int side) => side == 0 ? _markDisc : _markTriangle;

        /// <summary>오른쪽을 보는 꺾쇠.</summary>
        public Sprite Chevron => _chevron;

        /// <summary>오른쪽으로 뻗은 앞발의 끝과, 늘이는 팔.</summary>
        public Sprite Paw => _paw;
        public Sprite Arm => _arm;
        public Sprite PawPrint => _pawPrint;
        public Sprite Star => _star;

        /// <summary>늘이는 둥근 네모. 앞의 것은 먹선이 있고 뒤의 것은 없다.</summary>
        public Sprite Panel => _panel;
        public Sprite Plate => _plate;

        /// <summary>먹선이 있는 고리: 앞발이 떨어뜨릴 공.</summary>
        public Sprite RingInk => _ringInk;

        /// <summary>끊긴 고리: 아직 거기 없는 것 (앉아 볼 자리, 떠난 자리, 공이 설 자리).</summary>
        public Sprite DashRing => _dashRing;

        /// <summary>네 토막의 고리: 상대가 노리는 공과 구멍.</summary>
        public Sprite AimRing => _aimRing;

        /// <summary>빛살: 방금 열린 구멍.</summary>
        public Sprite Rays => _rays;

        /// <summary>가위표: 흰 공을 잃는다.</summary>
        public Sprite Cross => _cross;

        /// <summary>오른쪽으로 뻗은 앞다리. 발끝이 오른쪽 끝이다.</summary>
        public Sprite Foreleg => _foreleg;
    }
}
