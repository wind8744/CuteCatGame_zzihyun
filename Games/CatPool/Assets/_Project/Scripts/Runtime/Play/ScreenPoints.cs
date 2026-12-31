#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using UnityEngine;
#endif

namespace CatGames.CatPool.Play
{
    /// <summary>화면의 점(pt) 하나가 몇 픽셀인가. 허브 §12 의 크기는 모두 pt 라서 화면 비율이 아니라 이것으로 맞춘다 (누르는 자리 44 pt 가 작은 폰에서 줄지 않게).</summary>
    public static class ScreenPoints
    {
#if UNITY_IOS && !UNITY_EDITOR
        // 시스템에 바로 묻는다 (Plugins/iOS/CatPoolScreenScale.mm). 화면을 확대해 쓰는 사람의 배율도 여기에 든다.
        public static float PixelsPerPoint => CatPoolScreenScale();

        [DllImport("__Internal")]
        private static extern float CatPoolScreenScale();
#else
        // 맥의 창과 에디터는 보통 아이폰의 화면인 척한다
        private const float PhoneWidth = 390f;
        private const float PhoneHeight = 844f;

        public static float PixelsPerPoint => Mathf.Min(Screen.width / PhoneWidth, Screen.height / PhoneHeight);
#endif
    }
}
