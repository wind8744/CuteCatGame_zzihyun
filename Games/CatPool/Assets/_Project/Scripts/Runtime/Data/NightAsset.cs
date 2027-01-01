using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatPool.Data
{
    /// <summary>하룻밤의 열 판 (허브 §8.2). 에셋 `SO_Night_Main` 하나뿐이고 빌더가 상대의 글에서 만든다. 9시부터 밤이 가는 차례다.</summary>
    [CreateAssetMenu(menuName = "CatPool/Night", fileName = "SO_Night_New")]
    public sealed class NightAsset : ScriptableObject
    {
        [SerializeField] private RivalAsset[] _rivals = Array.Empty<RivalAsset>();

        [Tooltip("The first problem of each kind, asked before the match of its hour.")]
        [SerializeField] private OneShotAsset[] _lessons = Array.Empty<OneShotAsset>();
        [Tooltip("The hand of each rival above when it plays in earnest, in normal hands.")]
        [SerializeField] private double[] _hardHandScales = Array.Empty<double>();

        public IReadOnlyList<RivalAsset> Rivals => _rivals;
        public IReadOnlyList<OneShotAsset> Lessons => _lessons;

        /// <summary>그 시각의 상대가 진심일 때의 손 (허브 §8.3).</summary>
        public double HardHandScaleOf(int hour) => _hardHandScales[Array.FindIndex(_rivals, candidate => candidate.Hour == hour)];

        /// <summary>그 시각의 판. 없으면 false 다.</summary>
        public bool TryGet(int hour, out RivalAsset rival)
        {
            rival = Array.Find(_rivals, candidate => candidate.Hour == hour);
            return rival != null;
        }

        /// <summary>그 시각의 판 앞에 나오는 수업. 수업이 없는 시각이면 false 다.</summary>
        public bool TryGetLesson(int hour, out OneShotAsset lesson)
        {
            lesson = Array.Find(_lessons, candidate => candidate.Hour == hour);
            return lesson != null;
        }
    }
}
