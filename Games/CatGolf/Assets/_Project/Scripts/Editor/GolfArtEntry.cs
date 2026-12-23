using System;
using UnityEngine;

namespace CatGames.CatGolf.Editor
{
    /// <summary>그림 표의 한 줄. 이름, 묶음(폴더), 크기, 피벗, PPU, 늘이거나 되풀이하는지.</summary>
    [Serializable]
    internal sealed class GolfArtEntry
    {
        private const int PivotAxes = 2;
        private const int SizeAxes = 2;
        private const int BorderSides = 4;

        // JSON 의 이름 그대로여야 읽힌다
        [SerializeField] private string name;
        [SerializeField] private string group;
        [SerializeField] private int[] size = Array.Empty<int>();
        [SerializeField] private float[] pivot = Array.Empty<float>();
        [SerializeField] private float ppu;
        [SerializeField] private float[] border = Array.Empty<float>();
        [SerializeField] private bool tiled;

        public string Name => name;
        public string Group => group;
        public Vector2Int Size => new Vector2Int(size[0], size[1]);
        public Vector2 Pivot => new Vector2(pivot[0], pivot[1]);
        public float PixelsPerUnit => ppu;
        public bool HasBorder => border.Length == BorderSides;

        /// <summary>늘일 때 지키는 가장자리 (왼쪽, 아래, 오른쪽, 위 픽셀).</summary>
        public Vector4 Border => HasBorder ? new Vector4(border[0], border[1], border[2], border[3]) : Vector4.zero;

        /// <summary>되풀이해 까는 그림. 아틀라스에 넣지 않는다.</summary>
        public bool IsTiled => tiled;

        public string Path => GolfPaths.ArtFolder + "/" + group + "/" + name + ".png";

        /// <summary>빠진 값이 있으면 던진다.</summary>
        public void Validate()
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(group)) throw new InvalidOperationException("그림 표에 이름이나 묶음이 없는 줄이 있다: " + name);
            if (size.Length != SizeAxes || pivot.Length != PivotAxes || ppu <= 0f) throw new InvalidOperationException("그림 표의 크기, 피벗, ppu 가 틀렸다: " + name);
            if (border.Length != 0 && border.Length != BorderSides) throw new InvalidOperationException("그림 표의 border 는 넷이다: " + name);
        }
    }
}
