using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Proto
{
    /// <summary>
    /// 임시 판의 미리보기 셋과 지난번 길 (S1b, 허브 §6.4): 흰 점이 공, 분홍 발자국이 고양이, 분홍 띠가 덮칠 수 있는 구간이다.
    /// ShotPreview 가 보이라는 데까지만 읽는다.
    /// </summary>
    internal sealed class ProtoAimView
    {
        // 점은 같은 시간마다 찍는다: 사이가 넓을수록 빠르다. 느린 끝에서는 겹치지 않게 거리로 띄운다.
        private const int DotTicks = 5;
        private const float LeastDotGap = 0.24f;
        private const float DotSize = 0.17f;
        private const float DotRim = 0.07f;
        private const int DotCount = 64;
        private const float StepLength = 0.42f;
        private const float StepSide = 0.2f;
        private const int FootCount = 64;
        private const int BandCount = 12;
        private const float BandWidth = 0.56f;
        private const int LineStride = 2;
        private const float TrailWidth = 0.09f;
        private const float TrailAlpha = 0.45f;
        private const float PawSize = 0.62f;

        private readonly HolePlay _play;
        private readonly ProtoPen _pen;
        private readonly SpriteRenderer[] _dots = new SpriteRenderer[DotCount];
        private readonly SpriteRenderer[] _rims = new SpriteRenderer[DotCount];
        private readonly SpriteRenderer[] _feet = new SpriteRenderer[FootCount];
        private readonly LineRenderer[] _bands = new LineRenderer[BandCount];
        private readonly Vector3[] _points = new Vector3[2 * BallTrack.MaxRollTicks / LineStride + 2];
        private readonly LineRenderer _trail;
        private readonly Transform _paw;
        private readonly Transform _nap;
        private readonly Transform _spark;
        private ShotInput _drawnShot;
        private bool _isDrawn;
        private BallTrail _drawnTrail;
        private int _drawnTrailVersion;

        public ProtoAimView(ProtoShapes shapes, Transform parent, Material material, HolePlay play)
        {
            _play = play;
            _pen = new ProtoPen(shapes, parent, material, "Aim");
            _trail = _pen.AddLine("Trail", ProtoPalette.Fade(Color.white, TrailAlpha), TrailWidth, ProtoPalette.TrailOrder);
            for (int i = 0; i < BandCount; i++) _bands[i] = _pen.AddLine("Band", ProtoPalette.Band, BandWidth, ProtoPalette.BandOrder);
            for (int i = 0; i < FootCount; i++) _feet[i] = _pen.Add("Foot", shapes.Disc, ProtoPalette.Foot, ProtoPalette.FootOrder);
            for (int i = 0; i < DotCount; i++)
            {
                _rims[i] = _pen.Add("DotRim", shapes.Disc, ProtoPalette.Fade(ProtoPalette.Ink, 0.55f), ProtoPalette.DotOrder);
                _dots[i] = _pen.Add("Dot", shapes.Disc, Color.white, ProtoPalette.DotOrder + 1);
            }

            _paw = _pen.AddPaw("FirstPounce", ProtoPalette.Pink, ProtoPalette.MarkOrder);

            // 누운 고양이: 납작한 몸과 감은 눈
            _nap = new GameObject("Nap").transform;
            _nap.SetParent(_pen.Root, false);
            _pen.Stamp("NapBody", shapes.Disc, ProtoPalette.Pink, ProtoPalette.MarkOrder, Vector2.zero, new Vector2(1.1f, 0.6f), 0f, _nap);
            _pen.Stamp("NapEyeLeft", shapes.Square, Color.white, ProtoPalette.MarkOrder + 1, new Vector2(-0.2f, 0f), new Vector2(0.22f, 0.06f), 0f, _nap);
            _pen.Stamp("NapEyeRight", shapes.Square, Color.white, ProtoPalette.MarkOrder + 1, new Vector2(0.2f, 0f), new Vector2(0.22f, 0.06f), 0f, _nap);

            // 캣닢을 밟았다: 앞으로 가는 겹세모
            _spark = new GameObject("Catnip").transform;
            _spark.SetParent(_pen.Root, false);
            _pen.Stamp("SparkBack", shapes.Triangle, ProtoPalette.Leaf, ProtoPalette.MarkOrder, new Vector2(0f, -0.2f), new Vector2(0.7f, 0.5f), 0f, _spark);
            _pen.Stamp("SparkFront", shapes.Triangle, ProtoPalette.Leaf, ProtoPalette.MarkOrder, new Vector2(0f, 0.25f), new Vector2(0.7f, 0.5f), 0f, _spark);
            Hide();
        }

        public Transform Root => _pen.Root;

        public void Draw()
        {
            DrawTrail();
            if (!_play.HasShot)
            {
                if (_isDrawn) Hide();
                return;
            }

            if (_isDrawn && _drawnShot.Equals(_play.Shot)) return;
            _isDrawn = true;
            _drawnShot = _play.Shot;
            DrawDots(_play.Preview);
            DrawFeet(_play.Preview);
            DrawBands(_play.Preview);
            DrawMarks(_play.Preview);
        }

        private void Hide()
        {
            _isDrawn = false;
            for (int i = 0; i < DotCount; i++) ShowDot(i, false);
            for (int i = 0; i < FootCount; i++) ProtoPen.Show(_feet[i], false);
            for (int i = 0; i < BandCount; i++) _bands[i].positionCount = 0;
            ProtoPen.Show(_paw, false);
            ProtoPen.Show(_nap, false);
            ProtoPen.Show(_spark, false);
        }

        private void DrawTrail()
        {
            BallTrail trail = _play.Trail;
            if (ReferenceEquals(trail, _drawnTrail) && trail.Version == _drawnTrailVersion) return;
            _drawnTrail = trail;
            _drawnTrailVersion = trail.Version;
            int count = 0;
            for (int i = 0; i < trail.Count; i += LineStride) _points[count++] = trail[i];
            if (trail.Count > 0) _points[count++] = trail[trail.Count - 1];
            _trail.positionCount = count;
            _trail.SetPositions(_points);
        }

        private void DrawDots(ShotPreview preview)
        {
            int used = 0;
            Vector2 last = BallAt(preview, 0);
            int lastTick = 0;
            for (int tick = 1; tick <= preview.VisibleTicks && used < DotCount; tick++)
            {
                Vector2 place = BallAt(preview, tick);
                if (tick - lastTick < DotTicks || (place - last).sqrMagnitude < LeastDotGap * LeastDotGap) continue;
                last = place;
                lastTick = tick;
                ProtoPen.Put(_rims[used].transform, place, DotSize + DotRim);
                ProtoPen.Put(_dots[used].transform, place, DotSize);
                ShowDot(used++, true);
            }

            for (int i = used; i < DotCount; i++) ShowDot(i, false);
        }

        private void DrawFeet(ShotPreview preview)
        {
            int used = 0;
            Vector2 last = CatAt(preview, 0);
            for (int tick = 1; tick <= preview.VisibleTicks && used < FootCount; tick++)
            {
                Vector2 place = CatAt(preview, tick);
                Vector2 along = place - last;
                if (along.sqrMagnitude < StepLength * StepLength) continue;
                last = place;
                along.Normalize();
                float side = used % 2 == 0 ? StepSide : -StepSide;
                Transform foot = _feet[used].transform;
                foot.localPosition = place + new Vector2(-along.y, along.x) * side;
                foot.localRotation = Quaternion.FromToRotation(Vector3.up, along);
                foot.localScale = new Vector3(0.17f, 0.27f, 1f);
                ProtoPen.Show(_feet[used++], true);
            }

            for (int i = used; i < FootCount; i++) ProtoPen.Show(_feet[i], false);
        }

        // 덮칠 수 있는 틱이 이어진 동안을 띠 하나로 잇는다. 벽에 튄 곳에서는 끊어 새로 잇는다: 선이 급히 꺾이면 모서리가 뭉개진다.
        private void DrawBands(ShotPreview preview)
        {
            int used = 0;
            int tick = 0;
            while (tick <= preview.VisibleTicks && used < BandCount)
            {
                if (!preview.CanContactAt(tick))
                {
                    tick++;
                    continue;
                }

                int count = 0;
                int last = tick;
                for (; tick <= preview.VisibleTicks && preview.CanContactAt(tick); tick++)
                {
                    last = tick;
                    if (count > 0 && preview.BallAt(tick).Touch != BallTouch.None) break;
                    if (count == 0 || (tick & 1) == 0) _points[count++] = BallAt(preview, tick);
                }

                _points[count++] = BallAt(preview, last);
                _bands[used].positionCount = count;
                _bands[used++].SetPositions(_points);
            }

            for (int i = used; i < BandCount; i++) _bands[i].positionCount = 0;
        }

        private void DrawMarks(ShotPreview preview)
        {
            ProtoPen.Show(_paw, preview.FirstPounceTick >= 0);
            if (preview.FirstPounceTick >= 0) ProtoPen.Put(_paw, BallAt(preview, preview.FirstPounceTick), PawSize);
            ProtoPen.Show(_nap, preview.NapTick >= 0);
            if (preview.NapTick >= 0) ProtoPen.Put(_nap, CatAt(preview, preview.NapTick), 1f);
            ProtoPen.Show(_spark, preview.CatnipTick >= 0);
            if (preview.CatnipTick >= 0) ProtoPen.Put(_spark, CatAt(preview, preview.CatnipTick), 0.7f);
        }

        private void ShowDot(int index, bool isShown)
        {
            ProtoPen.Show(_dots[index], isShown);
            ProtoPen.Show(_rims[index], isShown);
        }

        private static Vector2 BallAt(ShotPreview preview, int tick)
        {
            ref readonly BallState ball = ref preview.BallAt(tick);
            return new Vector2((float)ball.X, (float)ball.Y);
        }

        private static Vector2 CatAt(ShotPreview preview, int tick)
        {
            CatState cat = preview.CatAt(tick);
            return new Vector2((float)cat.X, (float)cat.Y);
        }
    }
}
