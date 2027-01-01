#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using TMPro;

namespace CatGames.CatPool.Proto
{
    /// <summary>창구의 그림에만 겹쳐 적는 번호: 공은 둥근 표에 1–9, 구멍은 네모 표에 1–6. 게임 화면에는 없다.</summary>
    internal sealed class TalkNumbers
    {
        private const int PlateOrder = 60;
        private const int TextOrder = 610;
        private const float BallPlate = 0.046f;
        private const float HolePlate = 0.062f;
        private const float BallAside = 0.043f;
        private const float HoleAside = 0.135f;

        private readonly GameObject _root;
        private readonly SpriteRenderer[] _balls;
        private readonly SpritePen _pen;
        private readonly TMP_FontAsset _font;

        public TalkNumbers(GameTable table, TMP_FontAsset font)
        {
            _font = font;
            _pen = new SpritePen(null, table.Shapes.Material, nameof(TalkNumbers));
            _root = _pen.Root.gameObject;
            PoolTable plan = table.Play.Setup.Table;
            for (int i = 0; i < plan.PocketCount; i++)
            {
                ref readonly Pocket hole = ref plan.PocketAt(i);
                bool isUpper = hole.Y > plan.Length * 0.5;
                SpriteRenderer plate = Add(table.Shapes.Square, i + 1, new Color32(0x26, 0x20, 0x24, 0xFF), Color.white);
                SpritePen.Put(plate, new Vector2((float)hole.X, (float)hole.Y + (isUpper || hole.FacesX ? HoleAside : -HoleAside)), HolePlate);
            }

            _balls = new SpriteRenderer[table.Play.Setup.BallCount];
            for (int i = 1; i < _balls.Length; i++) _balls[i] = Add(table.Shapes.Disc, i, Color.white, Color.black);
        }

        /// <summary>공을 따라간다. 떨어진 공의 번호는 숨는다.</summary>
        public void Draw(MatchPlay play)
        {
            for (int i = 1; i < _balls.Length; i++)
            {
                bool isShown = play.IsBallShown(i);
                SpritePen.Show(_balls[i], isShown);
                if (!isShown) continue;
                play.BallAt(i, out double x, out double y);
                SpritePen.Put(_balls[i], new Vector2((float)x + BallAside, (float)y - BallAside), BallPlate);
            }
        }

        public void Release()
        {
            Object.Destroy(_root);
        }

        private SpriteRenderer Add(Sprite sprite, int number, Color back, Color ink) => AddPlate(_pen, _font, sprite, number.ToString(), back, ink);

        /// <summary>글자 하나를 적은 표. 크기는 놓을 때 준다.</summary>
        internal static SpriteRenderer AddPlate(SpritePen pen, TMP_FontAsset font, Sprite sprite, string name, Color back, Color ink)
        {
            const float FontUnits = 9f;
            SpriteRenderer plate = pen.Add("Number" + name, sprite, PlateOrder, back);
            var text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(plate.transform, false);
            text.rectTransform.sizeDelta = Vector2.one;
            text.font = font;
            text.fontSize = FontUnits;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = ink;
            text.text = name;
            text.GetComponent<MeshRenderer>().sortingOrder = TextOrder;
            return plate;
        }
    }
}
#endif
