using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CatGames.CatGolf.Editor
{
    /// <summary>그림 표 (`Art/Pipeline/golf/GolfArt.json`). 그림을 만드는 스크립트가 그림과 함께 쓴다. 손으로 고치지 않는다.</summary>
    [Serializable]
    internal sealed class GolfArtManifest
    {
        // JSON 의 이름 그대로여야 읽힌다
        [SerializeField] private GolfArtEntry[] sprites = Array.Empty<GolfArtEntry>();

        public GolfArtEntry[] Sprites => sprites;

        /// <summary>표를 읽고 폴더의 PNG 와 견준다. 한쪽에만 있는 그림이 있으면 던진다 (스크립트가 반만 돈 것).</summary>
        public static GolfArtManifest Load()
        {
            var manifest = JsonUtility.FromJson<GolfArtManifest>(File.ReadAllText(GolfPaths.ArtManifest));
            if (manifest?.sprites == null || manifest.sprites.Length == 0) throw new InvalidDataException("그림 표를 읽을 수 없다: " + GolfPaths.ArtManifest);
            var listed = new HashSet<string>();
            var folders = new SortedSet<string>(StringComparer.Ordinal);
            foreach (GolfArtEntry entry in manifest.sprites)
            {
                entry.Validate();
                if (!listed.Add(entry.Path)) throw new InvalidDataException("같은 그림이 표에 두 번 있다: " + entry.Path);
                if (!File.Exists(entry.Path)) throw new FileNotFoundException("표의 그림이 없다: " + entry.Path);
                folders.Add(GolfPaths.ArtFolder + "/" + entry.Group);
            }

            // 묶음의 폴더 바로 아래만 본다. 로고(UI/Logo)는 아직 고르지 않은 것이라 표에 없다.
            foreach (string folder in folders)
            {
                foreach (string file in Directory.GetFiles(folder, "*.png"))
                {
                    string path = file.Replace('\\', '/');
                    if (!listed.Contains(path)) throw new InvalidDataException("표에 없는 그림이 있다: " + path);
                }
            }

            return manifest;
        }
    }
}
