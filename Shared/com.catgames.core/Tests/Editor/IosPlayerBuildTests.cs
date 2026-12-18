using System;
using UnityEditor;
using CatGames.Core.Editor;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>iOS 빌드 절차가 받는 인자. 빌드 자체는 게임의 시뮬레이터 빌드로 본다 (ios-sim-check).</summary>
    public sealed class IosPlayerBuildTests
    {
        private const string Scene = "Assets/Scene.unity";

        [Test]
        public void Validate_WithSceneAndOutput_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => IosPlayerBuild.Validate(IosPlayerBuild.SimulatorOutput, new[] { Scene }));
        }

        [Test]
        public void Build_WithoutScenes_ThrowsBeforeTouchingSettings()
        {
            iOSSdkVersion sdk = PlayerSettings.iOS.sdkVersion;
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;

            Assert.Throws<ArgumentException>(() => IosPlayerBuild.Build(iOSSdkVersion.SimulatorSDK, IosPlayerBuild.SimulatorOutput, new string[0]));
            Assert.Throws<ArgumentException>(() => IosPlayerBuild.Build(iOSSdkVersion.SimulatorSDK, IosPlayerBuild.SimulatorOutput, null));
            Assert.Throws<ArgumentException>(() => IosPlayerBuild.Build(iOSSdkVersion.SimulatorSDK, string.Empty, new[] { Scene }));
            Assert.Throws<ArgumentException>(() => IosPlayerBuild.Build(iOSSdkVersion.SimulatorSDK, IosPlayerBuild.SimulatorOutput, new[] { Scene, null }));

            Assert.AreEqual(sdk, PlayerSettings.iOS.sdkVersion, "던지기 전에 SDK 를 바꿨다");
            Assert.AreEqual(target, EditorUserBuildSettings.activeBuildTarget, "던지기 전에 활성 플랫폼을 바꿨다");
        }
    }
}
