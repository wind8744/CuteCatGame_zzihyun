using System;
using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Data
{
    /// <summary>중계 사건 하나의 규칙.</summary>
    [Serializable]
    public sealed class CommentaryRule
    {
        [SerializeField] private CommentaryKind _kind;

        // 클수록 먼저다. 떠 있는 줄보다 크면 밀어낸다.
        [SerializeField] private int _priority;

        // 한 번 말한 뒤 같은 사건을 다시 말하기까지 (초)
        [SerializeField] private float _cooldown;

        // 지금 말할 수 없을 때 이만큼 기다렸다가 말한다 (초). 지나면 식은 이야기라 버린다.
        [SerializeField] private float _patience;

        // 표에 있는 글의 수
        [SerializeField] private int _lineCount;

        public CommentaryKind Kind => _kind;
        public int Priority => _priority;
        public float Cooldown => _cooldown;
        public float Patience => _patience;
        public int LineCount => _lineCount;
    }
}
