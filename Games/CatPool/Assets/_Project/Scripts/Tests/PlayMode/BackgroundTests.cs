#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>앱을 뒤로 보냈다 온다 (M1 §4). 배치 모드에는 그 알림이 없어 넣어 준다.</summary>
    public sealed class BackgroundTests : MatchTestBase
    {
        /// <summary>때마다 뒤로 보냈다 온 판이 그냥 친 판과 샷과 자리마다 같다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator SentBack_InEveryStage_GoesOnAsTheSameMatch([Values] bool isDuo)
        {
            const ulong Seed = 5;
            var whole = new List<ulong>();
            yield return Open();
            yield return PlayOn(whole, () => false);
            FreshStart(SystemLanguage.English);
            yield return Open();
            var states = new List<ulong>();
            PlayStage last = PlayStage.Over;
            var stages = new HashSet<PlayStage>();
            PoolBot mind = MindOf(Play);
            while (Play.Stage != PlayStage.Over)
            {
                yield return PlayOn(states, () => Play.Stage != last && Play.StageTime > 0.1, mind);
                last = Play.Stage;
                stages.Add(last);
                ulong before = Play.Match.Fingerprint();
                Send(true);
                Send(false);
                Assert.AreEqual((last, before), (Play.Stage, Play.Match.Fingerprint()));
                Assert.IsNull(GameObject.Find("ResumeButton"), "쫓기는 것이 없으니 바로 이어진다");
            }

            CollectionAssert.AreEqual(whole, states);
            CollectionAssert.IsSubsetOf(isDuo ? new[] { PlayStage.Pass, PlayStage.Roll, PlayStage.Seat } : new[] { PlayStage.Roll, PlayStage.RivalAim, PlayStage.RivalSeat, PlayStage.Seat }, stages);

            IEnumerator Open() => isDuo ? OpenDuo(9, Seed) : OpenMatch(9, Seed);
        }

        /// <summary>당기다가, 자리를 누르다가 전화가 온다: 손가락이 사라져도 치지도 앉지도 않고, 판은 저장돼 있다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Call_WhileTheFingerIsDown_DecidesNothing([Values] bool isDuo)
        {
            if (isDuo) yield return OpenDuo(9);
            else yield return OpenMatch(9);
            if (isDuo)
            {
                yield return WaitForStage(PlayStage.Pass);
                yield return TakeThePhone();
            }

            yield return WaitForStage(PlayStage.Aim);
            yield return Pull(0.7);
            Send(true);
            Assert.IsTrue(File.Exists(SaveFile));
            Send(false);
            yield return Touch(TouchPhase.Ended, PullPixel(0.7));
            yield return null;
            Assert.AreEqual((PlayStage.Aim, 0), (Play.Stage, Play.Match.ShotCount));
            Assert.IsFalse(Table.Hand.IsPulling);
            yield return Pull(0.1);
            yield return LetGo(0.1);
            yield return WaitForStage(PlayStage.Seat);
            int seat = Play.SeatOf(Play.Turn);
            int side = Play.Turn;
            yield return Touch(TouchPhase.Began, SeatPixel(5));
            Assert.AreEqual(5, Play.HeldSeat);
            Send(true);
            Send(false);
            yield return Touch(TouchPhase.Ended, SeatPixel(5));
            yield return null;
            Assert.AreEqual((PlayStage.Seat, seat, PoolMatch.NoSeat), (Play.Stage, Play.SeatOf(side), Play.HeldSeat));
        }

        private static void Send(bool isPaused)
        {
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>()) behaviour.SendMessage("OnApplicationPause", isPaused, SendMessageOptions.DontRequireReceiver);
        }
    }
}
#endif
