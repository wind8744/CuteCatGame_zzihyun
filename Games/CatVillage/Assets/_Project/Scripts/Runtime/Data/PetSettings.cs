using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>애완동물의 표와 수치. 종의 순서가 번호이고 오브젝트의 순서이고 나타남의 주사위의 입력이다.</summary>
    [CreateAssetMenu(fileName = "SO_PetSettings_New", menuName = "CatGames/CatVillage/Pet Settings")]
    public sealed class PetSettings : ScriptableObject
    {
        private const int NoIndex = -1;

        [SerializeField] private int _seed;
        [SerializeField] private PetDefinition[] _pets = new PetDefinition[0];
        [SerializeField, Min(1)] private int _tameFeeds = 3;
        [SerializeField, Min(0)] private int _startBond = 4;
        [SerializeField, Min(1)] private int _maxBond = 20;
        [SerializeField, Min(1)] private int _bondPerHeart = 4;
        [SerializeField, Min(0)] private int _feedBond = 1;
        [SerializeField, Min(0)] private int _favoriteBond = 2;
        [SerializeField, Min(0)] private int _missCap = 2;
        [SerializeField, Min(0.1f)] private float _followSpeed = 4.4f;
        [Tooltip("Home cells tried in order for pets that stay home.")]
        [SerializeField] private Vector2Int[] _homeSpots = new Vector2Int[0];
        [Tooltip("Home cells pets never sit on (doors, spawns, cells in front of furniture-like facilities).")]
        [SerializeField] private Vector2Int[] _homeAvoidCells = new Vector2Int[0];
        [SerializeField] private Sprite _fedBadge;
        [SerializeField] private Sprite _sulkBadge;

        /// <summary>종의 수.</summary>
        public int PetCount => _pets.Length;

        /// <summary>친구가 되는 데 필요한 먹이의 수.</summary>
        public int TameFeeds => _tameFeeds;

        /// <summary>친구가 된 순간의 친밀도.</summary>
        public int StartBond => _startBond;

        /// <summary>친밀도의 상한.</summary>
        public int MaxBond => _maxBond;

        /// <summary>하트 하나의 친밀도.</summary>
        public int BondPerHeart => _bondPerHeart;

        /// <summary>이어진 굶음 하나에 내리는 친밀도의 상한.</summary>
        public int MissCap => _missCap;

        /// <summary>함께 다니는 것의 걸음 (칸/초).</summary>
        public float FollowSpeed => _followSpeed;

        /// <summary>집의 후보 칸의 수.</summary>
        public int HomeSpotCount => _homeSpots.Length;

        /// <summary>오늘 먹은 것의 머리 위에 뜨는 표시.</summary>
        public Sprite FedBadge => _fedBadge;

        /// <summary>시무룩한 것의 머리 위에 뜨는 표시.</summary>
        public Sprite SulkBadge => _sulkBadge;

        /// <summary>index 번째 종. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public PetDefinition GetPet(int index)
        {
            if (index < 0 || index >= _pets.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _pets[index];
        }

        /// <summary>그 id 의 종의 번호. 없거나 빈 id 면 -1. 할당이 없다.</summary>
        public int IndexOf(string petId)
        {
            if (string.IsNullOrEmpty(petId))
            {
                return NoIndex;
            }

            for (int i = 0; i < _pets.Length; i++)
            {
                PetDefinition pet = _pets[i];
                if (pet != null && string.Equals(pet.Id, petId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NoIndex;
        }

        /// <summary>그 종이 그날 야생으로 오는 날이면 true. 범위 밖의 번호는 false. 진행과 친구인지는 모른다.</summary>
        public bool AppearsOn(int petIndex, int day)
        {
            if (petIndex < 0 || petIndex >= _pets.Length)
            {
                return false;
            }

            return PetVisits.IsVisitDay(day, petIndex, _seed);
        }

        /// <summary>먹이 하나가 올리는 친밀도. 좋아하는 것이면 더 크다.</summary>
        public int GetFeedBond(bool isFavorite)
        {
            return isFavorite ? _favoriteBond : _feedBond;
        }

        /// <summary>index 번째 집의 후보 칸. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetHomeSpot(int index)
        {
            if (index < 0 || index >= _homeSpots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _homeSpots[index];
        }

        /// <summary>그 칸이 집에서 애완동물이 앉지 않는 칸이면 true. 할당이 없다.</summary>
        public bool IsHomeAvoidCell(Vector2Int cell)
        {
            for (int i = 0; i < _homeAvoidCells.Length; i++)
            {
                if (_homeAvoidCells[i] == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
