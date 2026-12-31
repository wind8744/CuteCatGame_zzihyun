#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.Core;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>칠판의 까닭이 읽을 만큼 서 있나 (M1 S8b): 상대의 줄이 1 초쯤 비치고 사라진다는 처음 하는 사람의 말이 있었다. 빨리 감아도 같다.</summary>
    public sealed class BoardReadingTests : SoundTestBase
    {
        private const float Frame = 1f / 60f;

        // 내 차례가 온 까닭의 줄. 내가 겨누기 시작해도 남는다.
        private const float LeastReason = 2.9f;

        // "저쪽이 한 번 더 친다" 는 그 샷이 멎거나 다음 까닭이 올 때까지만 참이다
        private const float LeastAgain = 1.5f;
        private const float LeastAgainFast = 0.5f;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RivalLines_StayLongEnoughToRead([Values(false, true)] bool isFast)
        {
            string[] reasons = { "BoardRivalTurnSpent", "BoardRivalAgainLost" };
            const string Again = "BoardRivalAgain";
            var shown = new Dictionary<string, List<float>>();
            for (ulong seed = 0; seed < 60 && !(reasons.All(shown.ContainsKey) && shown.ContainsKey(Again) && shown[Again].Count > 5); seed++)
            {
                FreshStart(SystemLanguage.Korean);
                Services.Get<PoolSettings>().SetAlwaysFast(isFast);
                yield return OpenMatch(seed % 2 == 0 ? 11 : 3, 60 + seed);
                PoolBot mind = MindOf(Play);
                string line = null;
                float seconds = 0f;
                while (Play.Stage != PlayStage.Over)
                {
                    // 사람은 내 차례가 와도 바로 치지 않는다
                    const double Thinking = 4.0;
                    if (Play.StageTime > Thinking || Play.Stage == PlayStage.Seat) Act(mind);
                    yield return null;
                    string now = reasons.Append(Again).FirstOrDefault(IsShown);
                    if (now == line)
                    {
                        seconds += Frame;
                        continue;
                    }

                    if (line != null)
                    {
                        if (!shown.TryGetValue(line, out List<float> times)) shown.Add(line, times = new List<float>());
                        times.Add(seconds);
                    }

                    Assert.IsFalse(now == Again && Play.Stage == PlayStage.Aim, "내 차례에 저쪽이 한 번 더 친다고 적혀 있다");
                    line = now;
                    seconds = Frame;
                }
            }

            foreach (KeyValuePair<string, List<float>> one in shown) TestContext.WriteLine($"빨리 감기 {isFast}, {one.Key}: {one.Value.Count}번, 가장 짧게 {one.Value.Min():F2} 초, 평균 {one.Value.Average():F2}");
            foreach (string reason in reasons) Assert.GreaterOrEqual(shown[reason].Min(), LeastReason, reason);
            Assert.GreaterOrEqual(shown[Again].Min(), isFast ? LeastAgainFast : LeastAgain, Again);
        }
    }
}
#endif
