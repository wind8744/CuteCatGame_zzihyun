using System;
using System.Collections.Generic;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    // 세이브가 기대는 JsonUtility 의 동작을 고정한다. Unity 버전을 올리면 여기서 먼저 깨진다.
    public sealed class JsonUtilityContractTests
    {
        private const string SpacesKind = "Spaces";
        private const string OpenBraceKind = "OpenBrace";
        private const string RootArrayKind = "RootArray";
        private const string NotJsonKind = "NotJson";
        private const string TruncatedKind = "Truncated";
        private const string BomPrefixKind = "BomPrefix";
        private const string NulBytesKind = "NulBytes";
        private const int NulByteCount = 64;
        private const string DefaultSampleJson = "{\"_count\":7,\"_unix\":0,\"_text\":\"init\"}";
        private const string NestedJson = "{\"_a\":1,\"_s\":\"x\\\"y\"}";
        private const string HolderJson = "{\"_items\":[{\"_id\":\"clock\",\"_version\":1},{\"_id\":\"world\",\"_version\":2}]}";
        private const long UnixSeconds = 1795535276L;

        [TestCase((string)null)]
        [TestCase("")]
        public void FromJson_NullOrEmpty_ReturnsNull(string json)
        {
            Assert.IsNull(JsonUtility.FromJson<Sample>(json));
        }

        [TestCase(SpacesKind)]
        [TestCase(OpenBraceKind)]
        [TestCase(RootArrayKind)]
        [TestCase(NotJsonKind)]
        [TestCase(TruncatedKind)]
        [TestCase(BomPrefixKind)]
        [TestCase(NulBytesKind)]
        public void FromJson_Malformed_ThrowsArgumentException(string kind)
        {
            string json = CreateMalformedJson(kind);

            Assert.Throws<ArgumentException>(() => JsonUtility.FromJson<Sample>(json));
        }

        [Test]
        public void FromJson_MissingField_KeepsInitializer()
        {
            Sample sample = JsonUtility.FromJson<Sample>("{}");

            Assert.AreEqual(7, sample.Count);
            Assert.AreEqual("init", sample.Text);
        }

        [Test]
        public void FromJson_UnknownField_IsIgnored()
        {
            Sample sample = JsonUtility.FromJson<Sample>("{\"_count\":2,\"_nope\":1}");

            Assert.AreEqual(2, sample.Count);
        }

        [Test]
        public void FromJson_WrongTypeValue_BecomesZeroSilently()
        {
            // 예외가 없으므로 불러온 값의 범위 검증은 섹션의 주인이 해야 한다.
            Sample sample = JsonUtility.FromJson<Sample>("{\"_count\":\"abc\"}");

            Assert.AreEqual(0, sample.Count);
            Assert.AreEqual("init", sample.Text);
        }

        [Test]
        public void ToJson_PrivateSerializedFields_UseFieldNamesAsKeys()
        {
            Assert.AreEqual(DefaultSampleJson, JsonUtility.ToJson(new Sample()));
        }

        [Test]
        public void ToJson_SameObjectTwice_IsIdentical()
        {
            var sample = new Sample(3, UnixSeconds, NestedJson);

            string first = JsonUtility.ToJson(sample);
            string second = JsonUtility.ToJson(sample);

            Assert.AreEqual(first, second);
        }

        [Test]
        public void RoundTrip_LongValues_AreExact()
        {
            Assert.AreEqual(UnixSeconds, RoundTrip(new Sample(1, UnixSeconds, "a")).Unix);
            Assert.AreEqual(long.MaxValue, RoundTrip(new Sample(1, long.MaxValue, "a")).Unix);
        }

        [Test]
        public void RoundTrip_JsonNestedInStringField_IsExact()
        {
            Sample restored = RoundTrip(new Sample(1, 0L, NestedJson));

            Assert.AreEqual(NestedJson, restored.Text);
        }

        [Test]
        public void RoundTrip_PrivateNestedClassWithList_Works()
        {
            var holder = new Holder(new List<Item> { new Item("clock", 1), new Item("world", 2) });

            string json = JsonUtility.ToJson(holder);
            Holder restored = JsonUtility.FromJson<Holder>(json);

            Assert.AreEqual(HolderJson, json);
            Assert.AreEqual(2, restored.Items.Count);
            Assert.AreEqual("clock", restored.Items[0].Id);
            Assert.AreEqual(1, restored.Items[0].Version);
            Assert.AreEqual("world", restored.Items[1].Id);
            Assert.AreEqual(2, restored.Items[1].Version);
            Assert.AreEqual(json, JsonUtility.ToJson(restored));
        }

        // [TestCase] 의 인자는 결과 XML 의 테스트 이름이 되므로 NUL·BOM 같은 글자는 여기서 만든다.
        private static string CreateMalformedJson(string kind)
        {
            switch (kind)
            {
                case SpacesKind:
                    return "   ";
                case OpenBraceKind:
                    return "{";
                case RootArrayKind:
                    return "[]";
                case NotJsonKind:
                    return "not json";
                case TruncatedKind:
                    return DefaultSampleJson.Substring(0, DefaultSampleJson.Length / 2);
                case BomPrefixKind:
                    return "﻿{}";
                case NulBytesKind:
                    return new string('\0', NulByteCount);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "모르는 종류의 잘못된 JSON 이다");
            }
        }

        private static Sample RoundTrip(Sample sample)
        {
            return JsonUtility.FromJson<Sample>(JsonUtility.ToJson(sample));
        }

        [Serializable]
        private sealed class Sample
        {
            [SerializeField] private int _count = 7;
            [SerializeField] private long _unix;
            [SerializeField] private string _text = "init";

            public Sample()
            {
            }

            public Sample(int count, long unix, string text)
            {
                _count = count;
                _unix = unix;
                _text = text;
            }

            public int Count => _count;

            public long Unix => _unix;

            public string Text => _text;
        }

        [Serializable]
        private sealed class Holder
        {
            [SerializeField] private List<Item> _items = new List<Item>();

            public Holder()
            {
            }

            public Holder(List<Item> items)
            {
                _items = items;
            }

            public List<Item> Items => _items;
        }

        [Serializable]
        private sealed class Item
        {
            [SerializeField] private string _id;
            [SerializeField] private int _version;

            public Item()
            {
            }

            public Item(string id, int version)
            {
                _id = id;
                _version = version;
            }

            public string Id => _id;

            public int Version => _version;
        }
    }
}
