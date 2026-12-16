using System;
using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Data
{
    /// <summary>중계 자막의 규칙과 때 (허브 §12.1). 에셋 `SO_CommentarySet_Main`. 글은 String Table 에 있다.</summary>
    [CreateAssetMenu(menuName = "CatMakja/CommentarySet", fileName = "SO_CommentarySet_Main")]
    public sealed class CommentarySetAsset : ScriptableObject
    {
        private const string KeyPrefix = "talk.";
        private const string ExcitedKeyPrefix = "talk.excited.";

        // CommentaryKind 의 번호 순서
        [SerializeField] private CommentaryRule[] _rules = Array.Empty<CommentaryRule>();

        // 한 줄이 떠 있는 시간 (초): 짧은 글과 긴 글. 길이는 한글 한 자를 로마자 hangulWeight 자로 센다.
        [SerializeField] private float _shortSeconds = 2.2f;
        [SerializeField] private float _longSeconds = 3f;
        [SerializeField] private int _shortLength = 34;
        [SerializeField] private int _longLength = 66;
        [SerializeField] private float _hangulWeight = 1.9f;

        // 줄 사이를 이만큼 띈다. 밀어낼 때는 앞 줄이 적어도 이만큼은 떠 있게 한다.
        [SerializeField] private float _gapSeconds = 3f;
        [SerializeField] private float _minShowSeconds = 1.4f;

        // 우선순위가 이만큼 커야 떠 있는 줄을 밀어낸다. 비슷한 일끼리 서로 밀면 한 줄도 끝까지 읽지 못한다.
        [SerializeField] private int _pushMargin = 2;

        // 이보다 큰 것은 턴과 경기의 끝이다: 틈을 기다리지 않고, 떠 있던 줄도 이만큼만 보이면 밀어낸다
        [SerializeField] private int _urgentPriority = 9;
        [SerializeField] private float _urgentShowSeconds = 0.5f;

        // 이만큼 조용하면 할 말을 찾는다
        [SerializeField] private float _quietSeconds = 7f;

        // 이 차이 안쪽이면 간발이다 (초)
        [SerializeField] private float _closeSeconds = 1f;

        public float GapSeconds => _gapSeconds;

        public float MinShowSeconds => _minShowSeconds;
        public int PushMargin => _pushMargin;

        /// <summary>떠 있는 줄이 rule 에 밀려나기 전에 적어도 보이는 시간 (초).</summary>
        public float ShowSecondsBefore(CommentaryRule rule)
        {
            return IsUrgent(rule) ? _urgentShowSeconds : _minShowSeconds;
        }

        /// <summary>줄 사이의 틈을 기다리지 않는 사건인가.</summary>
        public bool IsUrgent(CommentaryRule rule)
        {
            return rule.Priority >= _urgentPriority;
        }

        /// <summary>마지막 줄이 내려간 뒤 이만큼 조용하면 할 말을 찾는다 (초).</summary>
        public float QuietSeconds => _quietSeconds;

        /// <summary>두 기록의 차이가 이 안쪽이면 간발이다 (초).</summary>
        public float CloseSeconds => _closeSeconds;

        public CommentaryRule GetRule(CommentaryKind kind)
        {
            return _rules[(int)kind];
        }

        /// <summary>표의 키. variant 는 0 부터 세고 키는 1 부터 센다. 말투마다 글의 수가 같다.</summary>
        public static string KeyOf(CommentaryKind kind, int variant, CommentaryTone tone)
        {
            return (tone == CommentaryTone.Excited ? ExcitedKeyPrefix : KeyPrefix) + kind + "." + (variant + 1);
        }

        /// <summary>그 글을 띄워 둘 시간 (초).</summary>
        public float SecondsFor(string text)
        {
            float length = 0f;
            foreach (char letter in text) length += IsHangul(letter) ? _hangulWeight : 1f;
            return Mathf.Lerp(_shortSeconds, _longSeconds, Mathf.InverseLerp(_shortLength, _longLength, length));
        }

        private static bool IsHangul(char letter)
        {
            return letter >= '가' && letter <= '힣';
        }
    }
}
