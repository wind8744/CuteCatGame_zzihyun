#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 한 홀에서 톡 하나와 덮치기 하나를 정해 둔 대본. 씬 없이 미리 굴려 무슨 일이 나는지 보고, 같은 것을 진짜 홀에서 되풀이한다.
    /// 소리와 연출의 시험이 "물에 빠지는 톡" 같은 것을 홀의 배치를 외우지 않고 찾는 데 쓴다.
    /// </summary>
    internal sealed class HoleScript
    {
        private const float FrameTime = 1f / 60f;
        private const int MostFrames = 900;
        private const float PounceMillimeters = 12f;
        private const float StepRun = 1.6f;

        private static readonly float[] Pulls = { 24f, 18f, 13f, 9f };
        private static readonly string[] PounceMoments = { nameof(MomentKind.Leaped), nameof(MomentKind.BallHit), nameof(MomentKind.BallCaught), nameof(MomentKind.BellyHit), nameof(MomentKind.Dunked) };
        private static readonly PounceWish[] Wishes = { PounceWish.None, PounceWish.Bat, PounceWish.Catch, PounceWish.Belly, PounceWish.Dunk };

        private bool _isPressed;
        private bool _isDone;

        private HoleScript(int number, Vector2 pull, PounceWish wish)
        {
            Number = number;
            Pull = pull;
            Wish = wish;
        }

        /// <summary>덮칠 때를 고르는 법.</summary>
        public enum PounceWish
        {
            None,

            /// <summary>닿자마자 친다.</summary>
            Bat,

            /// <summary>닿자마자 잡는다.</summary>
            Catch,

            /// <summary>모찌가 품고 있을 때 친다.</summary>
            Belly,

            /// <summary>잡으면 들어갈 때 잡는다.</summary>
            Dunk,
        }

        public int Number { get; }

        /// <summary>톡의 당김 (mm).</summary>
        public Vector2 Pull { get; }
        public PounceWish Wish { get; }

        /// <summary>새로 낸 일 가운데 처음 것이 난 프레임 (톡에서 1/60초로).</summary>
        public int FoundAt { get; private set; }

        /// <summary>그 홀들에서, 아직 아무 대본도 내지 못한 일을 새로 내는 대본을 차례로 모은다. 일은 moments 의 이름이다.</summary>
        /// <param name="moments">바라는 일. 찾은 것은 빠진다.</param>
        public static List<HoleScript> Find(IEnumerable<int> holes, Func<int, HoleData> read, ShotTuning tuning, FeelSettingsAsset feel, HashSet<string> moments)
        {
            var found = new List<HoleScript>();
            foreach (int number in holes)
            {
                var play = new HolePlay(read(number), tuning, feel, false);
                var rim = new RoomRim(play.Field.Hole);
                foreach (PounceWish wish in Wishes)
                {
                    if (!IsUseful(wish, moments)) continue;

                    // 컵 위에서 잡을 톡은 드물어 촘촘히 찾는다
                    int directions = wish == PounceWish.Dunk ? 120 : 24;
                    foreach (float length in Pulls)
                    {
                        for (int i = 0; i < directions && moments.Count > 0; i++)
                        {
                            float angle = 2f * Mathf.PI * i / directions;
                            var script = new HoleScript(number, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * length, wish);
                            Dictionary<string, int> seen = script.Rehearse(play, rim);
                            string[] news = seen.Keys.Where(moments.Contains).ToArray();
                            if (news.Length == 0) continue;
                            script.FoundAt = news.Min(moment => seen[moment]);
                            moments.ExceptWith(news);
                            found.Add(script);
                        }
                    }
                }
            }

            return found;
        }

        /// <summary>톡을 친다.</summary>
        public void Tap(HolePlay play)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            _isPressed = false;
            _isDone = false;
            play.Press(Vector2.zero, now);
            play.Move(Pull, now);
            play.Release(Pull, now);
        }

        /// <summary>프레임마다 시간이 흐른 뒤에 부른다. 때가 되면 누르고 놓는다.</summary>
        public void Step(HolePlay play)
        {
            if (Wish == PounceWish.None || _isDone || !play.Session.IsRolling) return;
            double now = Time.realtimeSinceStartupAsDouble;
            Stroke stroke = play.Session.Stroke;
            if (!_isPressed)
            {
                if (!stroke.CanPounce) return;
                _isPressed = true;
                play.Press(Vector2.zero, now);
                return;
            }

            if (!play.IsPouncing || !play.HasPounceTrack || !IsTime(play)) return;
            _isDone = true;
            bool isBat = Wish == PounceWish.Bat || Wish == PounceWish.Belly;
            Vector2 pull = isBat ? Pull.normalized * PounceMillimeters : Vector2.zero;
            play.Move(pull, now);
            play.Release(pull, now);
        }

        public override string ToString()
        {
            return "홀 " + Number + " 당김 " + Pull.ToString("0.0") + " " + Wish;
        }

        // 덮쳐야만 나는 일은 그 덮치기로만, 나머지는 덮치지 않고 찾는다
        private static bool IsUseful(PounceWish wish, HashSet<string> moments)
        {
            switch (wish)
            {
                case PounceWish.Bat: return moments.Contains(nameof(MomentKind.BallHit));
                case PounceWish.Catch: return moments.Contains(nameof(MomentKind.BallCaught));
                case PounceWish.Belly: return moments.Contains(nameof(MomentKind.BellyHit));
                case PounceWish.Dunk: return moments.Contains(nameof(MomentKind.Dunked));
                default: return moments.Any(moment => !PounceMoments.Contains(moment));
            }
        }

        private bool IsTime(HolePlay play)
        {
            if (Wish == PounceWish.Belly) return play.Session.Stroke.Ball.HoldTicks > 0;
            return Wish != PounceWish.Dunk || play.PounceTrack.End == BallEnd.Holed;
        }

        // 일마다 처음 난 프레임
        private Dictionary<string, int> Rehearse(HolePlay play, RoomRim rim)
        {
            var seen = new Dictionary<string, int>();
            int frame = 0;
            float run = 0f;
            bool wasOnSand = false;
            Vector2 last = Vector2.zero;
            string course = (HoleNumbers.CourseOf(Number) + 1).ToString();
            play.Restart();
            var watch = new MomentWatch(play);
            watch.Happened += moment =>
            {
                seen.TryAdd(moment.Kind.ToString(), frame);
                if (moment.Kind == MomentKind.WallBounced) seen.TryAdd((rim.IsRim(moment.Place) ? "Rim" : "Wall") + course, frame);
                if (moment.Kind == MomentKind.BooksBounced) seen.TryAdd("Low" + course, frame);
            };
            Tap(play);
            for (; frame < MostFrames && play.Session.IsRolling; frame++)
            {
                play.Advance(FrameTime);
                watch.Step();
                Step(play);
                BallState ball = play.Session.Stroke.Ball;
                if (ball.AirTicks == 0 && play.Field.IsOn(ZoneKind.Foil, ball.X, ball.Y)) seen.TryAdd("RollFoil", frame);

                // 발소리가 날 만큼 이어 달렸는가. 느려진 동안에는 나지 않는다.
                CatState cat = play.Session.Stroke.Cat;
                var feet = new Vector2((float)cat.X, (float)cat.Y);
                bool isOnSand = play.Field.IsOn(ZoneKind.Sand, cat.X, cat.Y);
                bool isRunning = cat.Mode == CatMode.Running && play.TimeScale >= 1f && isOnSand == wasOnSand;
                run = isRunning ? run + Vector2.Distance(feet, last) : 0f;
                last = feet;
                wasOnSand = isOnSand;
                if (run > StepRun && !isOnSand) seen.TryAdd("Step" + course, frame);
            }

            Stroke stroke = play.Session.Stroke;
            if (stroke.Outcome != BallEnd.Stopped) return seen;
            if (stroke.CatAt(stroke.LastTick).Mode == CatMode.Napping) seen.TryAdd("SunStretch", frame);
            if (play.Field.IsOn(ZoneKind.Sand, stroke.Ball.X, stroke.Ball.Y)) seen.TryAdd("SandDig", frame);
            return seen;
        }
    }
}
#endif
