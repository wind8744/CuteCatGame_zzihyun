using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatGames.CatVillage.Tests
{
    internal static class PlayModeTestHelpers
    {
        public const float TimeoutSeconds = 15f;

        /// <summary>조건이 참이 될 때까지 프레임을 넘긴다. 실제 시간 기준으로 제한 시간을 넘기면 실패한다.</summary>
        public static IEnumerator WaitUntil(System.Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail("제한 시간 안에 조건이 만족되지 않았다: " + description);
                }

                yield return null;
            }
        }

        public static IEnumerator WaitForActiveScene(string sceneName)
        {
            return WaitUntil(() => SceneManager.GetActiveScene().name == sceneName, "활성 씬이 " + sceneName);
        }
    }
}
