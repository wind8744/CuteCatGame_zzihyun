using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>호감도의 수치: 대화와 선물이 주는 점수, 단계의 크기, 최고 단계.</summary>
    [CreateAssetMenu(fileName = "SO_FriendshipSettings_New", menuName = "CatGames/CatVillage/Friendship Settings")]
    public sealed class FriendshipSettings : ScriptableObject
    {
        [SerializeField, Min(0)] private int _talkPoints = 10;
        [SerializeField, Min(0)] private int _neutralGiftPoints = 20;
        [SerializeField, Min(0)] private int _likedGiftPoints = 40;
        [SerializeField, Min(0)] private int _lovedGiftPoints = 80;
        [SerializeField, Min(1)] private int _pointsPerLevel = 100;
        [SerializeField, Min(1)] private int _maxLevel = 5;

        /// <summary>그날의 첫 대화가 주는 점수.</summary>
        public int TalkPoints => _talkPoints;

        /// <summary>한 단계의 크기 (점수).</summary>
        public int PointsPerLevel => _pointsPerLevel;

        /// <summary>최고 단계. 점수의 상한은 단계의 크기 × 최고 단계다.</summary>
        public int MaxLevel => _maxLevel;

        /// <summary>그 취향의 선물이 주는 점수. 모르는 값은 보통의 점수.</summary>
        public int GetGiftPoints(GiftTaste taste)
        {
            switch (taste)
            {
                case GiftTaste.Loved:
                    return _lovedGiftPoints;
                case GiftTaste.Liked:
                    return _likedGiftPoints;
                default:
                    return _neutralGiftPoints;
            }
        }
    }
}
