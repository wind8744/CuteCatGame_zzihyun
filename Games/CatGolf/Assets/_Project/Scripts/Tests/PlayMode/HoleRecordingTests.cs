#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Core.TestSupport;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 엔진이 섞은 그대로 녹음하고, 일어난 일과 난 소리를 때와 함께 적는다: 한 홀 (당기고, 톡, 벽, 느려지는 동안, 치기, 컵, 도장), 그리고 코스를 섞은 아홉 홀과 이야기와 엔딩을 이은 한 판.
    /// 환경 변수 CATGOLF_SOUND_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class HoleRecordingTests : HoleSceneTestBase
    {
        private const string DirVariable = "CATGOLF_SOUND_DIR";
        private const int Tries = 8;
        private const float WideEnough = 15f;
        private const float PounceLength = 12f;

        private const int StoryAfter = 7;
        private const int LongestWait = 120;
        private const float QuietTime = 0.4f;

        private readonly StringBuilder _log = new StringBuilder();
        private EngineRecorder _recorder;
        private string _logPath;

        // 코스를 섞은 아홉 홀과 그 홀의 공. 공은 코스를 마칠수록 늘므로 얻는 차례를 따른다. 거실의 세 홀 뒤에 거실의 끝과 이야기가 온다.
        private static (int Number, BallKind Ball)[] Session => new[]
        {
            (2, BallKind.Bell), (4, BallKind.Yarn), (7, BallKind.PingPong), (11, BallKind.Walnut), (16, BallKind.Tomato), (20, BallKind.Foil), (25, BallKind.Acorn), (29, BallKind.BottleCap), (34, BallKind.Snowball),
        };

        [UnityTest]
        public IEnumerator Record_AHole_FromPullToStamp([Values(2, 7)] int number)
        {
            string folder = Folder();
            yield return LoadHole(number);
            StartRecording(folder, "hole" + number);
            try
            {
                yield return Run(1.5f);
                yield return PlayHole(number);
                yield return Run(3.5f);
            }
            finally
            {
                Finish();
            }

            Assert.IsTrue(Play.Session.IsHoled);
        }

        /// <summary>한 번에 이어 듣는 것: 코스를 섞은 아홉 홀, 코스 사이의 그림 하나, 엔딩과 크레딧, 타이틀. 화면은 모두 게임이 스스로 넘긴다.</summary>
        [UnityTest]
        [Timeout(1_200_000)]
        public IEnumerator Record_ASession_WithAStoryAndTheEnding()
        {
            string folder = Folder();
            var course = Services.Get<CourseProgress>();
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                // 그림은 다음 코스의 첫 홀을 아직 못 넣었을 때만 뜬다
                bool isPlayed = Array.FindIndex(Session, one => one.Number == number) >= 0;
                if (!isPlayed && number != HoleNumbers.CourseLength + 1) course.SetMark(number, new HoleMark(1, false, true, true));
            }

            yield return LoadHole(Session[0].Number);
            StartRecording(folder, "play");
            try
            {
                foreach ((int number, BallKind ball) in Session)
                {
                    Write("== 홀 " + number + " " + ball, 0f, 0f);
                    Assert.IsTrue(Services.Get<BallChoice>().ChooseBall(ball), ball.ToString());
                    Game.Open(number);
                    yield return Run(1.6f);
                    yield return PlayHole(number);
                    Assert.IsTrue(Play.Session.IsHoled, "못 넣은 홀 " + number);
                    yield return Run(5f);
                    if (number != StoryAfter) continue;
                    yield return FinishTheCourse(HoleNumbers.CourseLength);
                    Write("== 이야기 (거실 뒤)", 0f, 0f);
                    var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
                    for (int i = 0; i < LongestWait && !story.IsShown; i++) yield return _recorder.NextFrame();
                    Assert.IsTrue(story.IsShown, "이야기가 뜨지 않는다");
                    while (story.isActiveAndEnabled) yield return _recorder.NextFrame();
                    yield return Run(1.5f);
                    course.SetMark(HoleNumbers.CourseLength + 1, new HoleMark(1, false, true, true));
                }

                yield return FinishTheCourse(HoleNumbers.Last);
                Write("== 엔딩", 0f, 0f);
                yield return PlayEnding();
                Write("== 타이틀", 0f, 0f);
                yield return Run(7f);
            }
            finally
            {
                Finish();
            }
        }

        [TearDown]
        public void StopRecording()
        {
            _recorder?.Dispose();
            _recorder = null;
        }

        private static string Folder()
        {
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(folder);
            return folder;
        }

        private void StartRecording(string folder, string name)
        {
            _log.Clear().Append("초\t일이나 소리\t크기\t높이\n");
            _logPath = Path.Combine(folder, name + ".tsv");
            _recorder = new EngineRecorder(Path.Combine(folder, name + ".wav"));
            Services.Get<SoundPlayer>().Played += OnPlayed;
            Runner.Happened += OnHappened;
        }

        private void Finish()
        {
            Services.Get<SoundPlayer>().Played -= OnPlayed;
            if (Runner != null) Runner.Happened -= OnHappened;
            File.WriteAllText(_logPath, _log.ToString());
        }

        private void OnPlayed(SoundCue cue, AudioClip clip, float volume, float pitch)
        {
            Write("  " + clip.name, volume, pitch);
        }

        private void OnHappened(GolfMoment moment)
        {
            Write("* " + moment.Kind, moment.Power, 0f);
        }

        private void Write(string what, float volume, float pitch)
        {
            _log.Append(_recorder.Seconds.ToString("0.000")).Append('\t').Append(what).Append('\t').Append(volume.ToString("0.00")).Append('\t').Append(pitch.ToString("0.00")).Append('\n');
        }

        private IEnumerator PlayHole(int number)
        {
            (double degrees, double range) = HoleBot.RouteOf(number);
            Vector2 shot = PullFor(degrees, range);
            var bot = new HoleBot();
            for (int i = 0; i < Tries && !Play.Session.IsHoled; i++)
            {
                if (i > 0) Runner.Restart();
                yield return Drag(Vector2.zero, shot, 0.8f);
                yield return Finger(TouchPhase.Ended, shot);
                yield return Finger(TouchPhase.Began, Vector2.zero);
                float width = i < Tries / 2 ? WideEnough : 1f;
                while (Play.Session.IsRolling && !(bot.TryFind(Play) && bot.Width >= width)) yield return _recorder.NextFrame();
                Vector2 aim = -Toward(bot.Degrees) * PounceLength;
                yield return Finger(TouchPhase.Moved, aim);
                yield return Finger(TouchPhase.Ended, aim);
                while (Play.Session.IsRolling) yield return _recorder.NextFrame();
            }
        }

        // 코스의 마지막 홀은 풀이로 곧장 넣고, 결과를 다 본 뒤 눌러서 넘어간다. 마무리 가락과 다음 화면으로 가는 자리를 듣는다.
        private IEnumerator FinishTheCourse(int number)
        {
            Write("== 코스의 끝 " + number, 0f, 0f);
            Game.Open(number);
            yield return Run(1f);

            // 풀이는 한 프레임에 다 굴러 소리가 한꺼번에 난다. 게임에서는 없는 일이라 그 소리만 죽인다.
            var settings = Services.Get<DeviceSettings>();
            float volume = settings.SfxVolume;
            settings.SetSfxVolume(0f);
            Assert.IsTrue(HoleReplay.Run(Play.Session, HoleBot.Solve(Play)));
            yield return Run(QuietTime);
            settings.SetSfxVolume(volume);
            yield return Run(6f);
            yield return Finger(TouchPhase.Began, Vector2.zero);
            yield return Finger(TouchPhase.Ended, Vector2.zero);
        }

        // 굴러온 공을 잠깐 두었다가 친다
        private IEnumerator PlayEnding()
        {
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            Vector2 middle = PixelOf(ending.gameObject);
            for (int page = -1; page < CreditsSheet.PageCount; page++)
            {
                while (!ending.IsWaiting || (page >= 0 && ending.CreditsPage != page)) yield return _recorder.NextFrame();
                Write("== " + (page < 0 ? "칠 때를 기다린다" : "크레딧 " + (page + 1)), 0f, 0f);
                yield return Run(2f);
                yield return FingerAt(TouchPhase.Began, middle);
                yield return FingerAt(TouchPhase.Ended, middle);
            }

            var flow = Services.Get<ISceneFlow>();
            while (flow.CurrentScene != SceneNames.Title || flow.IsLoading) yield return _recorder.NextFrame();
        }

        private IEnumerator Run(float seconds)
        {
            float end = _recorder.Seconds + seconds;
            while (_recorder.Seconds < end) yield return _recorder.NextFrame();
        }

        private IEnumerator Drag(Vector2 from, Vector2 to, float seconds)
        {
            yield return Finger(TouchPhase.Began, from);
            int frames = Mathf.CeilToInt(seconds * 60f);
            for (int i = 1; i <= frames; i++) yield return Finger(TouchPhase.Moved, Vector2.Lerp(from, to, i / (float)frames));
        }

        private IEnumerator Finger(TouchPhase phase, Vector2 offset)
        {
            yield return FingerAt(phase, Middle + offset * Runner.PixelsPerMillimeter);
        }

        private IEnumerator FingerAt(TouchPhase phase, Vector2 pixel)
        {
            InputSystem.QueueStateEvent(Screen, new TouchState { touchId = First, phase = phase, position = pixel });
            yield return _recorder.NextFrame();
        }
    }
}
#endif
