using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>하루와 무관한 수치: 주기 저장 간격, 가방 칸 수, 안내가 떠 있는 시간, 재화의 상한, 누르고 걷기의 문턱, 밭 끌기의 예약, 칸이 비기를 기다리는 시간.</summary>
    [CreateAssetMenu(fileName = "SO_GameSettings_New", menuName = "CatGames/CatVillage/Game Settings")]
    public sealed class GameSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float _autoSaveSeconds = 30f;
        [SerializeField, Min(1)] private int _bagSlotCount = 8;
        [SerializeField, Min(0.1f)] private float _noticeSeconds = 1.5f;
        [SerializeField, Min(1)] private int _maxCoins = 999999;
        [SerializeField, Min(0.05f)] private float _holdWalkSeconds = 0.35f;
        [SerializeField, Range(0.005f, 0.2f)] private float _holdWalkSlop = 0.04f;
        [SerializeField, Min(1)] private int _farmDragMaxCells = 24;
        [SerializeField, Min(0f)] private float _farmTaskSeconds = 0.2f;
        [SerializeField, Min(0f)] private float _cellWaitSeconds = 0.6f;

        /// <summary>Game 씬에서 주기 저장 사이의 실제 시간 (초).</summary>
        public float AutoSaveSeconds => _autoSaveSeconds;

        /// <summary>가방(핫바)의 칸 수.</summary>
        public int BagSlotCount => _bagSlotCount;

        /// <summary>안내 글자가 떠 있는 실제 시간 (초).</summary>
        public float NoticeSeconds => _noticeSeconds;

        /// <summary>가질 수 있는 재화의 상한.</summary>
        public int MaxCoins => _maxCoins;

        /// <summary>월드를 누른 손가락이 이만큼(실제 시간, 초) 머물면 탭이 아니라 누르고 걷기다. 걸어가서 할 일을 누른 손가락에는 쓰지 않는다.</summary>
        public float HoldWalkSeconds => _holdWalkSeconds;

        /// <summary>월드를 누른 손가락이 화면의 짧은 변에 대한 이 비율보다 멀리 끌리면 누르고 걷기다. 기기 해상도와 무관하게 같은 손 움직임이다.</summary>
        public float HoldWalkSlop => _holdWalkSlop;

        /// <summary>밭 끌기 한 번에 예약할 수 있는 칸의 상한 (첫 칸 포함).</summary>
        public int FarmDragMaxCells => _farmDragMaxCells;

        /// <summary>예약한 밭일 하나를 마친 뒤 다음 칸의 일을 시작하기까지의 시간 (게임 시간, 초). 고양이가 일하는 장면이 한 칸씩 보이게 한다.</summary>
        public float FarmTaskSeconds => _farmTaskSeconds;

        /// <summary>
        /// 걷는 주민의 다음 칸이 차 있을 때 그 자리에서 기다리는 시간 (게임 시간, 초). 지나면 차 있는 칸을 피해 길을 다시 찾고, 그래도 없으면 지나간다.
        /// </summary>
        public float CellWaitSeconds => _cellWaitSeconds;
    }
}
