using System;
using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 플레이어 고양이의 털 색 후보와 털마다의 자세 그림 (CatVillage 문서 §8.15). 첫 줄이 기본(새 게임, 털 색이 없는 옛 저장)이다.
    /// id 는 저장 파일에 들어가므로 바꾸지 않는다. 빌더(PaintedCats)가 만든다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_PlayerFurSettings_New", menuName = "CatGames/CatVillage/Player Fur Settings")]
    public sealed class PlayerFurSettings : ScriptableObject
    {
        [SerializeField] private string[] _furIds = Array.Empty<string>();
        [SerializeField] private CatPoseSet[] _poseSets = Array.Empty<CatPoseSet>();

        /// <summary>후보의 수.</summary>
        public int Count => _furIds == null ? 0 : _furIds.Length;

        /// <summary>기본 털의 id (첫 줄).</summary>
        public string DefaultFurId => _furIds[0];

        /// <summary>index 번째 후보의 id.</summary>
        public string GetFurId(int index)
        {
            return _furIds[index];
        }

        /// <summary>index 번째 후보의 자세 그림.</summary>
        public CatPoseSet GetPoses(int index)
        {
            return _poseSets[index];
        }

        /// <summary>그 id 의 자리. 없으면 -1 (서수 비교).</summary>
        public int IndexOf(string furId)
        {
            for (int i = 0; i < Count; i++)
            {
                if (string.Equals(_furIds[i], furId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>후보에 있는 id 면 true.</summary>
        public bool Contains(string furId)
        {
            return IndexOf(furId) >= 0;
        }
    }
}
