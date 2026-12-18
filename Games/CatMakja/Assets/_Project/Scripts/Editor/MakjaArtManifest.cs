using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatGames.CatMakja.Editor
{
    /// <summary>그림 목록 (`Art/MakjaArt.json`). Art/Pipeline/makja 의 스크립트가 그림과 함께 쓴다. 손으로 고치지 않는다.</summary>
    [Serializable]
    internal sealed class MakjaArtManifest
    {
        // JSON 의 이름 그대로여야 읽힌다
        [SerializeField] private MakjaArtEntry[] sprites = Array.Empty<MakjaArtEntry>();

        public MakjaArtEntry[] Sprites => sprites;

        /// <summary>목록을 읽고 폴더의 PNG 와 견준다. 한쪽에만 있는 그림이 있으면 예외다 (스크립트가 반만 돈 것).</summary>
        public static MakjaArtManifest Load()
        {
            var manifest = JsonUtility.FromJson<MakjaArtManifest>(File.ReadAllText(MakjaPaths.ArtManifest));
            if (manifest == null || manifest.sprites == null || manifest.sprites.Length == 0)
            {
                throw new InvalidOperationException("그림 목록을 읽을 수 없다: " + MakjaPaths.ArtManifest);
            }

            var listed = new HashSet<string>();
            var folders = new SortedSet<string>(StringComparer.Ordinal);
            foreach (MakjaArtEntry entry in manifest.sprites)
            {
                entry.Validate();
                if (!listed.Add(entry.Path)) throw new InvalidOperationException("같은 그림이 목록에 두 번 있다: " + entry.Path);
                if (!File.Exists(entry.Path)) throw new InvalidOperationException("목록의 그림이 없다: " + entry.Path);
                folders.Add(MakjaPaths.ArtFolder + "/" + entry.Group);
            }

            foreach (string folder in folders)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!listed.Contains(path)) throw new InvalidOperationException("목록에 없는 그림이 있다: " + path);
                }
            }

            return manifest;
        }
    }
}
