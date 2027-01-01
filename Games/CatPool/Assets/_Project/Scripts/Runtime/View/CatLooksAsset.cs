using System;
using UnityEngine;
using CatGames.CatPool.Progress;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 고양이마다의 모습: 공통 자세 그림과 그 윗몸의 자리, 털 색의 앞발과 꼬리, 뒤집기와 덧색 (창에 비친 나). 에셋 `SO_CatLooks_Main`. 빌더가 채운다.
    /// </summary>
    public sealed class CatLooksAsset : ScriptableObject
    {
        /// <summary>나와 창에 비친 나의 이름. 치즈 말고는 뒤에 털의 이름이 붙는다.</summary>
        public const string Me = "Me";
        public const string Reflection = "Reflection";

        // 창에 비친 나는 나와 똑같이 생겼다. 둘이서 칠 때 그 시각에는 모찌가 대신 앉는다.
        private const string InPlaceOfReflection = "Mochi";

        [SerializeField] private Look[] _looks;

        /// <summary>그 털의 나.</summary>
        public Look Mine(FurChoice fur) => Find(NameOf(Me, fur));

        /// <summary>상대의 모습. 창에 비친 나는 내 털을 따라온다.</summary>
        public Look Find(string cat, FurChoice mine) => Find(cat == Reflection ? NameOf(cat, mine) : cat);

        /// <summary>그 상대의 판을 둘이서 칠 때 파란 세모로 앉는 고양이.</summary>
        public static string SecondOf(string rival) => rival == Reflection ? InPlaceOfReflection : rival;

        public static string NameOf(string cat, FurChoice fur) => fur == FurChoice.Cheese ? cat : cat + fur;

        /// <summary>이름으로 찾는다. 없으면 예외다.</summary>
        public Look Find(string cat)
        {
            foreach (Look look in _looks)
            {
                if (look.Cat == cat) return look;
            }

            throw new ArgumentException("모습이 없는 고양이다: " + cat, nameof(cat));
        }

        [Serializable]
        public sealed class Look
        {
            [SerializeField] private string _cat;
            [SerializeField] private CatPoseSet _poses;
            [SerializeField] private CatRunBackSet _runBack;
            [SerializeField] private CatActionSet _actions;
            [SerializeField] private Sprite _leg;
            [SerializeField] private Sprite _palm;
            [SerializeField] private Sprite _tail;
            [Tooltip("The leg with an open root, and the one that pushes the cue ball.")]
            [SerializeField] private Sprite _reach;
            [SerializeField] private Sprite _push;
            [Tooltip("The upper body, calm and glad: round and closed at the bottom. One pixel is 1, and the pivot is the cut line.")]
            [SerializeField] private Sprite _bust;
            [SerializeField] private Sprite _gladBust;
            [SerializeField] private Color _tint = Color.white;
            [SerializeField] private bool _isFlipped;
            [SerializeField] private CatHead _calm;
            [SerializeField] private CatHead _glad;
            [Tooltip("The head of the standing picture down to the chin: it hides the root of the pushing leg.")]
            [SerializeField] private CatHead _chin;
            [Tooltip("Picture pixels: the middle of the stretched paw in ShoveBack and ShoveSide, the right shoulder in Stand.")]
            [SerializeField] private Vector2 _backPaw;
            [SerializeField] private Vector2 _sidePaw;
            [SerializeField] private Vector2 _shoulder;
            [Tooltip("Table widths per picture pixel: sitting in a pocket.")]
            [SerializeField] private float _seatScale;
            [Tooltip("...and running on the cloth. The heads come out the same size.")]
            [SerializeField] private float _runScale;

            public string Cat => _cat;
            public CatPoseSet Poses => _poses;
            public CatRunBackSet RunBack => _runBack;
            public CatActionSet Actions => _actions;

            /// <summary>오른쪽으로 뻗은 앞다리. 발끝이 오른쪽 끝이고 가운데의 팔만 늘인다.</summary>
            public Sprite Leg => _leg;

            /// <summary>젤리가 보이는 발바닥. 지름이 1 이다.</summary>
            public Sprite Palm => _palm;

            /// <summary>꼬리. 피벗이 뿌리고 아래로 뻗어 끝이 왼쪽으로 말린다. 뒤집어 세워 쓴다.</summary>
            public Sprite Tail => _tail;

            /// <summary>뿌리가 열린 앞다리. 뿌리는 늘 고개 밑에 있다.</summary>
            public Sprite Reach => _reach;

            /// <summary>흰 공을 미는 앞다리. 뿌리가 몸의 털에 이어진다.</summary>
            public Sprite Push => _push;

            /// <summary>구멍 속과 칠판의 윗몸, 그리고 기뻐하는 얼굴. 피벗은 잘린 줄의 한가운데고 한 픽셀이 1 이다. 아래가 둥글게 닫혀 있다.</summary>
            public Sprite Bust => _bust;
            public Sprite GladBust => _gladBust;
            public Color Tint => _tint;
            public bool IsFlipped => _isFlipped;

            /// <summary>앉아 있을 때와 기뻐할 때의 윗몸.</summary>
            public CatHead Calm => _calm;
            public CatHead Glad => _glad;

            /// <summary>턱까지의 고개. 앞으로 뻗은 앞다리의 뿌리를 덮는다.</summary>
            public CatHead Chin => _chin;

            /// <summary>자세 그림 속 뻗은 앞발의 한가운데와, 선 그림의 오른쪽 어깨 (픽셀).</summary>
            public Vector2 BackPaw => _backPaw;
            public Vector2 SidePaw => _sidePaw;
            public Vector2 Shoulder => _shoulder;

            /// <summary>그림의 한 픽셀이 당구대의 얼마인가.</summary>
            public float SeatScale => _seatScale;
            public float RunScale => _runScale;
        }
    }
}
