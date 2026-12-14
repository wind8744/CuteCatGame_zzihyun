using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 대상의 보이는 그림: 월드의 범위와 화면에서의 앞뒤(정렬 층, 정렬 순서, 발의 y). 그림이 없는 대상은 범위가 비고 가장 뒤다 (Flat).
    /// 대상 표시(Region.TargetArea)가 범위를 쓴다. 값만 갖는 구조체라 만들어도 할당이 없다.
    /// </summary>
    public readonly struct TapPicture
    {
        // 그림이 없는 대상(땅에 붙은 것, 임시 그림의 한 칸 시설)의 정렬 값. 서 있는 그림 무엇보다도 뒤다.
        private const int FlatSorting = int.MinValue;

        /// <summary>그림이 덮는 월드 범위 (축에 맞춘 사각형). 그림이 없으면 비어 있다.</summary>
        public readonly Rect Area;

        /// <summary>정렬 층의 순서 값 (SortingLayer.GetLayerValueFromID). 클수록 앞이다.</summary>
        public readonly int LayerValue;

        /// <summary>정렬 순서. 같은 층에서 클수록 앞이다.</summary>
        public readonly int Order;

        /// <summary>앞뒤를 가리는 발의 y. 같은 층·순서에서 작을수록 앞이다 (2D 렌더러의 정렬 축이 y 다).</summary>
        public readonly float SortY;

        public TapPicture(Rect area, int layerValue, int order, float sortY)
        {
            Area = area;
            LayerValue = layerValue;
            Order = order;
            SortY = sortY;
        }

        /// <summary>그림이 없는 대상. 어떤 점도 덮지 않고, 서 있는 그림 무엇보다도 뒤다. 발의 y 로만 같은 것끼리 가린다.</summary>
        public static TapPicture Flat(float sortY)
        {
            return new TapPicture(Rect.zero, FlatSorting, FlatSorting, sortY);
        }

        /// <summary>그 점이 그림의 범위 안이면 true (아래·왼쪽 변은 들고 위·오른쪽 변은 들지 않는다).</summary>
        public bool Covers(Vector2 point)
        {
            return Area.width > 0f && Area.height > 0f && Area.Contains(point);
        }
    }
}
