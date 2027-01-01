using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>
    /// 기기에서 pt 의 배율을 시스템에 묻는다. Unity 의 Screen.dpi 는 기종 표라서, 표에 없는 새 기종에서 띠와 칠판이 3분의 2 로 줄었다.
    /// 그 갈래는 에디터에서 돌지 않으므로 글과 플러그인의 설정을 본다. 실제 크기는 시뮬레이터에서 확인한다.
    /// </summary>
    public sealed class ScreenScaleTests
    {
        private const string Runtime = PoolPaths.ProjectRoot + "/Scripts/Runtime";
        private const string Plugin = Runtime + "/Plugins/iOS/CatPoolScreenScale.mm";
        private const string Function = "CatPoolScreenScale";

        [Test]
        public void RuntimeCode_NeverReadsTheDpiTable()
        {
            string[] readers = Directory.GetFiles(Runtime, "*.cs", SearchOption.AllDirectories).Where(file => File.ReadAllText(file).Contains("Screen.dpi")).ToArray();
            CollectionAssert.IsEmpty(readers);
        }

        [Test]
        public void ScalePlugin_GoesOnlyIntoTheIosBuild()
        {
            var importer = AssetImporter.GetAtPath(Plugin) as PluginImporter;
            Assert.IsNotNull(importer, Plugin);
            Assert.IsTrue(importer.GetCompatibleWithPlatform(BuildTarget.iOS));
            Assert.IsFalse(importer.GetCompatibleWithAnyPlatform());
            Assert.IsFalse(importer.GetCompatibleWithEditor());
            StringAssert.Contains("nativeScale", File.ReadAllText(Plugin));
            StringAssert.Contains("extern float " + Function + "()", File.ReadAllText(Runtime + "/Play/ScreenPoints.cs"));
            StringAssert.Contains("float " + Function + "(void)", File.ReadAllText(Plugin));
        }
    }
}
