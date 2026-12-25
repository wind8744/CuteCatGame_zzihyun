using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 중계석의 차례 (허브 §12.1). 한 번에 한 줄만 띄운다: 줄 사이를 띄우고, 같은 사건은 쉬게 하고,
    /// 더 큰 사건이 작은 줄을 밀어내고, 조금 이르게 온 큰 사건은 자리가 날 때까지 잠깐 들고 있는다.
    /// 시간은 부르는 쪽이 준다 (경기가 멈추면 중계도 멈춘다). 할당이 없다.
    /// </summary>
    public sealed class CommentaryDesk
    {
        private const float LongAgo = float.MaxValue / 4f;

        private readonly CommentarySetAsset _set;
        private readonly CommentaryBags _bags;
        private readonly Func<CommentaryLine, float> _show;
        private readonly float[] _since = new float[Enum.GetValues(typeof(CommentaryKind)).Length];
        private CommentaryKind _kind;
        private bool _isShown;
        private float _age;
        private float _left;
        private float _quiet;
        private bool _hasPending;
        private CommentaryKind _pending;
        private int _pendingCat;
        private int _pendingHundredths;
        private float _pendingLeft;
        private bool _hasRecall;
        private CommentaryLine _recall;

        /// <summary>show 는 그 줄을 띄우고, 글의 길이로 정한 떠 있을 시간(초)을 돌려준다.</summary>
        public CommentaryDesk(CommentarySetAsset set, CommentaryBags bags, Func<CommentaryLine, float> show)
            : this(set, bags, show, false)
        {
        }

        /// <summary>
        /// hasNotices 는 사람에게 생긴 일을 알리는 사건 (CommentaryTexts.IsNotice) 의 주머니도 차릴지다. 혼자 하는 경기는 차리지 않는다:
        /// 그 주머니를 섞는 것만으로도 앱의 주머니가 다음에 고를 줄이 달라진다.
        /// </summary>
        public CommentaryDesk(CommentarySetAsset set, CommentaryBags bags, Func<CommentaryLine, float> show, bool hasNotices)
        {
            _set = set != null ? set : throw new ArgumentNullException(nameof(set));
            _bags = bags ?? throw new ArgumentNullException(nameof(bags));
            _show = show ?? throw new ArgumentNullException(nameof(show));
            for (int i = 0; i < _since.Length; i++)
            {
                var kind = (CommentaryKind)i;
                if (hasNotices || !CommentaryTexts.IsNotice(kind)) _bags.Prepare(kind, _set.GetRule(kind).LineCount);
            }

            Reset();
        }

        /// <summary>떠 있던 줄이 때가 되어 내려갔다.</summary>
        public event Action Cleared;

        public bool IsShown => _isShown;

        /// <summary>
        /// 자막이 설 자리에 고양이가 있다. 그동안에는 턴과 경기의 끝이 아닌 새 줄을 미루고(기다릴 수 있는 것만 들고 있는다), 떠 있던 줄은 읽을 만큼 보인 뒤 내린다.
        /// </summary>
        public bool IsCrowded { get; set; }

        /// <summary>마지막 줄이 내려간 뒤 지난 시간 (초). 떠 있는 동안에는 0 이다.</summary>
        public float QuietSeconds => _quiet;

        /// <summary>떠 있는 것과 기다리는 것을 버리고, 쉬던 사건들도 다시 말할 수 있게 한다 (새 경기).</summary>
        public void Reset()
        {
            Clear();
            IsCrowded = false;
            for (int i = 0; i < _since.Length; i++) _since[i] = LongAgo;
        }

        /// <summary>자막을 비운다 (카드가 덮을 때).</summary>
        public void Clear()
        {
            _hasPending = false;
            _hasRecall = false;
            if (_isShown)
            {
                _isShown = false;
                Cleared?.Invoke();
            }

            _quiet = _set.GapSeconds;
        }

        /// <summary>말할 만한 일이 났다. 지금 말하거나, 잠깐 기다리거나, 버린다.</summary>
        public void Offer(CommentaryKind kind, int cat, int hundredths = 0)
        {
            CommentaryRule rule = _set.GetRule(kind);
            if (_since[(int)kind] < rule.Cooldown) return;
            if (CanSay(rule))
            {
                Say(kind, cat, hundredths);
                return;
            }

            // 떠 있는 것보다 작은 일은 그것이 내려가도 식은 이야기다
            if (rule.Patience <= 0f || (_isShown && !IsBigger(rule))) return;
            if (_hasPending && rule.Priority < _set.GetRule(_pending).Priority) return;
            _hasPending = true;
            _pending = kind;
            _pendingCat = cat;
            _pendingHundredths = hundredths;
            _pendingLeft = rule.Patience;
        }

        /// <summary>
        /// 지나간 장면의 그 줄을 한 번 더 말한다 (다시 보기 위에서). 떠 있는 줄이 내려가는 대로 틈 없이 띄우고, 쉬는 시간을 따지지도 새로 재지도 않는다.
        /// 자막을 비우면 (카드가 덮으면) 함께 버린다.
        /// </summary>
        public void Recall(in CommentaryLine line)
        {
            _hasRecall = true;
            _recall = line;
            if (!_isShown) SayRecall();
        }

        private void SayRecall()
        {
            _hasRecall = false;
            _hasPending = false;
            _isShown = true;
            _kind = _recall.Kind;
            _age = 0f;
            _quiet = 0f;
            _left = _show(_recall);
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _since.Length; i++) _since[i] += deltaTime;
            if (_isShown)
            {
                _age += deltaTime;
                _left -= deltaTime;
                if (_left <= 0f || (IsCrowded && _age >= _set.MinShowSeconds && !_set.IsUrgent(_set.GetRule(_kind))))
                {
                    _isShown = false;
                    _quiet = 0f;
                    Cleared?.Invoke();
                }
            }
            else
            {
                _quiet += deltaTime;
            }

            if (_hasRecall && !_isShown) SayRecall();
            if (!_hasPending) return;
            _pendingLeft -= deltaTime;
            if (CanSay(_set.GetRule(_pending))) Say(_pending, _pendingCat, _pendingHundredths);
            else if (_pendingLeft <= 0f) _hasPending = false;
        }

        private bool CanSay(CommentaryRule rule)
        {
            if (IsCrowded && !_set.IsUrgent(rule)) return false;
            if (!_isShown) return _quiet >= _set.GapSeconds || _set.IsUrgent(rule);
            return IsBigger(rule) && _age >= _set.ShowSecondsBefore(rule);
        }

        // 떠 있는 줄을 밀어낼 만큼 큰가
        private bool IsBigger(CommentaryRule rule)
        {
            return rule.Priority >= _set.GetRule(_kind).Priority + _set.PushMargin;
        }

        private void Say(CommentaryKind kind, int cat, int hundredths)
        {
            _hasPending = false;
            _isShown = true;
            _kind = kind;
            _age = 0f;
            _quiet = 0f;
            _since[(int)kind] = 0f;
            _left = _show(new CommentaryLine(kind, _bags.Draw(kind, _set.GetRule(kind).LineCount), cat, hundredths));
        }
    }
}
