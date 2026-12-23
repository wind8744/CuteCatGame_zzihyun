using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>세이브 섹션 "guide" 버전 1 의 내용. 필드 이름이 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.</summary>
    [Serializable]
    public sealed class GuideSaveData
    {
        [SerializeField] private bool _isOn;
        [SerializeField] private string[] _goalIds;
        [SerializeField] private string[] _lineIds;

        public GuideSaveData()
        {
        }

        public GuideSaveData(bool isOn, string[] goalIds, string[] lineIds)
        {
            _isOn = isOn;
            _goalIds = goalIds;
            _lineIds = lineIds;
        }

        /// <summary>안내가 켜져 있는지.</summary>
        public bool IsOn => _isOn;

        /// <summary>끝낸 목표의 id (끝낸 순서).</summary>
        public string[] GoalIds => _goalIds;

        /// <summary>본 한 줄의 id (본 순서). 첫 만남의 한 줄(S6)과 한 번만 보일 힌트가 함께 쓴다.</summary>
        public string[] LineIds => _lineIds;
    }
}
