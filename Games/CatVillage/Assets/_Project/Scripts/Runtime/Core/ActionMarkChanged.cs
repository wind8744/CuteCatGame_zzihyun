using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 동작 버튼의 대상 표시 (꺾쇠) 가 뜨거나, 사라지거나, 다른 자리로 옮겨 갔다 (M10g 재리뷰). 표시가 달라졌을 때만 낸다.
    /// HUD 는 이것으로 제 그림이 겨눈 것을 덮는지 안다 (게임플레이를 직접 알지 않는다). 화면의 어디인지는 듣는 쪽이 카메라로 옮겨 잰다.
    /// </summary>
    public readonly struct ActionMarkChanged
    {
        /// <summary>표시가 보이는가와, 꺾쇠의 획이 닿는 월드 사각형.</summary>
        public ActionMarkChanged(bool isVisible, Rect area)
        {
            IsVisible = isVisible;
            Area = area;
        }

        /// <summary>꺾쇠가 보이면 true.</summary>
        public bool IsVisible { get; }

        /// <summary>꺾쇠의 획이 닿는 월드 사각형: 감싼 대상의 그림과 여백, 꺾쇠의 굵기, 숨쉬고 튀는 거리까지다. 보이지 않으면 뜻이 없다.</summary>
        public Rect Area { get; }
    }
}
