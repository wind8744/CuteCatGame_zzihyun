using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>하루와 무관한 수치: 주기 저장 간격, 가방 칸 수, 안내가 떠 있는 시간.</summary>
    [CreateAssetMenu(fileName = "SO_GameSettings_New", menuName = "CatGames/CatVillage/Game Settings")]
    public sealed class GameSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float _autoSaveSeconds = 30f;
        [SerializeField, Min(1)] private int _bagSlotCount = 8;
        [SerializeField, Min(0.1f)] private float _noticeSeconds = 1.5f;

        /// <summary>Game 씬에서 주기 저장 사이의 실제 시간 (초).</summary>
        public float AutoSaveSeconds => _autoSaveSeconds;

        /// <summary>가방(핫바)의 칸 수.</summary>
        public int BagSlotCount => _bagSlotCount;

        /// <summary>안내 글자가 떠 있는 실제 시간 (초).</summary>
        public float NoticeSeconds => _noticeSeconds;
    }
}
