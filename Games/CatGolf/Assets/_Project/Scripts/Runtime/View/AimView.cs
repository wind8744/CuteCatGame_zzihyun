using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.Cats;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 미리보기 셋과 지난번 길 (허브 §6.4): 흰 점이 공, 고양이 색 발자국이 고양이, 분홍 띠와 발바닥이 덮칠 수 있는 구간이다. 분홍은 덮치기만 쓴다.
    /// ShotPreview 가 보이라는 데까지만 읽는다.
    /// </summary>
    internal sealed class AimView
    {
        // 점은 같은 시간마다 찍는다: 사이가 넓을수록 빠르다. 느린 끝에서는 겹치지 않게 거리로 띄운다.
        private const int DotTicks = 5;
        private const float LeastDotGap = 0.28f;
        private const int DotCount = 64;
        private const float StepLength = 0.42f;
        private const float StepSide = 0.15f;
        private const int FootCount = 64;
        private const int BandCount = 12;
        private const float BandWidth = 0.56f;
        private const float BandTile = 0.56f;
        private const int LineStride = 2;
        private const float TrailWidth = 0.14f;
        private const float TrailTile = 0.64f;
        private const float TrailAlpha = 0.75f;
        private const float NapScale = 0.5f;
        private const float NapAlpha = 0.7f;

        private readonly HolePlay _play;
        private readonly SpriteRenderer[] _dots;
        private readonly SpriteRenderer[] _feet;
        private readonly SpriteRenderer[] _caps;
        private readonly LineRenderer[] _bands = new LineRenderer[BandCount];
        private readonly Vector3[] _points = new Vector3[2 * BallTrack.MaxRollTicks / LineStride + 2];
        private readonly LineRenderer _trail;
        private readonly SpriteRenderer _paw;
        private readonly SpriteRenderer _nap;
        private readonly SpriteRenderer _catnip;
        private ShotInput _drawnShot;
        private bool _isDrawn;
        private BallTrail _drawnTrail;
        private int _drawnTrailVersion;

        public AimView(PlayArtAsset art, HeroLookAsset look, Transform parent, HolePlay play)
        {
            _play = play;
            var pen = new SpritePen(parent, art.SpriteMaterial, "Aim");
            _trail = pen.AddTiledLine("Trail", art.TrailMaterial, TrailWidth, TrailTile, ViewOrder.Trail);
            var chalk = new Color(1f, 1f, 1f, TrailAlpha);
            _trail.startColor = chalk;
            _trail.endColor = chalk;
            for (int i = 0; i < BandCount; i++) _bands[i] = pen.AddTiledLine("Band", art.BandMaterial, BandWidth, BandTile, ViewOrder.Band);
            _caps = pen.AddMany("BandCap", art.BandCap, ViewOrder.Band, 2 * BandCount);
            _feet = pen.AddMany("Foot", look.PawPrint, ViewOrder.Foot, FootCount);
            _dots = pen.AddMany("Dot", art.AimDot, ViewOrder.Dot, DotCount);
            _paw = pen.Add("FirstPounce", art.PouncePaw, ViewOrder.Mark);
            _nap = pen.Add("Nap", look.Poses.GetSprite(CatPose.Sleep), ViewOrder.Mark);
            SpritePen.Fade(_nap, NapAlpha);
            _catnip = pen.Add("Catnip", art.Sparkle, ViewOrder.Mark);
            Hide();
        }

        public void Draw()
        {
            DrawTrail();
            if (!_play.HasShot || !_play.IsAiming)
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
            HideFrom(_dots, 0);
            HideFrom(_feet, 0);
            HideFrom(_caps, 0);
            for (int i = 0; i < BandCount; i++) _bands[i].positionCount = 0;
            SpritePen.Show(_paw, false);
            SpritePen.Show(_nap, false);
            SpritePen.Show(_catnip, false);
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
                SpritePen.Put(_dots[used].transform, place);
                SpritePen.Show(_dots[used++], true);
            }

            HideFrom(_dots, used);
        }

        private void DrawFeet(ShotPreview preview)
        {
            const float PrintFacesUp = -90f;
            int used = 0;
            Vector2 last = CatAt(preview, 0);

            // 닿기 시작한 뒤의 길은 분홍 띠가 말한다. 발자국까지 얹으면 둘 다 안 읽힌다.
            int end = preview.FirstPounceTick >= 0 ? preview.FirstPounceTick : preview.VisibleTicks;
            for (int tick = 1; tick <= end && used < FootCount; tick++)
            {
                Vector2 place = CatAt(preview, tick);
                Vector2 along = place - last;
                if (along.sqrMagnitude < StepLength * StepLength) continue;
                last = place;
                along.Normalize();
                float side = used % 2 == 0 ? StepSide : -StepSide;
                Transform foot = _feet[used].transform;
                foot.localPosition = place + new Vector2(-along.y, along.x) * side;
                SpritePen.Turn(foot, along, PrintFacesUp);
                SpritePen.Show(_feet[used++], true);
            }

            HideFrom(_feet, used);
        }

        // 덮칠 수 있는 틱이 이어진 동안을 띠 하나로 잇는다. 벽에 튄 곳에서는 끊어 새로 잇는다: 선이 급히 꺾이면 모서리가 뭉개진다.
        private void DrawBands(ShotPreview preview)
        {
            int used = 0;
            int caps = 0;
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

                Vector2 end = BallAt(preview, last);
                if ((end - (Vector2)_points[count - 1]).sqrMagnitude > 0f) _points[count++] = end;
                if (count < 2) continue;
                _bands[used].positionCount = count;
                _bands[used++].SetPositions(_points);
                PutCap(_caps[caps++], _points[0], _points[1] - _points[0]);
                PutCap(_caps[caps++], _points[count - 1], _points[count - 2] - _points[count - 1]);
            }

            for (int i = used; i < BandCount; i++) _bands[i].positionCount = 0;
            HideFrom(_caps, caps);
        }

        private static void PutCap(SpriteRenderer cap, Vector2 place, Vector2 inward)
        {
            SpritePen.Put(cap.transform, place);
            SpritePen.Turn(cap.transform, inward);
            SpritePen.Show(cap, true);
        }

        private void DrawMarks(ShotPreview preview)
        {
            SpritePen.Show(_paw, preview.FirstPounceTick >= 0);
            if (preview.FirstPounceTick >= 0) SpritePen.Put(_paw.transform, BallAt(preview, preview.FirstPounceTick));
            SpritePen.Show(_nap, preview.NapTick >= 0);
            if (preview.NapTick >= 0) SpritePen.Put(_nap.transform, CatAt(preview, preview.NapTick), NapScale);
            SpritePen.Show(_catnip, preview.CatnipTick >= 0);
            if (preview.CatnipTick >= 0) SpritePen.Put(_catnip.transform, CatAt(preview, preview.CatnipTick));
        }

        private static void HideFrom(SpriteRenderer[] renderers, int first)
        {
            for (int i = first; i < renderers.Length; i++) SpritePen.Show(renderers[i], false);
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
