#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>CATPOOL_CAPTURE_DIR 를 주면 화면을 그림으로 남긴다. 사람이 눈으로 보는 것이라 값을 단언하지 않는다.</summary>
    public sealed class ScreenCaptureTests : SceneTestBase
    {
        private const string DirVariable = "CATPOOL_CAPTURE_DIR";

        private PhoneScreen _phone;

        [TearDown]
        public void ReleasePhone()
        {
            _phone?.Release();
            _phone = null;
        }

        [UnityTest]
        public IEnumerator Capture_EveryScreen_OnEveryAspect(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(folder);
            ColdStart(language);
            _phone = PhoneScreen.Of(size.x, size.y);
            foreach (string scene in new[] { SceneNames.Title, SceneNames.Game })
            {
                yield return OpenScene(scene);
                _phone.Attach();
                yield return null;
                _phone.Fit();
                yield return null;
                _phone.SavePng(Path.Combine(folder, scene + "_" + size.x + "x" + size.y + "_" + language + ".png"));
            }
        }
    }
}
#endif
