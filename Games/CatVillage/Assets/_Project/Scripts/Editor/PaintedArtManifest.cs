using System;
using System.IO;
using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>새 그림의 목록 (PaintedArt.json). 빌더가 이 목록에 있는 그림만 들여오고, 순서대로 아틀라스에 넣는다.</summary>
    [Serializable]
    internal sealed class PaintedArtManifest
    {
        [SerializeField] private PaintedArtEntry[] _sprites = Array.Empty<PaintedArtEntry>();

        /// <summary>목록의 그림들. 파일에 적힌 순서다.</summary>
        public PaintedArtEntry[] Sprites => _sprites;

        /// <summary>매니페스트 파일을 읽는다. 파일이 없거나 비면 예외다.</summary>
        public static PaintedArtManifest Load(string path)
        {
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("새 그림 목록이 없다: " + path);
            }

            var manifest = JsonUtility.FromJson<PaintedArtManifest>(File.ReadAllText(path));
            if (manifest == null || manifest._sprites == null)
            {
                throw new InvalidOperationException("새 그림 목록을 읽을 수 없다: " + path);
            }

            return manifest;
        }
    }
}
