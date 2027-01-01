using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>그림을 부모 아래에 하나씩 만드는 도우미 (홀인냥의 것과 같은 짜임). 만든 뒤에는 자리, 크기, 색만 바꾼다.</summary>
    internal sealed class SpritePen
    {
        private readonly Material _material;

        public SpritePen(Transform parent, Material material, string name)
        {
            _material = material;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
        }

        public Transform Root { get; }

        public SpriteRenderer Add(string name, Sprite sprite, int order, Color color)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(Root, false);
            renderer.sharedMaterial = _material;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = color;
            return renderer;
        }

        /// <summary>같은 그림 여럿. 꺼진 채로 만든다.</summary>
        public SpriteRenderer[] AddMany(string name, Sprite sprite, int order, Color color, int count)
        {
            var renderers = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                renderers[i] = Add(name + i, sprite, order, color);
                Show(renderers[i], false);
            }

            return renderers;
        }

        /// <summary>모서리를 지키며 늘이는 그림. 크기는 Resize 로 준다.</summary>
        public SpriteRenderer AddPanel(string name, Sprite sprite, int order, Color color)
        {
            SpriteRenderer renderer = Add(name, sprite, order, color);
            renderer.drawMode = SpriteDrawMode.Sliced;
            return renderer;
        }

        /// <summary>그 차례에 그리는 그림 하나만 자르는 창. 안에서만 보일지 밖에서만 보일지는 그 그림의 maskInteraction 이 정한다.</summary>
        public SpriteMask AddMask(string name, Sprite shape, int order)
        {
            var mask = new GameObject(name).AddComponent<SpriteMask>();
            mask.transform.SetParent(Root, false);
            mask.sprite = shape;
            mask.isCustomRangeActive = true;
            mask.frontSortingOrder = order;
            mask.backSortingOrder = order - 1;
            return mask;
        }

        /// <summary>변이 1 이고 한가운데가 피벗인 네모를 그 자리에 맞춘다.</summary>
        public static void Cover(Component square, Rect area)
        {
            square.transform.localPosition = area.center;
            square.transform.localScale = new Vector3(area.width, area.height, 1f);
        }

        public static void Show(Component shown, bool isShown)
        {
            if (shown.gameObject.activeSelf != isShown) shown.gameObject.SetActive(isShown);
        }

        public static void Put(Component target, Vector2 position, float scale = 1f)
        {
            Transform transform = target.transform;
            transform.localPosition = position;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>한가운데가 피벗인 네모를 from 에서 to 까지의 선으로 늘인다.</summary>
        public static void Stretch(SpriteRenderer square, Vector2 from, Vector2 to, float width)
        {
            Vector2 along = to - from;
            Transform transform = square.transform;
            transform.localPosition = (from + to) * 0.5f;
            transform.localScale = new Vector3(along.magnitude, width, 1f);
            Turn(square, along);
        }

        /// <summary>늘이는 앞다리를 놓는다: 발끝이 tip 에 닿고 toward 쪽을 본다. unit 이 굵기를 정한다.</summary>
        /// <param name="shortest">이보다 짧으면 발이 찌그러진다 (unit 의 몫). 그림의 두 모서리를 더한 것이다.</param>
        public static void PutLeg(SpriteRenderer leg, Vector2 tip, Vector2 toward, float length, float unit, float shortest)
        {
            length = Mathf.Max(length, unit * shortest);
            Resize(leg, tip - toward.normalized * (length * 0.5f), new Vector2(length, unit), unit);
            Turn(leg, toward);
        }

        /// <summary>오른쪽을 보는 그림을 그쪽으로 돌린다.</summary>
        public static void Turn(Component target, Vector2 toward, float extraDegrees = 0f)
        {
            target.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg + extraDegrees);
        }

        /// <summary>늘이는 그림의 크기. unit 은 그림의 모서리를 얼마로 그리나 (그림의 1 이 월드의 unit).</summary>
        public static void Resize(SpriteRenderer panel, Vector2 middle, Vector2 size, float unit)
        {
            Put(panel, middle, unit);
            panel.size = size / unit;
        }

        public static void Fade(SpriteRenderer renderer, float alpha)
        {
            Color color = renderer.color;
            color.a = alpha;
            renderer.color = color;
        }

        public static void Tint(SpriteRenderer renderer, Color color, float alpha)
        {
            color.a = alpha;
            renderer.color = color;
        }
    }
}
