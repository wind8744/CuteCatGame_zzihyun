using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 이웃 고양이들의 몸의 모양 그대로 닿는 테두리를 가린다: 테두리는 어둠 위에 그려져야 하고 이웃은 어둠 아래라, 그리는 차례만으로는 얼굴 위에 점선이 지나간다.
    /// 어두워지는 것은 그대로다. 겹치지 않는 토막도 그대로 보인다.
    /// </summary>
    internal sealed class NeighborMask
    {
        private readonly SpriteRenderer[] _bodies;
        private readonly SpriteMask[] _masks;

        public NeighborMask(params IReadOnlyList<SpriteRenderer>[] groups)
        {
            var bodies = new List<SpriteRenderer>();
            foreach (IReadOnlyList<SpriteRenderer> group in groups) bodies.AddRange(group);
            _bodies = bodies.ToArray();
            _masks = new SpriteMask[_bodies.Length];
            for (int i = 0; i < _masks.Length; i++)
            {
                // 몸의 자식이라 숨과 밀치기의 움직임을 그대로 따라간다
                _masks[i] = new GameObject("ReachMask").AddComponent<SpriteMask>();
                _masks[i].transform.SetParent(_bodies[i].transform, false);
                _masks[i].enabled = false;
            }
        }

        /// <summary>가릴 것이 보이는 동안 프레임마다 부른다. 몸의 지금 그림에 맞춘다.</summary>
        public void Draw(bool isOn)
        {
            for (int i = 0; i < _masks.Length; i++)
            {
                SpriteMask mask = _masks[i];
                if (mask.enabled != isOn) mask.enabled = isOn;
                if (!isOn) continue;
                SpriteRenderer body = _bodies[i];
                if (mask.sprite != body.sprite) mask.sprite = body.sprite;
                mask.transform.localScale = new Vector3(body.flipX ? -1f : 1f, 1f, 1f);
            }
        }
    }
}
