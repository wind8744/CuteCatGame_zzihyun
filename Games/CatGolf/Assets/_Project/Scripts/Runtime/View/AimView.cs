using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.Cats;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 미리보기와 지난번 길 (허브 §6.4): 흰 점이 공, 고양이 색 발자국이 고양이, 흰 점 대신 놓인 분홍 발바닥이 덮칠 수 있는 구간이다. 분홍은 덮치기만 쓴다.
    /// ShotPreview 가 보이라는 데까지만 읽는다. 자국의 자리는 AimMarks 가 정한다.
    /// </summary>
    internal sealed class AimView
    {
        private const float FirstPawScale = 0.88f;
        private const float PawScale = 0.56f;
        private const int LineStride = 2;
        private const float TrailWidth = 0.14f;
        private const float TrailTile = 0.64f;
        private const float TrailAlpha = 0.75f;
        private const float NapScale = 0.5f;
        private const float NapAlpha = 0.7f;

        private readonly HolePlay _play;
        private readonly AimMarks _marks;
        private readonly SpriteRenderer[] _dots;
        private readonly SpriteRenderer[] _paws;
        private readonly SpriteRenderer[] _feet;
        private readonly Vector3[] _points = new Vector3[2 * BallTrack.MaxRollTicks / LineStride + 2];
        private readonly LineRenderer _trail;
        private readonly SpriteRenderer _nap;
        private readonly SpriteRenderer _catnip;
        private ShotInput _drawnShot;
        private bool _isDrawn;
        private BallTrail _drawnTrail;
        private int _drawnTrailVersion;

        public AimView(PlayArtAsset art, HeroLookAsset look, Transform parent, HolePlay play)
        {
            _play = play;
            _marks = new AimMarks(play.Field);
            var pen = new SpritePen(parent, art.SpriteMaterial, "Aim");
            _trail = pen.AddTiledLine("Trail", art.TrailMaterial, TrailWidth, TrailTile, ViewOrder.Trail);
            var chalk = new Color(1f, 1f, 1f, TrailAlpha);
            _trail.startColor = chalk;
            _trail.endColor = chalk;
            _feet = pen.AddMany("Foot", look.PawPrint, ViewOrder.Foot, AimMarks.Capacity);
            _dots = pen.AddMany("Dot", art.AimDot, ViewOrder.Dot, AimMarks.Capacity);
            _paws = pen.AddMany("PouncePaw", art.PouncePaw, ViewOrder.Mark, AimMarks.Capacity);
            _nap = pen.Add("Nap", look.Poses.GetSprite(CatPose.Sleep), ViewOrder.Mark);
            SpritePen.Fade(_nap, NapAlpha);
            _catnip = pen.Add("Catnip", art.Sparkle, ViewOrder.Mark);
            Hide();
        }

        /// <summary>보이는 분홍 발바닥의 수.</summary>
        public int ShownPaws => _isDrawn ? _marks.PawCount : 0;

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
            _marks.Read(_play.Preview);
            DrawPath();
            DrawFeet();
            DrawCatMarks(_play.Preview);
        }

        private void Hide()
        {
            _isDrawn = false;
            HideFrom(_dots, 0);
            HideFrom(_paws, 0);
            HideFrom(_feet, 0);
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

        private void DrawPath()
        {
            for (int i = 0; i < _marks.DotCount; i++)
            {
                SpritePen.Put(_dots[i].transform, _marks.Dot(i));
                SpritePen.Show(_dots[i], true);
            }

            for (int i = 0; i < _marks.PawCount; i++)
            {
                SpritePen.Put(_paws[i].transform, _marks.Paw(i), i == 0 ? FirstPawScale : PawScale);
                SpritePen.Show(_paws[i], true);
            }

            HideFrom(_dots, _marks.DotCount);
            HideFrom(_paws, _marks.PawCount);
        }

        private void DrawFeet()
        {
            const float PrintFacesUp = -90f;
            for (int i = 0; i < _marks.FootCount; i++)
            {
                Transform foot = _feet[i].transform;
                SpritePen.Put(foot, _marks.Foot(i), _marks.FootScale(i));
                SpritePen.Turn(foot, _marks.FootHeading(i), PrintFacesUp);
                SpritePen.Show(_feet[i], true);
            }

            HideFrom(_feet, _marks.FootCount);
        }

        private void DrawCatMarks(ShotPreview preview)
        {
            SpritePen.Show(_nap, preview.NapTick >= 0);
            if (preview.NapTick >= 0) SpritePen.Put(_nap.transform, CatAt(preview, preview.NapTick), NapScale);
            SpritePen.Show(_catnip, preview.CatnipTick >= 0);
            if (preview.CatnipTick >= 0) SpritePen.Put(_catnip.transform, CatAt(preview, preview.CatnipTick));
        }

        private static void HideFrom(SpriteRenderer[] renderers, int first)
        {
            for (int i = first; i < renderers.Length; i++) SpritePen.Show(renderers[i], false);
        }

        private static Vector2 CatAt(ShotPreview preview, int tick)
        {
            CatState cat = preview.CatAt(tick);
            return new Vector2((float)cat.X, (float)cat.Y);
        }
    }
}
