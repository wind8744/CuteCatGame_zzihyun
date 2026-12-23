using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;

namespace CatGames.CatGolf.Proto
{
    /// <summary>임시 판의 공과 고양이, 덮칠 때의 화살·착지 점·닿는 거리, 느려진 동안의 어둠 (S1b).</summary>
    internal sealed class ProtoActorsView
    {
        private const float BallRim = 0.09f;
        private const float BallLiftScale = 0.45f;
        private const float BallLiftHeight = 0.45f;
        private const float CatSize = 0.95f;
        private const float CatLiftScale = 0.25f;
        private const float NapFlat = 0.6f;
        private const float EarsUp = 1.35f;
        private const float DarkAlpha = 0.42f;
        private const float DarkTime = 0.12f;
        private const float DarkSize = 40f;
        private const float ArrowLength = 3f;
        private const float ArrowWidth = 0.15f;
        private const float ArrowHead = 0.5f;
        private const float WaitingArrow = 0.9f;
        private const float LandingSize = 0.62f;
        private const float ContactPawSize = 0.8f;
        private const float ReadyRingSize = 1.05f;
        private const float ReadyPulse = 0.14f;
        private const float ReadyPulseSpeed = 9f;
        private const float ReachWidth = 0.06f;
        private const int ReachPoints = 72;
        private const float HoledTime = 0.5f;
        private const float HoledRing = 2.4f;
        private const float SunkSize = 0.62f;

        private readonly HolePlay _play;
        private readonly CatPlace _place;
        private readonly SpriteRenderer _dark;
        private readonly SpriteRenderer _shadow;
        private readonly SpriteRenderer _ballRim;
        private readonly SpriteRenderer _ball;
        private readonly SpriteRenderer _readyRing;
        private readonly SpriteRenderer _holedRing;
        private readonly SpriteRenderer _landing;
        private readonly SpriteRenderer _landingDot;
        private readonly SpriteRenderer _arrowHead;
        private readonly LineRenderer _arrow;
        private readonly LineRenderer _reach;
        private readonly Transform _cat;
        private readonly Transform _ears;
        private readonly Transform _contactPaw;
        private readonly Vector3[] _points = new Vector3[BallTrack.MaxRollTicks + 2];
        private readonly float _ballSize;
        private float _darkness;
        private float _sinceHoled;

        public ProtoActorsView(ProtoShapes shapes, Transform parent, Material material, HolePlay play)
        {
            _play = play;
            _place = new CatPlace(play);
            _ballSize = (float)play.Field.Tuning.BallRadius * 2f;
            var pen = new ProtoPen(shapes, parent, material, "Actors");
            Root = pen.Root;
            Vector2 middle = new Vector2(0f, (float)play.Field.Hole.Height * 0.5f);
            _dark = pen.Stamp("Dark", shapes.Square, Color.clear, ProtoPalette.DimOrder, middle, Vector2.one * DarkSize);
            _cat = pen.AddCat("Cat", ProtoPalette.Cat, ProtoPalette.CatEar, ProtoPalette.CatOrder, out _ears);
            _shadow = pen.Add("BallShadow", shapes.Disc, new Color(0f, 0f, 0f, 0.35f), ProtoPalette.BallOrder - 1);
            _ballRim = pen.Add("BallRim", shapes.Disc, ProtoPalette.Ink, ProtoPalette.BallOrder);
            _ball = pen.Add("Ball", shapes.Disc, Color.white, ProtoPalette.BallOrder + 1);
            _readyRing = pen.Add("Ready", shapes.Ring, ProtoPalette.Pink, ProtoPalette.BallOrder + 2);
            _holedRing = pen.Add("Holed", shapes.Ring, Color.white, ProtoPalette.BallOrder + 2);
            _arrow = pen.AddLine("Arrow", Color.white, ArrowWidth, ProtoPalette.ArrowOrder);
            _arrowHead = pen.Add("ArrowHead", shapes.Triangle, Color.white, ProtoPalette.ArrowOrder);
            _landing = pen.Add("Landing", shapes.Ring, Color.white, ProtoPalette.ArrowOrder + 1);
            _landingDot = pen.Add("LandingDot", shapes.Disc, Color.white, ProtoPalette.ArrowOrder + 1);
            _contactPaw = pen.AddPaw("Contact", ProtoPalette.Pink, ProtoPalette.ArrowOrder + 1);
            _reach = pen.AddLine("Reach", ProtoPalette.Pink, ReachWidth, ProtoPalette.ReachOrder);
            DrawCircle((float)play.Field.Tuning.PounceReach);
        }

        public Transform Root { get; }

        public void Draw(float seconds)
        {
            PlayPose pose = PlayPose.Read(_play);
            _place.Step(pose, seconds);
            DrawDark(seconds);
            DrawBall(pose, seconds);
            DrawCat(pose);
            DrawPounce(pose);
        }

        private void DrawDark(float seconds)
        {
            float target = _play.TimeScale < 1f ? DarkAlpha : 0f;
            _darkness = Mathf.MoveTowards(_darkness, target, seconds / DarkTime * DarkAlpha);
            _dark.color = ProtoPalette.Fade(ProtoPalette.Ink, _darkness);
        }

        private void DrawBall(in PlayPose pose, float seconds)
        {
            _sinceHoled = _play.Session.IsHoled ? _sinceHoled + seconds : 0f;
            float sink = Mathf.Clamp01(_sinceHoled / HoledTime);
            float size = _ballSize * (1f + pose.BallLift * BallLiftScale) * Mathf.Lerp(1f, SunkSize, sink);
            Vector2 cup = new Vector2((float)_play.Field.Hole.CupX, (float)_play.Field.Hole.CupY);
            Vector2 ground = Vector2.Lerp(pose.Ball, cup, sink);
            Vector2 shown = ground + Vector2.up * pose.BallLift * BallLiftHeight;
            ProtoPen.Put(_shadow.transform, ground - Vector2.up * 0.06f, _ballSize * 1.1f);
            ProtoPen.Show(_shadow, !_play.Session.IsHoled);
            ProtoPen.Put(_ballRim.transform, shown, size + BallRim);
            ProtoPen.Put(_ball.transform, shown, size);

            bool isReady = _play.Session.IsRolling && _play.Session.Stroke.CanPounce;
            ProtoPen.Show(_readyRing, isReady);
            float pulse = 1f + ReadyPulse * Mathf.Sin(Time.unscaledTime * ReadyPulseSpeed);
            if (isReady) ProtoPen.Put(_readyRing.transform, shown, ReadyRingSize * pulse);

            bool isSinking = _play.Session.IsHoled && sink < 1f;
            ProtoPen.Show(_holedRing, isSinking);
            if (!isSinking) return;
            ProtoPen.Put(_holedRing.transform, cup, Mathf.Lerp(_ballSize, HoledRing, sink));
            _holedRing.color = ProtoPalette.Fade(Color.white, 1f - sink);
        }

        private void DrawCat(in PlayPose pose)
        {
            bool isLying = _play.Session.IsRolling && pose.CatMode == CatMode.Napping;
            float size = CatSize * (1f + pose.CatLift * CatLiftScale);
            _cat.localPosition = _place.Position;
            _cat.localScale = new Vector3(size, isLying ? size * NapFlat : size, 1f);
            bool isAlert = _play.Session.IsRolling && _play.Session.Stroke.CanPounce;
            _ears.localScale = new Vector3(1f, isAlert ? EarsUp : 1f, 1f);
        }

        private void DrawPounce(in PlayPose pose)
        {
            Stroke stroke = _play.Session.Stroke;
            bool showsReach = _play.Session.IsRolling && (stroke.CanPounce || _play.IsPouncing);
            ProtoPen.Show(_reach, showsReach);
            if (showsReach) _reach.transform.localPosition = pose.Cat;

            bool isBat = _play.IsPouncing && _play.Pounce.Kind == PounceKind.Bat;
            bool showsTrack = _play.HasPounceTrack && isBat;
            bool isWaiting = isBat && !_play.HasPounceTrack;
            ProtoPen.Show(_contactPaw, _play.HasPounceTrack);
            if (_play.HasPounceTrack) ProtoPen.Put(_contactPaw, At(_play.PounceTrack, 0), isBat ? ContactPawSize * 0.7f : ContactPawSize);
            ProtoPen.Show(_arrow, isBat);
            ProtoPen.Show(_arrowHead, isBat);
            ProtoPen.Show(_landing, false);
            ProtoPen.Show(_landingDot, false);
            if (showsTrack) DrawTrack();
            else if (isWaiting) DrawWaiting(pose.Ball);
        }

        // 짧은 화살: 3 u 까지, 벽을 만나면 거기까지. 그 안에서 내려앉으면 그 자리에 점을 둔다.
        private void DrawTrack()
        {
            BallTrack track = _play.PounceTrack;
            float length = 0f;
            int count = 0;
            int landing = -1;
            Vector2 last = At(track, 0);
            _points[count++] = last;
            for (int tick = 1; tick <= track.LastTick && length < ArrowLength; tick++)
            {
                Vector2 place = At(track, tick);
                length += Vector2.Distance(last, place);
                last = place;
                _points[count++] = place;
                if (landing < 0 && track[tick].AirTicks == 0) landing = tick;
                if (track[tick].Touch != BallTouch.None) break;
            }

            PutArrow(count, 1f);
            if (landing < 0) return;
            Vector2 land = At(track, landing);
            ProtoPen.Show(_landing, true);
            ProtoPen.Show(_landingDot, true);
            ProtoPen.Put(_landing.transform, land, LandingSize);
            ProtoPen.Put(_landingDot.transform, land, LandingSize * 0.4f);
        }

        // 아직 안 닿는다. 고른 방향만 옅게 보인다.
        private void DrawWaiting(Vector2 ball)
        {
            _play.Pounce.GetDirection(out double x, out double y);
            _points[0] = ball;
            _points[1] = ball + new Vector2((float)x, (float)y) * WaitingArrow;
            PutArrow(2, 0.5f);
        }

        private void PutArrow(int count, float alpha)
        {
            Color color = ProtoPalette.Fade(Color.white, alpha);
            _arrow.positionCount = count;
            _arrow.SetPositions(_points);
            _arrow.startColor = color;
            _arrow.endColor = color;
            _arrowHead.color = color;
            Vector2 tip = _points[count - 1];
            Vector2 along = tip - (Vector2)_points[Mathf.Max(0, count - 4)];
            ProtoPen.Put(_arrowHead.transform, tip, ArrowHead);
            if (along != Vector2.zero) _arrowHead.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg - 90f);
        }

        private void DrawCircle(float radius)
        {
            _reach.loop = true;
            _reach.numCapVertices = 0;
            _reach.positionCount = ReachPoints;
            for (int i = 0; i < ReachPoints; i++)
            {
                float angle = i * 2f * Mathf.PI / ReachPoints;
                _reach.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        private static Vector2 At(BallTrack track, int tick)
        {
            ref readonly BallState ball = ref track[tick];
            return new Vector2((float)ball.X, (float)ball.Y);
        }
    }
}
