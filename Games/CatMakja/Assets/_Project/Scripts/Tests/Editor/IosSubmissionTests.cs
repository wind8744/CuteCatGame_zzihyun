using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.iOS.Xcode;
using UnityEngine;
using CatGames.CatMakja.Editor;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>빌드 뒤에 Xcode 프로젝트에 넣는 파일의 내용. 프로젝트에 실제로 담기는지는 iOS 빌드로 본다 (Docs/CatMakja/store/README.md).</summary>
    public sealed class IosSubmissionTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "IosSubmissionTests");
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_folder, true);
        }

        [Test]
        public void Info_WrittenTwice_AnswersEncryptionAndListsBothLanguages()
        {
            string path = Path.Combine(_folder, IosSubmission.InfoPlist);
            var before = new PlistDocument();
            before.root.SetString("CFBundleIdentifier", "kept");
            before.WriteToFile(path);

            IosSubmission.WriteInfo(path);
            IosSubmission.WriteInfo(path);

            PlistElementDict root = Read(path);
            Assert.IsFalse(root["ITSAppUsesNonExemptEncryption"].AsBoolean());
            CollectionAssert.AreEquivalent(MakjaStrings.LocaleCodes(), root["CFBundleLocalizations"].AsArray().values.Select(value => value.AsString()));
            Assert.AreEqual("kept", root["CFBundleIdentifier"].AsString());
        }

        [Test]
        public void Privacy_DeclaresNoTrackingNoDataAndEveryReason()
        {
            string path = Path.Combine(_folder, IosSubmission.PrivacyManifest);

            IosSubmission.WritePrivacy(path);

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
        public void Names_FollowTheLanguage()
        {
            StringAssert.Contains("CFBundleDisplayName = \"" + GameName.Korean + "\";", IosSubmission.NamesFor(MakjaStrings.KoreanCode));
            StringAssert.Contains("CFBundleDisplayName = \"" + GameName.EnglishHome + "\";", IosSubmission.NamesFor(MakjaStrings.EnglishCode));
            StringAssert.DoesNotContain("\"", GameName.English + GameName.EnglishHome + GameName.Korean);
        }

        private static PlistElementDict Read(string path)
        {
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            return plist.root;
        }
    }
}
