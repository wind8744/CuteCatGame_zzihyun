using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>
    /// 한 수의 책꽂이 (허브 §9): 서른여섯 문제와 오늘의 한 수 364. 에셋 `SO_OneShotShelf_Main` 하나뿐이고 빌더가 글에서 만든다.
    /// 배치와 답만 있다. 잰 값과 도장은 게임에 실리지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "CatPool/One Shot Shelf", fileName = "SO_OneShotShelf_New")]
    public sealed class OneShotShelfAsset : ScriptableObject
    {
        [Tooltip("The thirty-six, in number order: six kinds of six.")]
        [SerializeField] private OneShotAsset[] _problems = Array.Empty<OneShotAsset>();

        [Tooltip("One line per day, from Monday. The day picks its line without reading the others.")]
        [SerializeField] private string[] _days = Array.Empty<string>();
        [SerializeField] private string[] _tableNames = Array.Empty<string>();
        [SerializeField] private PoolTableAsset[] _tables = Array.Empty<PoolTableAsset>();

        /// <summary>서른여섯. 번호 순서다.</summary>
        public IReadOnlyList<OneShotAsset> Problems => _problems;

        /// <summary>오늘의 한 수의 수.</summary>
        public int DayCount => _days.Length;

        /// <summary>그날의 문제. 날은 2000-01-01 이 0 인 번호다. 그 한 줄만 읽는다. 할당하므로 문제를 놓을 때 한 번만 부른다.</summary>
        public OneShot OfDay(int day)
        {
            int index = OneShotDays.IndexOf(day);
            return OneShotText.ParseLine(_days[index], OneShotDays.NumberOf(index));
        }

        /// <summary>그 문제가 놓일 당구대.</summary>
        public PoolTable ToTable(OneShot problem)
        {
            int found = Array.IndexOf(_tableNames, problem.Table);
            return found >= 0 ? _tables[found].ToTable() : throw new InvalidOperationException("없는 당구대다: " + problem.Table);
        }
    }
}
