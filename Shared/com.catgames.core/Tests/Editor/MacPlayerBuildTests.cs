using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>맥 빌드 절차가 받는 인자. 빌드 자체는 게임의 맥 빌드로 본다.</summary>
    public sealed class MacPlayerBuildTests
    {
        [Test]
        public void Build_WithoutScenesOrOutput_ThrowsBeforeTouchingSettings()
        {
            var window = new Vector2Int(PlayerSettings.defaultScreenWidth + 1, PlayerSettings.defaultScreenHeight + 1);
            FullScreenMode mode = PlayerSettings.fullScreenMode;

            Assert.Throws<ArgumentException>(() => MacPlayerBuild.Build("Builds/Mac/None.app", new string[0], window));
            Assert.Throws<ArgumentException>(() => MacPlayerBuild.Build(string.Empty, new[] { "Assets/Scene.unity" }, window));

            Assert.AreEqual(window.x - 1, PlayerSettings.defaultScreenWidth);
            Assert.AreEqual(window.y - 1, PlayerSettings.defaultScreenHeight);
            Assert.AreEqual(mode, PlayerSettings.fullScreenMode);
        }
    }
}
