using System;
using UnityEngine;

namespace CatGames.CatMakja.Editor
{
    /// <summary>그림 목록의 한 줄. 필드 이름은 JSON 의 이름 그대로여야 읽힌다 (Art/Pipeline/makja 가 쓴다).</summary>
    [Serializable]
    internal sealed class MakjaArtEntry
    {
        [SerializeField] private string name = string.Empty;
        [SerializeField] private string group = string.Empty;
        [SerializeField] private int[] size = Array.Empty<int>();
        [SerializeField] private float[] pivot = Array.Empty<float>();
        [SerializeField] private float ppu = 0f;
        [SerializeField] private float[] border = Array.Empty<float>();
        [SerializeField] private bool tiled = false;

        public string Name => name;
        public string Group => group;
        public Vector2Int Size => new Vector2Int(size[0], size[1]);
        public Vector2 Pivot => new Vector2(pivot[0], pivot[1]);
        public float PixelsPerUnit => ppu;

        /// <summary>늘일 때 지키는 가장자리 (왼쪽, 아래, 오른쪽, 위). 없으면 0.</summary>
        public Vector4 Border => HasBorder ? new Vector4(border[0], border[1], border[2], border[3]) : Vector4.zero;
        public bool HasBorder => border != null && border.Length == 4;

        /// <summary>되풀이해 늘이는 그림.</summary>
        public bool Tiled => tiled;

        /// <summary>
        /// 가장자리 없이 이어 붙는 그림(바닥, 담 밖 풍경)인가. 아틀라스에 넣으면 이음매에 여백의 색이 섞여 줄이 보이므로 제 텍스처로 둔다.
        /// </summary>
        public bool StandsAlone => tiled && !HasBorder;

        public string Path => MakjaPaths.ArtFolder + "/" + group + "/" + name + ".png";

        /// <summary>목록의 줄이 온전한가. 아니면 예외.</summary>
        public void Validate()
        {
            bool complete = name.Length > 0 && group.Length > 0 && size != null && size.Length == 2 && pivot != null && pivot.Length == 2 && ppu > 0f;
            if (!complete) throw new InvalidOperationException("그림 목록의 줄이 온전하지 않다: " + name);
        }
    }
}
