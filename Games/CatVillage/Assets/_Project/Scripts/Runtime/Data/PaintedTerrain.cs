using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 바깥 지역의 그림 층이 따르는 표 (M10b S4). 지형 표의 타일(걸을 수 있는 칸과 이름을 정하는 임시 타일) 하나가
    /// 새 그림의 어느 타일들로 그려지는지 적는다. 지역이 임시 타일을 바꾸면(계절, 축제의 부스) 같은 자리의 그림 타일을 짝지어 바꾸고,
    /// 밭의 흙을 칠하면 그 그림 타일을 칠한다. 표에 없는 타일은 임시 타일 그대로 그린다. 저장되는 값이 없다.
    /// </summary>
    public sealed class PaintedTerrain : ScriptableObject
    {
        [Tooltip("Each row: a terrain tile and the painted tiles that draw it, in a fixed order shared by every season of that tile.")]
        [SerializeField] private Row[] _rows = new Row[0];

        /// <summary>그 지형 타일을 그리는 그림 타일들. 표에 없거나 null 이면 false.</summary>
        public bool TryGetPainted(TileBase terrain, out TileBase[] painted)
        {
            if (terrain != null)
            {
                for (int i = 0; i < _rows.Length; i++)
                {
                    if (_rows[i].Terrain == terrain)
                    {
                        painted = _rows[i].Painted;
                        return true;
                    }
                }
            }

            painted = null;
            return false;
        }

        /// <summary>그 지형 타일을 한 칸에 그릴 그림 타일: 표의 첫째, 표에 없으면 지형 타일 그대로 (null 이면 null).</summary>
        public TileBase GetPaintedOrSelf(TileBase terrain)
        {
            return TryGetPainted(terrain, out TileBase[] painted) && painted.Length > 0 ? painted[0] : terrain;
        }

        [Serializable]
        private sealed class Row
        {
            [SerializeField] private TileBase _terrain;
            [SerializeField] private TileBase[] _painted = new TileBase[0];

            public TileBase Terrain => _terrain;

            public TileBase[] Painted => _painted;
        }
    }
}
