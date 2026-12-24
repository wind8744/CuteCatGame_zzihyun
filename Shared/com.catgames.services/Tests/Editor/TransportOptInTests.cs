using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>
    /// 전송 어셈블리 (CatGames.Net.Transport) 는 Unity Transport 패키지를 넣은 프로젝트에서만 컴파일된다. 이 패키지를 함께 쓰는 게임 가운데
    /// 온라인을 쓰지 않는 게임에는 전송이 딸려 가지 않는다. 이 시험은 게임마다 돈다: 패키지가 없는 게임에서는 없음을, 있는 게임에서는 있음을 본다.
    /// </summary>
    public sealed class TransportOptInTests
    {
        private const string Package = "\"com.unity.transport\"";
        private const string OurAssembly = "CatGames.Net.Transport";
        private const string TheirAssembly = "Unity.Networking.Transport";

        [Test]
        public void TransportAssembly_IsCompiledOnlyWhereThePackageIsInstalled()
        {
            bool isAsked = File.ReadAllText("Packages/manifest.json").Contains(Package);

            Assert.AreEqual(isAsked, IsLoaded(OurAssembly), "manifest 에 전송 패키지가 " + (isAsked ? "있는데 채널이 컴파일되지 않았다" : "없는데 채널이 컴파일됐다"));
            if (!isAsked) Assert.IsFalse(IsLoaded(TheirAssembly), "이 게임은 전송을 청하지 않았는데 다른 패키지에 딸려 들어왔다");
        }

        private static bool IsLoaded(string assembly)
        {
            return AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == assembly);
        }
    }
}
