using System;
using NUnit.Framework;
using CatGames.Net;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>메시지의 바이트 쓰기와 읽기: 쓴 대로 읽히고, 모자란 메시지는 던지지 않고 표시만 한다 (남이 보낸 바이트다).</summary>
    public sealed class NetBytesTests
    {
        [Test]
        public void WrittenValues_ReadBackTheSame()
        {
            var bytes = new byte[64];
            var w = new NetWriter(bytes);
            w.Byte(200);
            w.Bool(true);
            w.Int(-123456789);
            w.UInt(0xFEDCBA98u);
            w.Long(-1234567890123456789L);
            w.Bytes(new byte[] { 1, 2, 3 });
            w.Bool(false);

            var r = new NetReader(bytes, w.Length);
            Assert.AreEqual(200, r.Byte());
            Assert.IsTrue(r.Bool());
            Assert.AreEqual(-123456789, r.Int());
            Assert.AreEqual(0xFEDCBA98u, r.UInt());
            Assert.AreEqual(-1234567890123456789L, r.Long());
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, r.Bytes(3).ToArray());
            Assert.IsFalse(r.Bool());
            Assert.AreEqual(0, r.Left);
            Assert.IsFalse(r.IsBroken);
        }

        [Test]
        public void Values_AreLittleEndian()
        {
            // 기기의 바이트 순서와 상관없이 같은 바이트다
            var bytes = new byte[8];
            var w = new NetWriter(bytes);
            w.UInt(0x04030201u);

            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, w.AsSpan().ToArray());
        }

        [Test]
        public void SetByte_FillsASlotLeftEarlier()
        {
            var bytes = new byte[8];
            var w = new NetWriter(bytes);
            w.Byte(0);
            w.Byte(7);
            w.SetByte(0, 9);

            Assert.AreEqual(9, bytes[0]);
            Assert.AreEqual(2, w.Length);
            Assert.AreEqual(6, w.Room);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                var late = new NetWriter(new byte[4]);
                late.SetByte(0, 1);
            });
        }

        [Test]
        public void Writer_PastTheBuffer_Throws()
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                var w = new NetWriter(new byte[5]);
                w.Int(1);
                w.Int(2);
            });
        }

        [Test]
        public void Reader_ShortMessage_IsBrokenAndReturnsZeros_WithoutThrowing()
        {
            var bytes = new byte[] { 5, 1, 2 };
            var r = new NetReader(bytes, bytes.Length);

            Assert.AreEqual(5, r.Byte());
            Assert.AreEqual(0, r.Int(), "모자란 값은 0");
            Assert.IsTrue(r.IsBroken);
            Assert.AreEqual(0, r.Byte(), "한 번 깨지면 남은 바이트도 읽지 않는다");
            Assert.AreEqual(0L, r.Long());
            Assert.AreEqual(0, r.Bytes(1).Length);
        }

        [Test]
        public void Reader_BadCounts_AreBroken()
        {
            var bytes = new byte[] { 1, 2, 3, 4 };
            var negative = new NetReader(bytes, bytes.Length);
            var tooMany = new NetReader(bytes, bytes.Length);

            Assert.AreEqual(0, negative.Bytes(-1).Length);
            Assert.IsTrue(negative.IsBroken);
            Assert.AreEqual(0, tooMany.Bytes(5).Length);
            Assert.IsTrue(tooMany.IsBroken);
        }

        [Test]
        public void Reader_ReadsOnlyTheGivenLength()
        {
            // 버퍼는 돌려 쓴다: 앞 메시지의 찌꺼기를 읽지 않는다
            var bytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
            var r = new NetReader(bytes, 2);

            Assert.AreEqual(1, r.Byte());
            Assert.AreEqual(0u, r.UInt());
            Assert.IsTrue(r.IsBroken);
            Assert.Throws<ArgumentOutOfRangeException>(() => new NetReader(bytes, 9));
        }
    }
}
