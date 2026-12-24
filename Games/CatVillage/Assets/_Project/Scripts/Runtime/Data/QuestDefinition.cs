using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>의뢰 묶음 하나: 달라는 아이템과 수량, 재화, 출하 상자가 그것을 남기기 시작하는 날. 진행은 여기에 없다 (Game 씬의 주인이 갖는다).</summary>
    [CreateAssetMenu(fileName = "SO_Quest_New", menuName = "CatGames/CatVillage/Quest Definition")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [Tooltip("Requested items and how many of each, same index in both arrays.")]
        [SerializeField] private ItemDefinition[] _items = new ItemDefinition[0];
        [SerializeField] private int[] _counts = new int[0];
        [SerializeField, Min(0)] private int _coins;
        [Tooltip("Having only seen the board, the shipping box keeps the requested items from this day on. Once anything was delivered it always keeps them. 0: as soon as the board was seen.")]
        [SerializeField, Min(0)] private int _keepFromDay;

        public string Id => _id;

        /// <summary>아이템 줄의 수 (두 배열 가운데 짧은 쪽).</summary>
        public int EntryCount => Mathf.Min(_items.Length, _counts.Length);

        /// <summary>필요한 재화.</summary>
        public int Coins => _coins;

        /// <summary>게시판을 보기만 한 사람의 출하 상자가 의뢰의 것을 남기기 시작하는 날. 하나라도 냈으면 이 날을 기다리지 않는다. 0 이면 본 순간부터다.</summary>
        public int KeepFromDay => _keepFromDay;

        /// <summary>index 번째 줄의 아이템. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public ItemDefinition GetItem(int index)
        {
            RequireEntry(index);
            return _items[index];
        }

        /// <summary>index 번째 줄의 필요 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCount(int index)
        {
            RequireEntry(index);
            return _counts[index];
        }

        private void RequireEntry(int index)
        {
            if (index < 0 || index >= EntryCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
