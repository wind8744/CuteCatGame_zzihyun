using System;
using UnityEngine;
using CatGames.CatPool.Sim;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>방석에서 자는 고양이들 (허브 §7). 그 판의 상대가 아닌 고양이고, 공이 닿아도 안 깬다. 방석의 가장자리가 공이 멎는 데다.</summary>
    internal sealed class NapView
    {
        // 방석 안에 드는 폭과 자는 그림의 폭 (그림의 픽셀)
        private const float Width = 0.176f;
        private const float DotsPerUnit = 100f;
        private const float PressSeconds = 0.35f;
        private const float PressDepth = 0.01f;

        private readonly SpriteRenderer[] _mats;
        private readonly SpriteRenderer[] _cats;
        private readonly Vector2[] _places;
        private readonly Vector2[] _middles;
        private readonly Vector2[] _pushes;
        private readonly float[] _presses;
        private readonly float[] _radii;
        private float _clock;

        public NapView(SpritePen pen, TableArtAsset art, CatLooksAsset looks, PoolTable table, string rival)
        {
            int count = table.SleeperCount;
            _mats = new SpriteRenderer[count];
            _cats = new SpriteRenderer[count];
            _places = new Vector2[count];
            _middles = new Vector2[count];
            _pushes = new Vector2[count];
            _presses = new float[count];
            _radii = new float[count];
            int next = 0;
            for (int i = 0; i < count; i++)
            {
                if (CatAt(next) == rival) next++;
                CatLooksAsset.Look look = looks.Find(CatAt(next++));
                ref readonly SoftBody body = ref table.SleeperAt(i);
                _places[i] = new Vector2((float)body.X, (float)body.Y);
                _presses[i] = 1f;
                _radii[i] = (float)body.Radius;
                Sprite sleep = look.Poses.GetSprite(CatPose.Sleep);
                Bounds shown = ShownBounds(sleep);
                float scale = Width / shown.size.x;
                _middles[i] = -(Vector2)shown.center * scale;
                _mats[i] = pen.Add("Mat" + i, art.Mat, ViewOrder.Nap, Color.white);
                _cats[i] = pen.Add("Sleeper" + i, sleep, ViewOrder.Sleeper, look.Tint);
                _cats[i].transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        /// <summary>공이 거기서 배에 닿았으면 폭 들어갔다 나온다. 자는 고양이가 아니면 false 다.</summary>
        public bool TryPress(Vector2 ball, float ballRadius)
        {
            const float Slack = 0.01f;
            for (int i = 0; i < _places.Length; i++)
            {
                Vector2 way = _places[i] - ball;
                if (way.magnitude > _radii[i] + ballRadius + Slack) continue;
                _pushes[i] = way.normalized;
                _presses[i] = 0f;
                return true;
            }

            return false;
        }

        public void Draw(float seconds)
        {
            const float BreathHeight = 0.0016f;
            const float BreathSeconds = 2.6f;
            _clock += seconds;
            for (int i = 0; i < _places.Length; i++)
            {
                _presses[i] = Mathf.Min(1f, _presses[i] + seconds / PressSeconds);
                Vector2 pushed = _pushes[i] * (PressDepth * Mathf.Sin(_presses[i] * Mathf.PI));
                float breath = BreathHeight * Mathf.Sin((_clock / BreathSeconds + i * 0.5f) * 2f * Mathf.PI);
                _mats[i].transform.localPosition = _places[i];
                _cats[i].transform.localPosition = _places[i] + _middles[i] + pushed + Vector2.up * breath;
            }
        }

        private static string CatAt(int index) => index == 0 ? "Mochi" : index == 1 ? "Nabi" : "Kkami";

        // 그림의 투명한 가장자리를 뺀 자리
        private static Bounds ShownBounds(Sprite sprite)
        {
            if (sprite.vertices.Length == 0) throw new ArgumentException("비어 있는 그림이다", nameof(sprite));
            var bounds = new Bounds(sprite.vertices[0], Vector3.zero);
            foreach (Vector2 corner in sprite.vertices) bounds.Encapsulate(corner);
            return bounds;
        }
    }
}
