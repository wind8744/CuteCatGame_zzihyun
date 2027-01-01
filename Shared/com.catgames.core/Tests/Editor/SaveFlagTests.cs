using System;
using NUnit.Framework;
using CatGames.Core.Save;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>저장 파일의 참거짓.</summary>
    public sealed class SaveFlagTests
    {
        [Test]
        public void Read_WhatWasWritten_IsTheSame([Values] bool value)
        {
            Assert.AreEqual(value, SaveFlag.Read(SaveFlag.Write(value), "field"));
        }

        [Test]
        public void Read_AnythingElse_ThrowsWithTheField([Values(SaveFlag.Missing, 2, int.MinValue)] int value)
        {
            StringAssert.Contains("field", Assert.Throws<FormatException>(() => SaveFlag.Read(value, "field")).Message);
        }
    }
}
