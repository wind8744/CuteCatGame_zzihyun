#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>표의 소리 하나하나가 진짜 씬에서 정말 나는지 듣는다 (허브 §14). 재생기를 바로 부르지 않는다: 톡을 치고, 넣고, 책장을 넘기고, 엔딩을 본다.</summary>
    public sealed class SoundCoverageTests : HoleSceneTestBase
    {
        private const float Settled = 0.45f;
        private const int CourseEnd = 9;
        private const int SandHole = 12;

        // 장치가 하나라도 있는 홀과 코스마다의 벽을 고루 지난다. 앞에서부터 찾고, 다 찾으면 뒤의 홀은 열지 않는다.
        private static int[] Holes => new[] { 1, 2, 3, 4, 6, 7, 9, 10, 11, 12, 13, 15, 16, 19, 20, 21, 22, 24, 25, 26, 28, 29, 30, 31, 33, 34, 35, 36 };

        private readonly HashSet<GolfSoundId> _heard = new HashSet<GolfSoundId>();
        private readonly Dictionary<SoundCue, GolfSoundId> _names = new Dictionary<SoundCue, GolfSoundId>();

        private static CourseProgress Course => Services.Get<CourseProgress>();
        private static GameFlow Flow => Services.Get<GameFlow>();

        [UnityTest]
        [Timeout(900_000)]
        public IEnumerator EveryCue_IsHeardInTheRealScenes()
        {
            var set = Load<SoundSetAsset>();
            foreach (GolfSoundId id in Enum.GetValues(typeof(GolfSoundId))) _names.Add(set.Get(id), id);
            yield return LoadHole(HoleNumbers.First);
            Services.Get<SoundPlayer>().Played += OnPlayed;

            yield return PlayMoments();
            yield return RunOnSand();
            yield return HitLowThings();
            yield return FinishHoles();
            yield return PlayBalls();
            yield return ShowStories();
            yield return VisitTitle();
            yield return ShowEnding();

            Services.Get<SoundPlayer>().Played -= OnPlayed;
            GolfSoundId[] silent = _names.Values.Where(id => !_heard.Contains(id)).ToArray();
            Assert.IsEmpty(silent, "한 번도 나지 않은 소리: " + string.Join(", ", silent));
        }

        // 구르고, 부딪고, 빠지고, 잡는 소리 전부
        private IEnumerator PlayMoments()
        {
            var wanted = new HashSet<string>
            {
                "Wall1", "Low1", "Rim2", "Wall2", "Rim3", "Wall3", "Rim4", "Wall4", "Step1", "Step2", "Step3", "Step4", "RollFoil", "SandDig", "SunStretch",
            };
            foreach (MomentKind kind in Enum.GetValues(typeof(MomentKind))) wanted.Add(kind.ToString());
            wanted.Remove(nameof(MomentKind.AimTicked));
            wanted.Remove(nameof(MomentKind.Restarted));
            List<HoleScript> scripts = HoleScript.Find(Holes, ReadHole, Play.Field.Tuning, Load<FeelSettingsAsset>(), wanted);
            Assert.IsEmpty(wanted, "전제: 어느 홀에서도 나지 않는 일이 있다: " + string.Join(", ", wanted));

            // 당기는 눈금과 톡의 세 세기
            foreach (float pull in new[] { 6f, 14f, 23f })
            {
                yield return Pull(new Vector2(0f, -pull));
                yield return new WaitForSeconds(0.3f);
                Runner.Restart();
                yield return null;
            }

            foreach (HoleScript script in scripts)
            {
                TestContext.WriteLine(script.ToString());
                if (Game.HoleNumber != script.Number) Game.Open(script.Number);
                else Runner.Restart();
                yield return null;
                script.Tap(Play);
                while (Play.Session.IsRolling)
                {
                    yield return null;
                    script.Step(Play);
                }

                // 뒤늦게 나는 소리와 모래 파기까지
                yield return new WaitForSeconds(0.8f);
            }
        }

        // 모래에서는 공이 곧 서서 고양이도 1 u 를 다 달리지 못한다. 풀밭에서 달려온 거리와 이어 세니 세기를 바꾸어 치다 보면 모래 위에서 한 번 난다.
        private IEnumerator RunOnSand()
        {
            Game.Open(SandHole);
            yield return null;
            for (float range = 5f; range <= 10f && !_heard.Contains(GolfSoundId.StepSand); range += 0.5f)
            {
                Runner.Restart();
                yield return null;
                yield return Pull(PullFor(90.0, range));
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Assert.IsTrue(_heard.Contains(GolfSoundId.StepSand), "모래 위의 발소리");
        }

        // 거실 밖의 홀에는 아직 낮은 것이 없다. 코스마다의 벽돌과 통나무는 낮은 것 하나만 둔 방을 그 코스의 이름으로 열어 듣는다.
        private IEnumerator HitLowThings()
        {
            HoleData room = HoleText.Parse("size 9 9 / par 2 / tee 0 1.5 / cup 3 8 / wall high -3.8 0.4 3.8 0.4 3.8 8.6 -3.8 8.6 close / wall low -3 4 3 4");
            for (int course = 1; course < HoleNumbers.Last / HoleNumbers.CourseLength; course++)
            {
                int number = course * HoleNumbers.CourseLength + 1;
                Game.Open(number);
                Runner.Open(room, false);
                Object.FindAnyObjectByType<HoleAudio>().Open(number);
                yield return null;
                yield return Pull(PullFor(90.0, 7.0));
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Game.Open(HoleNumbers.First);
            yield return null;
        }

        // 도장, 마무리 가락, 새 소식
        private IEnumerator FinishHoles()
        {
            foreach (int number in new[] { HoleNumbers.First, CourseEnd })
            {
                for (int i = HoleNumbers.First + 1; i < number; i++) Course.SetMark(i, new HoleMark(1, false, true, true));
                Game.Open(number);
                yield return null;
                Assert.IsTrue(HoleReplay.Run(Play.Session, HoleBot.Solve(Play)));
                var band = Object.FindAnyObjectByType<ResultBand>();
                yield return WaitUntil(() => band.IsSettled, "도장");
                yield return new WaitForSeconds(4.5f);
            }
        }

        // 열두 공의 고리와 컵
        private IEnumerator PlayBalls()
        {
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++) Course.SetMark(number, new HoleMark(1, false, true, true));
            Course.SeeEnding();
            foreach (BallKind ball in Enum.GetValues(typeof(BallKind)))
            {
                Assert.IsTrue(Services.Get<BallChoice>().ChooseBall(ball), ball.ToString());
                Game.Open(HoleNumbers.First);
                yield return null;
                HoleData hole = Play.Field.Hole;
                double degrees = Mathf.Atan2((float)(hole.CupY - hole.TeeY), (float)(hole.CupX - hole.TeeX)) * Mathf.Rad2Deg;
                yield return Pull(PullFor(degrees, 7.0));
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
                yield return null;
                yield return null;
            }

            Services.Get<BallChoice>().ChooseBall(BallKind.Bell);
        }

        private IEnumerator ShowStories()
        {
            var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
            foreach (StoryPage page in Enum.GetValues(typeof(StoryPage)))
            {
                story.Show(page);
                yield return new WaitForSeconds(0.5f);
            }

            yield return PassStory();
        }

        // 오늘의 홀이 열린 소식, 책장, 창을 여닫기, 오늘의 홀을 하고 돌아와 찍는 발자국
        private IEnumerator VisitTitle()
        {
            Flow.GoToTitle();
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return new WaitForSeconds(2f);
            yield return TapButton("BookButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("TabLiving");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("BookNextButton");
            yield return new WaitForSeconds(Settled);
            yield return TapButton("BookCloseButton");
            yield return new WaitForSeconds(Settled);

            Assert.IsTrue(Flow.TryStartDaily());
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return FindHole();
            Assert.IsTrue(HoleReplay.Run(Play.Session, HoleBot.Solve(Play)));
            var band = Object.FindAnyObjectByType<ResultBand>();
            yield return WaitUntil(() => band.IsSettled, "발자국");
            yield return TapButton("NextButton");
            yield return WaitUntil(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && !Services.Get<ISceneFlow>().IsLoading, "타이틀");
            yield return new WaitForSeconds(1.5f);
        }

        private IEnumerator ShowEnding()
        {
            Assert.IsTrue(Flow.TryReplayEnding());
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return null;
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            Vector2 middle = PixelOf(ending.gameObject);
            for (int page = 0; page <= CreditsSheet.PageCount; page++)
            {
                int wanted = page - 1;
                yield return WaitUntil(() => ending.IsWaiting && (wanted < 0 || ending.CreditsPage == wanted), "엔딩 " + page);
                yield return TouchAt(Second, TouchPhase.Began, middle);
                yield return TouchAt(Second, TouchPhase.Ended, middle);
            }

            yield return WaitUntil(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && !Services.Get<ISceneFlow>().IsLoading, "타이틀");
        }

        private HoleData ReadHole(int number)
        {
            Game.Open(number);
            return Play.Field.Hole;
        }

        private void OnPlayed(SoundCue cue, AudioClip clip, float volume, float pitch)
        {
            if (_names.TryGetValue(cue, out GolfSoundId id)) _heard.Add(id);
        }

        private static T Load<T>() where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:" + typeof(T).Name)[0]));
        }
    }
}
#endif
