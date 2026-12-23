using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 놓인 장치 가운데 움직이는 것 (허브 §7, §12): 공과 고양이가 드나들면 들썩이는 상자 둘, 밟으면 흔들리는 캣닢, 나비와 까미 앞의 발자국.
    /// 구운 방 위에도 그린다. 그림이 있으면 그림을, 아직 없으면 도형을 쓴다 (GimmickArtAsset).
    /// </summary>
    internal sealed class GimmickView
    {
        private const float BoxSize = 0.95f;
        private const float BoxHole = 0.66f;
        private const float BoxArrowDistance = 0.62f;
        private const float BoxArrowSize = 0.4f;
        private const float ShakeTime = 0.35f;
        private const float BoxStretch = 0.2f;
        private const float LeafStretch = 0.14f;
        private const float ShakeTurns = 2.5f;
        private const float Reach = 1.2f;
        private const int Prints = 3;
        private const float PrintFrom = 0.35f;
        private const float PrintGap = 0.5f;
        private const float RingAlpha = 0.8f;

        // 나비와 까미의 발은 규칙의 가운데보다 0.6 u 아래다. 방석은 발보다 조금 위에 가운데를 둔다.
        private const float CushionAt = -0.5f;

        // 캣닢과 테두리의 그림은 반지름이 이만하다. 규칙의 크기에 맞춰 키운다.
        private const float PictureRadius = 0.5f;

        private readonly GimmickArtAsset _art;
        private readonly ShapePen _pen;
        private readonly Shaker[] _shakers;

        public GimmickView(Material material, GimmickArtAsset art, ShapeSprites shapes, Transform parent, HoleData hole)
        {
            _art = art;
            _pen = new ShapePen(shapes, parent, material, "Gimmicks");
            int patches = 0;
            foreach (ZoneData zone in hole.Zones)
            {
                if (zone.Kind == ZoneKind.Catnip) patches++;
            }

            _shakers = new Shaker[2 * hole.Boxes.Length + patches];
            int next = 0;
            foreach (BoxData box in hole.Boxes)
            {
                _shakers[next++] = new Shaker(AddBox("BoxIn", _art.BoxIn, new Vector2((float)box.InX, (float)box.InY)), BoxStretch);
                _shakers[next++] = new Shaker(AddBox("BoxOut", _art.BoxOut, new Vector2((float)box.OutX, (float)box.OutY)), BoxStretch);
                AddBoxArrow(box);
            }

            foreach (ZoneData zone in hole.Zones)
            {
                if (zone.Kind == ZoneKind.Catnip) _shakers[next++] = new Shaker(AddCatnip(zone), LeafStretch);
            }

            foreach (PusherData nabi in hole.Nabis) AddPusher(nabi, ShapePalette.Nabi, _art.NabiRing, _art.NabiPrint, _art.NabiCushion);
            foreach (PusherData kkami in hole.Kkamis) AddPusher(kkami, ShapePalette.Kkami, _art.KkamiRing, _art.KkamiPrint, _art.KkamiCushion);
        }

        public void Hear(in GolfMoment moment)
        {
            switch (moment.Kind)
            {
                case MomentKind.BoxEntered:
                case MomentKind.BoxLeft:
                case MomentKind.CatBoxed:
                case MomentKind.CatUnboxed:
                case MomentKind.CatnipStepped:
                    Shake(moment.Place);
                    break;
                case MomentKind.Restarted:
                    for (int i = 0; i < _shakers.Length; i++) _shakers[i].Stop();
                    break;
            }
        }

        public void Draw(float seconds)
        {
            for (int i = 0; i < _shakers.Length; i++) _shakers[i].Draw(seconds);
        }

        private void Shake(Vector2 place)
        {
            int nearest = -1;
            float least = Reach * Reach;
            for (int i = 0; i < _shakers.Length; i++)
            {
                float distance = (_shakers[i].Place - place).sqrMagnitude;
                if (distance >= least) continue;
                least = distance;
                nearest = i;
            }

            if (nearest >= 0) _shakers[nearest].Start();
        }

        // 들어가는 상자와 나오는 상자는 화살로 갈린다. 상자의 그림은 돌리지 않는다.
        private Transform AddBox(string name, Sprite picture, Vector2 place)
        {
            if (picture != null) return AddPicture(name, picture, ViewOrder.Cup, place, 1f, 0f);
            Transform root = AddRoot(name, place);
            _pen.Stamp("Side", _pen.Shapes.Square, ShapePalette.Box, ViewOrder.Cup, Vector2.zero, Vector2.one * BoxSize, 0f, root);
            _pen.Stamp("Mouth", _pen.Shapes.Disc, ShapePalette.BoxMouth, ViewOrder.BoxMouth, Vector2.zero, Vector2.one * BoxHole, 0f, root);
            return root;
        }

        private void AddBoxArrow(BoxData box)
        {
            var toward = new Vector2((float)box.DirectionX, (float)box.DirectionY);
            Vector2 place = new Vector2((float)box.OutX, (float)box.OutY) + toward * BoxArrowDistance;
            float degrees = (float)box.OutDegrees - 90f;
            if (_art.BoxArrow != null) AddPicture("BoxArrow", _art.BoxArrow, ViewOrder.BoxMouth, place, 1f, degrees);
            else _pen.Stamp("BoxArrow", _pen.Shapes.Triangle, ShapePalette.BoxMouth, ViewOrder.BoxMouth, place, Vector2.one * BoxArrowSize, degrees);
        }

        private Transform AddCatnip(ZoneData zone)
        {
            const int Leaves = 5;
            var center = new Vector2((float)zone.X1, (float)zone.Y1);
            var radius = (float)zone.X2;
            if (_art.Catnip != null) return AddPicture("Catnip", _art.Catnip, ViewOrder.Zone, center, radius / PictureRadius, 0f);
            _pen.Stamp("Patch", _pen.Shapes.Disc, ShapePalette.Catnip, ViewOrder.Zone, center, Vector2.one * (radius * 2f));
            Transform root = AddRoot("Catnip", center);
            for (int i = 0; i < Leaves; i++)
            {
                float degrees = i * 360f / Leaves;
                Vector2 place = (Vector2)(Quaternion.Euler(0f, 0f, degrees) * Vector2.up) * (radius * 0.5f);
                _pen.Stamp("Leaf", _pen.Shapes.Disc, ShapePalette.Leaf, ViewOrder.ZoneMark, place, new Vector2(radius * 0.32f, radius * 0.72f), degrees, root);
            }

            return root;
        }

        // 앞발이 닿는 테두리와 방석, 보낼 쪽의 발자국 셋. 방석은 그림이 있을 때만 깐다.
        private void AddPusher(PusherData cat, Color color, Sprite ring, Sprite print, Sprite cushion)
        {
            var place = new Vector2((float)cat.X, (float)cat.Y);
            var radius = (float)cat.Radius;
            if (ring != null) AddPicture("PushRing", ring, ViewOrder.ZoneMark, place, radius / PictureRadius, 0f);
            else _pen.Stamp("PushRing", _pen.Shapes.Ring, ShapePalette.Fade(color, RingAlpha), ViewOrder.ZoneMark, place, Vector2.one * (radius * 2f));
            if (cushion != null) AddPicture("Cushion", cushion, ViewOrder.Cup, place + Vector2.up * CushionAt, 1f, 0f);

            var degrees = (float)cat.DirectionDegrees;
            Vector2 toward = Quaternion.Euler(0f, 0f, degrees) * Vector2.right;
            for (int i = 0; i < Prints; i++)
            {
                Vector2 at = place + toward * (radius + PrintFrom + i * PrintGap);
                if (print != null) AddPicture("Print", print, ViewOrder.ZoneMark, at, 1f, degrees - 90f);
                else _pen.Stamp("Print", _pen.Shapes.Triangle, color, ViewOrder.ZoneMark, at, new Vector2(0.42f, 0.3f), degrees - 90f);
            }
        }

        private Transform AddPicture(string name, Sprite picture, int order, Vector2 place, float scale, float degrees)
        {
            return _pen.Stamp(name, picture, Color.white, order, place, Vector2.one * scale, degrees).transform;
        }

        private Transform AddRoot(string name, Vector2 place)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(_pen.Root, false);
            root.localPosition = place;
            return root;
        }

        // 눌렸다 늘어나며 잦아드는 것 하나
        private struct Shaker
        {
            private readonly Transform _target;
            private readonly float _scale;
            private readonly float _stretch;
            private float _left;

            public Shaker(Transform target, float stretch)
            {
                _target = target;
                _scale = target.localScale.x;
                _stretch = stretch;
                _left = 0f;
                Place = target.localPosition;
            }

            public Vector2 Place { get; }

            public void Start()
            {
                _left = ShakeTime;
            }

            public void Stop()
            {
                _left = 0f;
                _target.localScale = new Vector3(_scale, _scale, 1f);
            }

            public void Draw(float seconds)
            {
                if (_left <= 0f) return;
                _left = Mathf.Max(0f, _left - seconds);
                float part = _left / ShakeTime;
                float swing = _stretch * part * Mathf.Sin((1f - part) * ShakeTurns * 2f * Mathf.PI);
                _target.localScale = new Vector3(_scale * (1f + swing), _scale * (1f - swing), 1f);
            }
        }
    }
}
