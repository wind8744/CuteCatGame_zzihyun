using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 하루와 무관한 수치: 주기 저장 간격, 가방 칸 수, 안내가 떠 있는 시간, 재화의 상한, 누른 채 갈고 심기의 쉼, 칸이 비기를 기다리는 시간,
    /// 바로 열린 창이 입력을 받지 않는 시간, 밭 가까이에서 카메라가 흙을 보이게 치우치는 범위(위아래와 좌우)와 화면 위아래의 가려진 띠, 치우쳐도 고양이가 남는 좌우 여유, 가방에 든 것을 접힌 핫바에 보이는 시간과 튐,
    /// 가게에서 한 번에 여러 개를 사는 수, 출하 상자가 씨앗이나 가구를 팔기 전에 묻는 시간.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_GameSettings_New", menuName = "CatGames/CatVillage/Game Settings")]
    public sealed class GameSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float _autoSaveSeconds = 30f;
        [SerializeField, Min(1)] private int _bagSlotCount = 8;
        [SerializeField, Min(0.1f)] private float _noticeSeconds = 1.5f;
        [SerializeField, Min(0.1f)] private float _hintSeconds = 3f;
        [SerializeField, Min(0f)] private float _hintMinSeconds = 1f;
        [SerializeField, Min(1)] private int _maxCoins = 999999;
        [SerializeField, Min(0f)] private float _farmTaskSeconds = 0.2f;
        [SerializeField, Min(0f)] private float _cellWaitSeconds = 0.6f;
        [SerializeField, Min(0f)] private float _windowTapGuardSeconds = 0.25f;
        [SerializeField, Min(0f)] private float _spendGuardSeconds = 0.5f;
        [SerializeField, Min(0f)] private float _summaryGuardSeconds = 0.35f;
        [SerializeField, Min(0f)] private float _farmCameraRange = 3f;
        [SerializeField, Min(0f)] private float _farmCameraBlend = 1.5f;
        [SerializeField, Min(0f)] private float _farmCameraSideRange = 1.5f;
        [SerializeField, Min(0f)] private float _farmCameraSideBlend = 4.5f;
        [SerializeField, Range(0f, 0.4f)] private float _cameraSideKeep = 0.2f;
        [SerializeField, Range(0f, 0.5f)] private float _cameraTopInset = 0.12f;
        [SerializeField, Range(0f, 0.5f)] private float _cameraBottomInset = 0.04f;
        [SerializeField, Min(0.1f)] private float _gainShowSeconds = 1.2f;
        [SerializeField, Min(0.01f)] private float _gainBounceSeconds = 0.24f;
        [SerializeField, Range(1f, 1.5f)] private float _gainBounceScale = 1.12f;
        [SerializeField, Range(0f, 1f)] private float _slotDimAlpha = 0.3f;
        [Tooltip("While a seed (or something to sell) is being picked, the slots to pick from keep swelling this much.")]
        [SerializeField, Range(1f, 1.5f)] private float _slotPulseScale = 1.16f;
        [SerializeField, Min(0.1f)] private float _slotPulseSeconds = 0.9f;
        [SerializeField, Min(2)] private int _shopBulkCount = 10;
        [Tooltip("How long the shipping box waits for the second press before it sells the held seeds or furniture.")]
        [SerializeField, Min(0.1f)] private float _shipConfirmSeconds = 3f;
        [Tooltip("Presses closer together than this are mashing: they neither ask nor answer.")]
        [SerializeField, Min(0f)] private float _shipConfirmMinGapSeconds = 0.4f;

        /// <summary>Game 씬에서 주기 저장 사이의 실제 시간 (초).</summary>
        public float AutoSaveSeconds => _autoSaveSeconds;

        /// <summary>가방(핫바)의 칸 수.</summary>
        public int BagSlotCount => _bagSlotCount;

        /// <summary>안내 글자가 떠 있는 실제 시간 (초).</summary>
        public float NoticeSeconds => _noticeSeconds;

        /// <summary>한 번만 일러 주는 안내 (공방의 일꾼을 맡기는 곳, 공방 일꾼이 쓰는 재료) 가 떠 있는 실제 시간 (초). 다시 볼 길이 없어 보통의 안내보다 길다.</summary>
        public float HintSeconds => _hintSeconds;

        /// <summary>한 번만 일러 주는 안내가 이 시간 (실제 시간, 초) 을 못 채우고 다른 안내에 덮이면 그 안내 뒤에 다시 띄운다.</summary>
        public float HintMinSeconds => _hintMinSeconds;

        /// <summary>가질 수 있는 재화의 상한.</summary>
        public int MaxCoins => _maxCoins;

        /// <summary>누른 채 갈고 심기에서 한 칸을 간 뒤 그 칸을 심기까지의 시간 (게임 시간, 초, RepeatLock). 가는 장면과 심는 장면이 갈려 보인다.</summary>
        public float FarmTaskSeconds => _farmTaskSeconds;

        /// <summary>
        /// 걷는 주민의 다음 칸이 차 있을 때 그 자리에서 기다리는 시간 (게임 시간, 초). 지나면 차 있는 칸을 피해 길을 다시 찾고, 그래도 없으면 지나간다.
        /// </summary>
        public float CellWaitSeconds => _cellWaitSeconds;

        /// <summary>
        /// 바로 열린 창(가게, 게시판, 대사, 지도…)이 연 뒤 이 시간(실제 시간, 초) 동안 창 안의 버튼을 누르지 않는다. 연타의 둘째 누름이 창 안의 버튼이 되지 않게 한다.
        /// </summary>
        public float WindowTapGuardSeconds => _windowTapGuardSeconds;

        /// <summary>
        /// 으뜸 버튼이 재화를 쓰는 확인 창(넓히기)이 뜬 뒤 이 시간(실제 시간, 초) 동안 창 안의 버튼도 키도 받지 않는다. WindowTapGuardSeconds 보다 길다:
        /// 밭일을 박자에 맞춰 누르다 표지판에서 창이 떴을 때 다음 박자가 "넓히기"가 되지 않게 한다.
        /// </summary>
        public float SpendGuardSeconds => _spendGuardSeconds;

        /// <summary>
        /// 정산 판이 뜬 뒤 이 시간(실제 시간, 초) 동안 누름도 키도 받지 않는다. 화면 어디를 눌러도 닫히는 판이라, 잠 확인을 누르던 손의 연타가 읽기 전에 넘기지 않게 한다.
        /// </summary>
        public float SummaryGuardSeconds => _summaryGuardSeconds;

        /// <summary>고양이가 지역의 흙(밭)을 둘러싼 사각형에서 위아래로 이 거리(칸) 안에 있으면 카메라가 흙 전체가 보이는 쪽으로 치우친다. 0 이면 치우치지 않는다.</summary>
        public float FarmCameraRange => _farmCameraRange;

        /// <summary>FarmCameraRange 바깥으로 이 거리(칸)에 걸쳐 치우침이 줄어 없어진다. 경계를 넘을 때 카메라가 미끄러지지 않고 걸음을 따라 옮겨 간다. 0 이면 경계에서 바로 바뀐다.</summary>
        public float FarmCameraBlend => _farmCameraBlend;

        /// <summary>흙의 사각형에서 좌우로 이 거리(칸) 안까지 온 치우침을 붙든다 (넓히기 표지판 곁에 선 자리까지). 그 바깥은 FarmCameraSideBlend 에 걸쳐 준다.</summary>
        public float FarmCameraSideRange => _farmCameraSideRange;

        /// <summary>FarmCameraSideRange 바깥으로 이 거리(칸)에 걸쳐 치우침이 줄어 없어진다. 길수록 큰길을 걸을 때 카메라가 느리게 따라붙는다. 0 이면 경계에서 바로 바뀐다.</summary>
        public float FarmCameraSideBlend => _farmCameraSideBlend;

        /// <summary>카메라가 흙 쪽으로 치우쳐도 고양이가 화면 좌우 끝에서 이만큼(화면 너비에 대한 비율) 안쪽에 남는다. 그만큼 흙의 먼 쪽 끝이 잘릴 수 있다.</summary>
        public float CameraSideKeep => _cameraSideKeep;

        /// <summary>화면 위에서 HUD(시계 줄)가 가리는 띠의 높이 (화면 높이에 대한 비율). 카메라가 흙을 이 띠 아래에 보이게 한다.</summary>
        public float CameraTopInset => _cameraTopInset;

        /// <summary>화면 아래에서 안내·핫바가 가리는 띠의 높이 (화면 높이에 대한 비율). 카메라가 흙을 이 띠 위에 보이게 한다.</summary>
        public float CameraBottomInset => _cameraBottomInset;

        /// <summary>가방에 든 것을 접힌 핫바 위에 "그림 +N" 으로 보이는 실제 시간 (초). 그동안 같은 것이 또 들면 수를 더하고 다시 잰다.</summary>
        public float GainShowSeconds => _gainShowSeconds;

        /// <summary>가방에 든 순간 접힌 칸이 한 번 튀는 실제 시간 (초).</summary>
        public float GainBounceSeconds => _gainBounceSeconds;

        /// <summary>튈 때 접힌 칸이 가장 커지는 배율.</summary>
        public float GainBounceScale => _gainBounceScale;

        /// <summary>심을 씨앗을 고르라고 펼친 가방 판에서, 고를 것이 아닌 칸의 그림과 수량의 비침 (M10f S1).</summary>
        public float SlotDimAlpha => _slotDimAlpha;

        /// <summary>고르는 동안 고를 칸의 그림이 가장 커지는 배율. 칸의 테 안에 머문다.</summary>
        public float SlotPulseScale => _slotPulseScale;

        /// <summary>고를 칸의 그림이 한 번 커졌다 돌아오는 실제 시간 (초).</summary>
        public float SlotPulseSeconds => _slotPulseSeconds;

        /// <summary>가게 줄의 여러 개 버튼이 한 번에 사는 수. 전부 살 수 있을 때만 켜진다 (몇 개만 사지 않는다).</summary>
        public int ShopBulkCount => _shopBulkCount;

        /// <summary>출하 상자가 고른 씨앗이나 가구를 팔지 묻고 답을 기다리는 실제 시간 (초, M10f S1 나). 묻는 글도 그동안 떠 있다.</summary>
        public float ShipConfirmSeconds => _shipConfirmSeconds;

        /// <summary>출하 상자를 앞의 누름에서 이 시간 (실제 시간, 초) 안에 또 누른 것은 연타로 보아 물음에도 답에도 치지 않는다.</summary>
        public float ShipConfirmMinGapSeconds => _shipConfirmMinGapSeconds;
    }
}
