#if UNITY_EDITOR
using Unity.Profiling;
using UnityEngine;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>프레임마다 그린 횟수를 보고 가장 많은 것을 남긴다. 세는 법은 PerformanceTests 와 같다: 묶인 것은 한 번이다.</summary>
    internal sealed class DrawWatch : MonoBehaviour
    {
        private ProfilerRecorder _setPasses;
        private ProfilerRecorder _plain;
        private ProfilerRecorder _batched;

        public long MostSetPasses { get; private set; }
        public long MostDraws { get; private set; }

        private void OnEnable()
        {
            _setPasses = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _plain = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Standard Draw Calls Count");
            _batched = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SRP Batcher Draw Calls Count");
        }

        private void OnDisable()
        {
            _setPasses.Dispose();
            _plain.Dispose();
            _batched.Dispose();
        }

        private void Update()
        {
            MostSetPasses = System.Math.Max(MostSetPasses, _setPasses.LastValue);
            MostDraws = System.Math.Max(MostDraws, _plain.LastValue + _batched.LastValue);
        }
    }
}
#endif
