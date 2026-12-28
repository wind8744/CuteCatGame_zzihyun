using System;
using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 오른쪽 아래 조작 뭉치(동작 · 든 것 · 지도)가 차지한 화면의 사각형이 바뀌었다 (M10d S6a). 뷰포트 비율(0..1, 왼쪽 아래가 원점)이다.
    /// 화면 크기·Safe Area 가 바뀔 때만 낸다. 카메라는 이것으로 고양이가 뭉치 밑에 가리지 않게 한다 (UI 를 직접 알지 않는다).
    /// HUD 가 맞춘 Safe Area 도 같은 비율로 함께 싣는다 (M10g): 카메라가 화면보다 작은 방을 뭉치의 반대쪽으로 붙일 때 방이 노치 밑으로 나가지 않게 한다.
    /// 버튼마다의 보이는 그림의 사각형도 싣는다 (M10g 고침): 지도 버튼 곁에 선 고양이를 가장 높은 동작 버튼만큼 올리지 않는다. 할당 없이 싣도록 MaxPieces 개까지 값으로 든다.
    /// </summary>
    public readonly struct HudCornerChanged
    {
        /// <summary>실을 수 있는 조각의 수.</summary>
        public const int MaxPieces = 4;

        private readonly Rect _first;
        private readonly Rect _second;
        private readonly Rect _third;
        private readonly Rect _fourth;

        /// <summary>조각을 따로 알리지 않는다: 뭉치 전체가 조각 하나다.</summary>
        public HudCornerChanged(Rect viewport, Rect safeArea)
            : this(viewport, safeArea, 1, viewport, default, default, default)
        {
        }

        /// <summary>뭉치의 사각형, Safe Area, 조각의 수 (MaxPieces 까지) 와 그 사각형들. 쓰지 않는 조각은 default 로 둔다. 수가 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public HudCornerChanged(Rect viewport, Rect safeArea, int pieceCount, Rect first, Rect second, Rect third, Rect fourth)
        {
            if (pieceCount < 0 || pieceCount > MaxPieces)
            {
                throw new ArgumentOutOfRangeException(nameof(pieceCount));
            }

            Viewport = viewport;
            SafeArea = safeArea;
            PieceCount = pieceCount;
            _first = first;
            _second = second;
            _third = third;
            _fourth = fourth;
        }

        /// <summary>뭉치가 차지한 사각형 (뷰포트 비율). 조각들을 감싼다.</summary>
        public Rect Viewport { get; }

        /// <summary>HUD 가 맞춘 Safe Area (뷰포트 비율). 여백이 없으면 화면 전체 (0, 0, 1, 1) 다.</summary>
        public Rect SafeArea { get; }

        /// <summary>조각 (버튼) 의 수.</summary>
        public int PieceCount { get; }

        /// <summary>index 번째 조각의 보이는 그림이 차지한 사각형 (뷰포트 비율). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Rect GetPiece(int index)
        {
            if (index < 0 || index >= PieceCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            switch (index)
            {
                case 0:
                    return _first;
                case 1:
                    return _second;
                case 2:
                    return _third;
                default:
                    return _fourth;
            }
        }
    }
}
