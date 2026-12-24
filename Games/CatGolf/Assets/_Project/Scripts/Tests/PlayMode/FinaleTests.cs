#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>넣은 뒤의 몇 초 (허브 §12): 서두르는 손은 곧장 넘어가고, 새 공과 부칙은 차례로 말하고, 코스의 끝에는 가락이 하나만 나고, 흔들림 줄이기는 그림을 세운다.</summary>
    public sealed class FinaleTests : HoleSceneTestBase
    {
        private const int CourseEnd = 9;

        private readonly List<(string Clip, float At)> _played = new List<(string, float)>();

        [UnityTest]
        public IEnumerator Holed_TappedTwiceAtOnce_IsOnTheNextHoleWithinASecond()
        {
            yield return LoadHole(HoleNumbers.First);
            var band = Object.FindAnyObjectByType<ResultBand>();
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            yield return null;
            float holed = Time.time;
            yield return Pull(Vector2.zero);
            Assert.IsFalse(band.IsShown, "덮치던 손가락은 결과를 부르지 않는다");
            yield return new WaitForSeconds(0.32f);
            yield return Pull(Vector2.zero);
            Assert.IsTrue(band.IsShown && band.IsSettled, "첫 누름이 띠와 도장을 끝까지 보인다");
            Assert.AreEqual(HoleNumbers.First, Game.HoleNumber);
            yield return Pull(Vector2.zero);
            Assert.AreEqual(HoleNumbers.First + 1, Game.HoleNumber);
            Assert.AreEqual(0, Play.Session.Strokes);
            Assert.Less(Time.time - holed, 1f);
        }

        [UnityTest]
        public IEnumerator News_ABallAndARule_ComeOneAfterTheOther()
        {
            yield return FinishTheCourse();
            float ball = TimeOf("News_Ball");
            float rule = TimeOf("News_Rule");
            Assert.Greater(rule - ball, 0.85f, "공이 먼저이고 소리가 겹치지 않는다");
            Assert.Less(rule - ball, 1.3f);
            Assert.Greater(ball, TimeOf("Stamp_"), "도장이 먼저다");
        }

        [UnityTest]
        public IEnumerator CourseEnd_NotInOneStroke_HasItsOwnJingleOnly()
        {
            yield return FinishTheCourse();
            Assert.Greater(Play.Session.Strokes, 1, "전제: 두 타부터인 홀이다");
            TimeOf("Jingle_Course");
            Assert.IsFalse(_played.Exists(sound => sound.Clip.Contains("Jingle_Ace")));
        }

        [UnityTest]
        public IEnumerator Story_MovesByItself_ButStandsStillWithReduceShake([Values(false, true)] bool isReduced)
        {
            Services.Get<DeviceSettings>().SetReduceShake(isReduced);
            yield return LoadHole(HoleNumbers.First);
            var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
            story.Show(StoryPage.AfterAlley);
            StoryLife[] lives = Object.FindObjectsByType<StoryLife>();
            Assert.AreEqual(1, lives.Length, "보이는 그림의 것만 움직인다");
            Transform wand = lives[0].transform.Find("Story_Wand");
            float most = 0f;
            for (float until = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < until;)
            {
                yield return null;
                most = Mathf.Max(most, Quaternion.Angle(Quaternion.identity, wand.localRotation));
            }

            if (isReduced) Assert.AreEqual(0f, most);
            else Assert.Greater(most, 0.5f);
            yield return PassStory();
        }

        [UnityTest]
        public IEnumerator SixHundredFrames_InTheTitle_AllocateNothing()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return new WaitForSeconds(3f);
            var probe = new GameObject("Probe").AddComponent<FrameAllocations>();

            // 재는 물체를 만든 프레임의 할당은 게임의 것이 아니다
            for (int i = 0; i < 3; i++) yield return null;
            probe.IsOn = true;
            while (probe.Frames < 600) yield return null;
            TestContext.WriteLine(probe.Report);
            Assert.AreEqual(0, probe.Count, probe.Report);
        }

        [UnityTest]
        public IEnumerator Volumes_AtZero_KeepEverySourceSilent()
        {
            Services.Get<DeviceSettings>().SetMusicVolume(0f);
            Services.Get<DeviceSettings>().SetSfxVolume(0f);
            yield return LoadHole(HoleNumbers.First);
            _played.Clear();
            Services.Get<SoundPlayer>().Played += OnPlayed;
            Assert.IsTrue(HoleReplay.Run(Play.Session, HoleBot.Solve(Play)));
            float loudest = 0f;
            for (float until = Time.time + 3f; Time.time < until;)
            {
                yield return null;
                foreach (AudioSource source in Object.FindObjectsByType<AudioSource>()) loudest = Mathf.Max(loudest, source.isPlaying ? source.volume : 0f);
            }

            Services.Get<SoundPlayer>().Played -= OnPlayed;
            CollectionAssert.IsNotEmpty(_played, "전제: 소리를 부르기는 했다");
            Assert.AreEqual(0f, loudest);
        }

        // 거실의 마지막 홀을 넣어 공과 부칙을 한꺼번에 얻는다
        private IEnumerator FinishTheCourse()
        {
            var course = Services.Get<CourseProgress>();
            for (int number = HoleNumbers.First; number < CourseEnd; number++) course.SetMark(number, new HoleMark(2, false, true, false));

            // 처음 물에 빠진 부칙은 다음에 넣는 홀에서 함께 나온다
            yield return LoadHole(CourseEnd + 1);
            yield return Pull(PullFor(90.0, 4.5));
            yield return WaitUntil(() => !Play.Session.IsRolling, "물에 빠지기");
            Game.Open(CourseEnd);
            yield return null;
            _played.Clear();
            Services.Get<SoundPlayer>().Played += OnPlayed;
            Assert.IsTrue(HoleReplay.Run(Play.Session, HoleBot.Solve(Play)));
            yield return new WaitForSeconds(6f);
            Services.Get<SoundPlayer>().Played -= OnPlayed;
            CollectionAssert.IsNotEmpty(Game.News.Balls);
            CollectionAssert.IsNotEmpty(Game.News.Extras);
        }

        private void OnPlayed(SoundCue cue, AudioClip clip, float volume, float pitch)
        {
            _played.Add((clip.name, Time.realtimeSinceStartup));
        }

        private float TimeOf(string clip)
        {
            int index = _played.FindIndex(sound => sound.Clip.Contains(clip));
            Assert.GreaterOrEqual(index, 0, clip + " 이 나지 않았다: " + string.Join(", ", _played));
            return _played[index].At;
        }
    }
}
#endif
