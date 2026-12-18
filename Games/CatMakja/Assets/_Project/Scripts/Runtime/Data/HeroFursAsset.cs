using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>주인공의 털 (허브 §11.1). 첫째가 기본이다. 에셋 `SO_HeroFurs_Main` 은 빌더가 만든다.</summary>
    public sealed class HeroFursAsset : ScriptableObject
    {
        // 저장 파일에 적히는 이름 (com.catgames.cats 의 털 id)과 그 그림
        [SerializeField] private string[] _ids = Array.Empty<string>();
        [SerializeField] private CatLookAsset[] _looks = Array.Empty<CatLookAsset>();

        public int Count => _ids.Length;

        public string GetId(int index)
        {
            return _ids[index];
        }

        /// <summary>그 털의 자리. 모르는 털이거나 고르기 전이면 0 (기본)이다.</summary>
        public int IndexOf(string id)
        {
            return Mathf.Max(0, Array.IndexOf(_ids, id));
        }

        public CatLookAsset GetLook(string id)
        {
            return _looks[IndexOf(id)];
        }
    }
}
