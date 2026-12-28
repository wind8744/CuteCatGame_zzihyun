using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 오른쪽 아래 조작 뭉치(동작 · 든 것 · 지도)가 차지한 화면의 사각형이 바뀌었다 (M10d S6a). 뷰포트 비율(0..1, 왼쪽 아래가 원점)이다.
    /// 화면 크기·Safe Area 가 바뀔 때만 낸다. 카메라는 이것으로 고양이가 뭉치 밑에 가리지 않게 한다 (UI 를 직접 알지 않는다).
    /// HUD 가 맞춘 Safe Area 도 같은 비율로 함께 싣는다 (M10g): 카메라가 화면보다 작은 방을 뭉치의 반대쪽으로 붙일 때 방이 노치 밑으로 나가지 않게 한다.
    /// </summary>
    public readonly struct HudCornerChanged
    {
        public HudCornerChanged(Rect viewport, Rect safeArea)
        {
            Viewport = viewport;
            SafeArea = safeArea;
        }

        /// <summary>뭉치가 차지한 사각형 (뷰포트 비율).</summary>
        public Rect Viewport { get; }

        /// <summary>HUD 가 맞춘 Safe Area (뷰포트 비율). 여백이 없으면 화면 전체 (0, 0, 1, 1) 다.</summary>
        public Rect SafeArea { get; }
    }
}
