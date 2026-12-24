using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 구운 방 위에 놓인 장치 (허브 §7, §12): 공과 고양이가 드나들면 들썩이는 상자 둘, 밟으면 흔들리고 눌리는 캣닢, 이따금 번지는 물결, 나비와 까미의 둘레와 보낼 쪽의 발자국.
    /// 고양이들은 PusherView 와 MochiView 가 그린다.
    /// </summary>
    internal sealed class GimmickView
    {
        private const float BoxArrowDistance = 0.62f;
        private const float LeafStretch = 0.14f;
        private const float Reach = 1.2f;
        private const int Prints = 3;
        private const float PrintFrom = 0.35f;
        private const float PrintGap = 0.5f;

        // 그림은 위를 보고, 규칙의 0 도는 오른쪽이다
        private const float ArtDegrees = -90f;

        // 나비와 까미의 발은 규칙의 가운데보다 0.6 u 아래다. 방석은 발보다 조금 위에 가운데를 둔다.
        private const float CushionAt = -0.5f;

        // 캣닢과 테두리의 그림은 반지름이 이만하다. 규칙의 크기에 맞춰 키운다.
        private const float PictureRadius = 0.5f;

        private readonly GimmickArtAsset _art;
        private readonly SpritePen _pen;
        private readonly List<BoxView> _boxes = new List<BoxView>();
        private readonly List<SpriteRenderer> _catnips = new List<SpriteRenderer>();
        private readonly List<Shaker> _leaves = new List<Shaker>();
        private readonly List<RippleView> _waters = new List<RippleView>();
        private readonly List<SunMotes> _suns = new List<SunMotes>();

        public GimmickView(Material material, GimmickArtAsset art, Transform parent, HoleData hole, bool hasWheels)
        {
            _art = art;
            _pen = new SpritePen(parent, material, "Gimmicks");
            foreach (BoxData box in hole.Boxes)
            {
                _boxes.Add(new BoxView("BoxIn", _pen, art.GetBoxIn(hasWheels), new Vector2((float)box.InX, (float)box.InY)));
                _boxes.Add(new BoxView("BoxOut", _pen, art.GetBoxOut(hasWheels), new Vector2((float)box.OutX, (float)box.OutY)));
                AddBoxArrow(box);
            }

            foreach (ZoneData zone in hole.Zones)
            {
                if (zone.Kind == ZoneKind.Catnip) AddCatnip(zone);
                else if (zone.Kind == ZoneKind.Water) _waters.Add(new RippleView(_pen, art.Ripples, zone, _waters.Count));
                else if (zone.Kind == ZoneKind.Sun) _suns.Add(new SunMotes(_pen, art.Mote, zone));
            }

            foreach (PusherData nabi in hole.Nabis) AddPusher(nabi, art.Nabi);
            foreach (PusherData kkami in hole.Kkamis) AddPusher(kkami, art.Kkami);
        }

        /// <summary>ball 은 지금 그려진 공의 그림.</summary>
        public void Hear(in GolfMoment moment, Sprite ball)
        {
            switch (moment.Kind)
            {
                case MomentKind.BoxEntered:
                    BoxAt(moment.Place)?.Swallow(moment.Place, ball);
                    break;
                case MomentKind.BoxLeft:
                case MomentKind.CatBoxed:
                case MomentKind.CatUnboxed:
                    BoxAt(moment.Place)?.Bump();
                    break;
                case MomentKind.CatnipStepped:
                    Trample(moment.Place);
                    break;
                case MomentKind.Tapped:
                    // 캣닢의 힘은 한 타뿐이고, 다음 타에 다시 밟을 수 있다
                    FreshenCatnip();
                    break;
                case MomentKind.Restarted:
                    FreshenCatnip();
                    foreach (Shaker leaf in _leaves) leaf.Stop();
                    foreach (BoxView box in _boxes) box.Stop();
                    break;
            }
        }

        /// <summary>feet 는 고양이의 발. isCalm 이면 저절로 움직이는 것을 세운다.</summary>
        public void Draw(Vector2 feet, bool isCalm, float seconds)
        {
            foreach (SunMotes sun in _suns) sun.Draw(isCalm, seconds);
            foreach (BoxView box in _boxes) box.Draw(feet, seconds);
            foreach (Shaker leaf in _leaves) leaf.Draw(seconds);
            foreach (RippleView water in _waters) water.Draw(seconds);
        }

        private BoxView BoxAt(Vector2 place)
        {
            BoxView nearest = null;
            float least = Reach * Reach;
            foreach (BoxView box in _boxes)
            {
                float distance = (box.Place - place).sqrMagnitude;
                if (distance >= least) continue;
                least = distance;
                nearest = box;
            }

            return nearest;
        }

        private void Trample(Vector2 place)
        {
            int nearest = 0;
            for (int i = 1; i < _catnips.Count; i++)
            {
                if (SquaredTo(i, place) < SquaredTo(nearest, place)) nearest = i;
            }

            _catnips[nearest].sprite = _art.CatnipTrampled;
            _leaves[nearest].Start();
        }

        private float SquaredTo(int catnip, Vector2 place)
        {
            return ((Vector2)_catnips[catnip].transform.localPosition - place).sqrMagnitude;
        }

        private void FreshenCatnip()
        {
            foreach (SpriteRenderer catnip in _catnips) catnip.sprite = _art.Catnip;
        }

        // 들어가는 상자와 나오는 상자는 화살로도 갈린다. 상자의 그림은 돌리지 않는다.
        private void AddBoxArrow(BoxData box)
        {
            var toward = new Vector2((float)box.DirectionX, (float)box.DirectionY);
            Vector2 place = new Vector2((float)box.OutX, (float)box.OutY) + toward * BoxArrowDistance;
            _pen.Stamp("BoxArrow", _art.BoxArrow, ViewOrder.BoxArrow, place, 1f, (float)box.OutDegrees + ArtDegrees);
        }

        private void AddCatnip(ZoneData zone)
        {
            SpriteRenderer patch = _pen.Stamp("Catnip", _art.Catnip, ViewOrder.Zone, new Vector2((float)zone.X1, (float)zone.Y1), (float)zone.X2 / PictureRadius);
            _catnips.Add(patch);
            _leaves.Add(new Shaker(patch.transform, LeafStretch));
        }

        // 앞발이 닿는 테두리와 방석, 보낼 쪽의 발자국 셋
        private void AddPusher(PusherData cat, PusherArt art)
        {
            var place = new Vector2((float)cat.X, (float)cat.Y);
            var radius = (float)cat.Radius;
            var degrees = (float)cat.DirectionDegrees;
            _pen.Stamp("PushRing", art.Ring, ViewOrder.ZoneMark, place, radius / PictureRadius);
            _pen.Stamp("Cushion", art.Cushion, ViewOrder.Mat, place + Vector2.up * CushionAt);
            Vector2 toward = Quaternion.Euler(0f, 0f, degrees) * Vector2.right;
            for (int i = 0; i < Prints; i++)
            {
                _pen.Stamp("Print", art.Print, ViewOrder.ZoneMark, place + toward * (radius + PrintFrom + i * PrintGap), 1f, degrees + ArtDegrees);
            }
        }
    }
}
