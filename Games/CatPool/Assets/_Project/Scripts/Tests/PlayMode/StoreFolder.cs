#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>스토어 스크린샷의 바탕을 두는 폴더 (환경 변수 CATPOOL_STORE_DIR). 파일의 이름은 Art/Pipeline/pool/store_shots.py 가 읽는 꼴이다.</summary>
    internal static class StoreFolder
    {
        private const string Variable = "CATPOOL_STORE_DIR";

        /// <summary>폴더가 없으면 시험을 건너뛴다.</summary>
        public static string Open()
        {
            string folder = Environment.GetEnvironmentVariable(Variable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(Variable + " 이 없다");
            Directory.CreateDirectory(folder);
            return folder;
        }

        public static string PathOf(string folder, SystemLanguage language, Vector2Int size, string name, string extension)
        {
            string code = language == SystemLanguage.Korean ? "ko" : "en";
            return Path.Combine(folder, code + "_" + size.x + "x" + size.y + "_" + name + extension);
        }
    }
}
#endif
