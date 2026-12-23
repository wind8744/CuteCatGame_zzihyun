using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>Xcode 프로젝트에 넣는 제출 파일의 내용. 프로젝트에 실제로 담기는지는 게임의 iOS 빌드로 본다.</summary>
    public sealed class IosStoreFilesTests
    {
        private string _folder;

        private static IosAppName[] Names => new[] { new IosAppName("ko", "집", "온 이름"), new IosAppName("en", "Home", "The \"Full\" Name") };

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "IosStoreFilesTests");
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_folder, true);
        }

        [Test]
        public void Info_WrittenTwice_AnswersEncryptionAndListsTheLanguagesOnce()
        {
            string path = Path.Combine(_folder, "Info.plist");
            var before = new PlistDocument();
            before.root.SetString("CFBundleIdentifier", "kept");
            before.WriteToFile(path);

            IosStoreFiles.WriteInfo(path, Names);
            IosStoreFiles.WriteInfo(path, Names);

            PlistElementDict root = Read(path);
            Assert.IsFalse(root["ITSAppUsesNonExemptEncryption"].AsBoolean());
            CollectionAssert.AreEqual(new[] { "ko", "en" }, root["CFBundleLocalizations"].AsArray().values.Select(value => value.AsString()));
            Assert.AreEqual("kept", root["CFBundleIdentifier"].AsString());
        }

        [Test]
        public void Info_WithoutNames_Throws()
        {
            Assert.Throws<ArgumentException>(() => IosStoreFiles.WriteInfo(Path.Combine(_folder, "Info.plist"), new IosAppName[0]));
            Assert.Throws<ArgumentException>(() => new IosAppName("ko", string.Empty, "이름"));
        }

        [Test]
        public void Privacy_DeclaresNoTrackingNoDataAndEveryReason()
        {
            string path = Path.Combine(_folder, IosStoreFiles.PrivacyManifest);

            IosStoreFiles.WritePrivacy(path);

            PlistElementDict root = Read(path);
            Assert.IsFalse(root["NSPrivacyTracking"].AsBoolean());
            Assert.IsEmpty(root["NSPrivacyTrackingDomains"].AsArray().values);
            Assert.IsEmpty(root["NSPrivacyCollectedDataTypes"].AsArray().values);
            string[] reasons = root["NSPrivacyAccessedAPITypes"].AsArray().values
                .Select(type => type.AsDict()["NSPrivacyAccessedAPITypeReasons"].AsArray().values.Single().AsString())
                .ToArray();
            CollectionAssert.AreEquivalent(new[] { "C617.1", "35F9.1", "E174.1", "CA92.1" }, reasons);
        }

        [Test]
        public void Names_OfALanguage_AreQuotedAndEscaped()
        {
            Assert.AreEqual("CFBundleDisplayName = \"집\";\nCFBundleName = \"온 이름\";\n", IosStoreFiles.NamesFor(Names[0]));
            StringAssert.Contains("CFBundleName = \"The \\\"Full\\\" Name\";", IosStoreFiles.NamesFor(Names[1]));
        }

        private static PlistElementDict Read(string path)
        {
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            return plist.root;
        }
    }
}
