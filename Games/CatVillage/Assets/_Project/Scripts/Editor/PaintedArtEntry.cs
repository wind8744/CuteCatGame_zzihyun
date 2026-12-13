using System;
using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>매니페스트의 한 줄: 그림 파일 하나와 그 종류, 들어갈 아틀라스.</summary>
    [Serializable]
    internal sealed class PaintedArtEntry
    {
        [SerializeField] private string _file;
        [SerializeField] private string _kind;
        [SerializeField] private string _atlas;

        /// <summary>매니페스트 폴더 기준의 PNG 경로 (예: Trial/SPR_TrialHero_Stand.png).</summary>
        public string File => _file;

        /// <summary>PaintedArtKind 의 이름.</summary>
        public string Kind => _kind;

        /// <summary>들어갈 아틀라스의 이름 (ATL_…).</summary>
        public string Atlas => _atlas;
    }
}
