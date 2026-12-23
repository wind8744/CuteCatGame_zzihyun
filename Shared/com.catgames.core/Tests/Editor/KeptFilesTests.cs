using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>빌드가 바꾼 파일을 되돌리는 KeptFiles. 에셋이 아닌 임시 파일로 본다.</summary>
    public sealed class KeptFilesTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "KeptFilesTests");
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_folder, true);
        }

        [Test]
        public void Dispose_AfterChangeAndDeletion_PutsTheContentsBack()
        {
            string changed = Write("changed.asset", "before");
            string deleted = Write("deleted.asset", "kept");
            using (new KeptFiles(changed, deleted))
            {
                File.WriteAllText(changed, "after");
                File.Delete(deleted);
            }

            Assert.AreEqual("before", File.ReadAllText(changed));
            Assert.AreEqual("kept", File.ReadAllText(deleted));
        }

        [Test]
        public void Dispose_WithoutChange_DoesNotWrite()
        {
            string path = Write("same.asset", "same");
            var written = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(path, written);
            using (new KeptFiles(path))
            {
            }

            Assert.AreEqual(written, File.GetLastWriteTimeUtc(path));
        }

        [Test]
        public void Create_WithAMissingFile_Throws()
        {
            Assert.Throws<FileNotFoundException>(() => new KeptFiles(Path.Combine(_folder, "none.asset")));
        }

        private string Write(string name, string text)
        {
            string path = Path.Combine(_folder, name);
            File.WriteAllText(path, text);
            return path;
        }
    }
}
