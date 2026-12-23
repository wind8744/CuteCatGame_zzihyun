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
using CatGames.CatGolf.Play;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.TestSupport;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 한 홀을 엔진이 섞은 그대로 녹음하고, 일어난 일과 난 소리를 때와 함께 적는다: 당기고, 톡, 벽, 느려지는 동안, 치기, 컵, 도장.
    /// 환경 변수 CATGOLF_SOUND_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class HoleRecordingTests : HoleSceneTestBase
    {
        private const string DirVariable = "CATGOLF_SOUND_DIR";
        private const int Tries = 8;
        private const float WideEnough = 15f;
        private const float PounceLength = 12f;

        private EngineRecorder _recorder;

        [UnityTest]
        public IEnumerator Record_AHole_FromPullToStamp([Values(2, 7)] int number)
        {
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(folder);
            yield return LoadHole(number);
            var log = new StringBuilder("초\t일이나 소리\t크기\t높이\n");
            _recorder = new EngineRecorder(Path.Combine(folder, "hole" + number + ".wav"));
            Action<SoundCue, AudioClip, float, float> hear = (_, clip, volume, pitch) => Write(log, "  " + clip.name, volume, pitch);
            Action<GolfMoment> see = moment => Write(log, "* " + moment.Kind, moment.Power, 0f);
            Services.Get<SoundPlayer>().Played += hear;
            Runner.Happened += see;
            try
            {
                yield return Run(1.5f);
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

                yield return Run(3.5f);
            }
            finally
            {
                Services.Get<SoundPlayer>().Played -= hear;
                Runner.Happened -= see;
                File.WriteAllText(Path.Combine(folder, "hole" + number + ".tsv"), log.ToString());
            }

            Assert.IsTrue(Play.Session.IsHoled);
        }

        [TearDown]
        public void StopRecording()
        {
            _recorder?.Dispose();
            _recorder = null;
        }

        private void Write(StringBuilder log, string what, float volume, float pitch)
        {
            log.Append(_recorder.Seconds.ToString("0.000")).Append('\t').Append(what).Append('\t').Append(volume.ToString("0.00")).Append('\t').Append(pitch.ToString("0.00")).Append('\n');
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
            InputSystem.QueueStateEvent(Screen, new TouchState { touchId = First, phase = phase, position = Middle + offset * Runner.PixelsPerMillimeter });
            yield return _recorder.NextFrame();
        }
    }
}
#endif
