using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기의 중계 자막 (허브 §12.1). 경기의 사건과 시간을 중계석(Commentator)에 건네고, 고른 줄의 글을 표에서 읽어 EventBus 로 낸다.
    /// 기록의 사건 (MatchFeed.RecordRaised) 을 듣는다: 확정된 것만 말한다. 다시 보기의 사건은 거기로 오지 않으므로 두 번 말하지 않는다. 연습에는 중계가 없다.
    /// 자막의 띠 뒤에 고양이가 서 있는 동안에는 새 줄을 미룬다 (CommentaryDesk.IsCrowded): 글이 고양이 위를 지나지 않는다.
    /// 달리는 동안의 줄은 읽을 틈이 없다. 그래서 턴의 가장 큰 장면(IMatchState.BestMoment)의 줄을 다시 보기 위에서 한 번 더 말하고,
    /// 경기에서 가장 컸던 것을 결과 카드에 넘긴다 (CommentaryRecalled). 달릴 때 말한 줄이 있으면 같은 글이다.
    /// 글은 대진 카드가 떠 있는 동안 미리 만들어 둔다 (CommentaryTexts): 달리는 동안에는 할당이 없다.
    /// 멈춘 동안 설정에서 말투나 언어를 바꾸면 이어 하는 순간 다시 만든다. 떠 있던 줄은 그대로 두고 다음 줄부터 바뀐다.
    /// </summary>
    public sealed class MatchCommentary : MonoBehaviour
    {
        private const int NoOne = -1;

        [SerializeField] private MatchFeed _match;
        [SerializeField] private CommentarySetAsset _set;

        // 고양이 이름의 키 앞부분 (빌더가 채운다)
        [SerializeField] private string _nameKeyPrefix;

        private CommentaryTexts _texts;
        private EventBus _bus;
        private CommentarySettings _settings;
        private CommentaryDesk _desk;
        private Commentator _commentator;
        private IMatchState _watched;
        private float _lastElapsed;
        private CommentaryBags _bags;

        // 앱이 켜진 동안 이어지는 주머니 (서비스). 씨앗이 있는 경기는 제 주머니를 따로 쓴다.
        private CommentaryBags _appBags;

        // 이 턴에 사건마다 마지막으로 말한 줄 (CommentaryKind 의 번호 순서). 다시 말할 때 같은 글을 고른다.
        private CommentaryLine[] _said;
        private bool[] _wasSaid;

        // 턴의 큰 장면과 경기의 큰 장면. 이름의 주인은 턴마다 번호가 바뀌어 고양이로 적어 둔다. 글은 보일 때 표에서 읽는다.
        private bool _hasTurnRecap;
        private CommentaryLine _turnRecap;
        private float _matchRecapScore;
        private CommentaryLine _matchRecap;
        private int _matchRecapWho = NoOne;

        // 카드가 자막을 덮은 동안에 온 알림. 다음 달리기가 시작할 때 말한다.
        private bool _hasHeldNotice;
        private MatchNotice _heldNotice;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            _bus = Services.Get<EventBus>();
            _settings = Services.Get<CommentarySettings>();
            _texts = new CommentaryTexts(_set, _nameKeyPrefix, CastNames.Scheme);
            _appBags = Services.Get<CommentaryBags>();
            _bags = _appBags;
            _desk = new CommentaryDesk(_set, _bags, Show);
            int kinds = Enum.GetValues(typeof(CommentaryKind)).Length;
            _said = new CommentaryLine[kinds];
            _wasSaid = new bool[kinds];
        }

        private void OnEnable()
        {
            _desk.Cleared += OnDeskCleared;
            _match.MatchBegan += OnMatchBegan;
            _match.MatchEnded += OnMatchEnded;
            _match.StageChanged += OnStageChanged;
            _match.RecordRaised += OnRecordRaised;
            _match.Advanced += OnAdvanced;
            _match.Noticed += OnNoticed;
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            _desk.Cleared -= OnDeskCleared;
            _match.MatchBegan -= OnMatchBegan;
            _match.MatchEnded -= OnMatchEnded;
            _match.StageChanged -= OnStageChanged;
            _match.RecordRaised -= OnRecordRaised;
            _match.Advanced -= OnAdvanced;
            _match.Noticed -= OnNoticed;
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
        }

        private float Show(CommentaryLine line)
        {
            string text = _texts.Get(line, _match.Cast.IndexOf(line.Cat));
            _said[(int)line.Kind] = line;
            _wasSaid[(int)line.Kind] = true;
            _bus.Publish(new CommentaryShown(text));
            return _set.SecondsFor(text);
        }

        // 턴이 끝났다: 그 턴의 가장 큰 장면을 말할 줄을 고르고, 경기에서 가장 큰 것이면 결과 카드의 몫으로 둔다
        private void KeepTurnBest()
        {
            Highlight best = _watched.BestMoment;
            _hasTurnRecap = false;
            if (best.Score <= 0f || !Commentator.TryDescribe(_watched.Confirmed, best.Peak, out CommentaryKind kind, out int cat)) return;
            _hasTurnRecap = true;
            bool wasSaid = _wasSaid[(int)kind] && _said[(int)kind].Cat == cat;
            int variant = wasSaid ? _said[(int)kind].Variant : _bags.Draw(kind, _set.GetRule(kind).LineCount);
            _turnRecap = new CommentaryLine(kind, variant, cat, 0);
            if (best.Score <= _matchRecapScore) return;
            _matchRecapScore = best.Score;
            _matchRecap = _turnRecap;
            _matchRecapWho = _match.Cast.IndexOf(cat);
        }

        // 코스나 상대가 바뀌면 경기도 새것이다
        private void EnsureCommentator()
        {
            if (_watched == _match.State) return;
            _watched = _match.State;
            _commentator = new Commentator(_watched, _set, _desk, _match.Feel.RushSeconds);
        }

        // 씨앗이 있는 경기 (온라인) 는 그 씨앗의 주머니로 중계석을 새로 차린다. 없으면 앱의 주머니 그대로다.
        private void UseBags(uint seed)
        {
            if (seed == 0u && _bags == _appBags) return;
            _bags = seed == 0u ? _appBags : new CommentaryBags(unchecked((int)seed));
            _desk.Cleared -= OnDeskCleared;

            // 사람에게 생긴 일의 알림은 씨앗이 있는 경기 (사람과 하는 경기) 에만 있다
            _desk = new CommentaryDesk(_set, _bags, Show, seed != 0u);
            _desk.Cleared += OnDeskCleared;
            _watched = null;
        }

        private void OnMatchBegan()
        {
            UseBags(_match.CommentarySeed);
            _desk.Reset();
            _lastElapsed = _match.Elapsed;
            _hasTurnRecap = false;
            _matchRecapScore = 0f;
            _matchRecapWho = NoOne;
            _hasHeldNotice = false;
            PrepareTexts();
        }

        private void OnMatchEnded()
        {
            if (_match.IsPractice || _matchRecapWho == NoOne) return;
            _bus.Publish(new CommentaryRecalled(_texts.Get(_matchRecap, _matchRecapWho)));
        }

        private void PrepareTexts()
        {
            if (_match.IsPractice) return;
            if (!_texts.Prepare(_match.Cast, _settings.Tone)) return;
            _bus.Publish(new CommentaryPrepared(_texts.AllLetters()));
        }

        private void OnPauseChanged(PauseChanged change)
        {
            if (!change.IsPaused) PrepareTexts();
        }

        private void OnStageChanged()
        {
            if (_match.IsPractice) return;
            EnsureCommentator();
            if (_watched.Stage == MatchStage.Prep)
            {
                Array.Clear(_wasSaid, 0, _wasSaid.Length);
                _hasTurnRecap = false;
            }

            _commentator.OnStageChanged();
            switch (_watched.Stage)
            {
                case MatchStage.HalfEnd:
                case MatchStage.MatchEnd:
                    KeepTurnBest();
                    break;
                case MatchStage.Replay:
                    if (_hasTurnRecap) _desk.Recall(_turnRecap);
                    break;
                case MatchStage.Run:
                    if (_hasHeldNotice) Tell(_heldNotice);
                    break;
            }
        }

        private void OnRecordRaised(SimEvent e)
        {
            if (_match.IsPractice) return;
            EnsureCommentator();
            _commentator.OnSimEvent(e);
        }

        // 사람에게 생긴 일은 무엇보다 먼저 알린다. 비운 자리는 그 고양이의 이름으로 부른다 (이번 턴에 그 사람이 섰을 자리).
        private void OnNoticed(MatchNotice notice)
        {
            if (_match.IsPractice) return;
            EnsureCommentator();
            MatchStage stage = _watched.Stage;
            if (stage == MatchStage.Prep || stage == MatchStage.Run || stage == MatchStage.HalfEnd || stage == MatchStage.MatchEnd)
            {
                Tell(notice);
                return;
            }

            // 카드가 자막을 덮고 있다 (카드로 넘어가면 자막도 비운다). 결과 카드에서 온 것은 카드의 한마디가 대신한다.
            _hasHeldNotice = true;
            _heldNotice = notice;
        }

        private void Tell(MatchNotice notice)
        {
            _hasHeldNotice = false;
            if (notice == MatchNotice.HostGone)
            {
                _desk.Offer(CommentaryKind.HostGone, World.RunnerIndex);
                return;
            }

            // 비운 자리가 이번 턴의 판에 없으면 (달리는 편의 쉬는 자리) 부를 고양이가 없고 판에서 바뀐 것도 없다:
            // 그 자리가 판에 서는 다음 턴의 시작에 알린다 (그때 AI 가 그 고양이를 몬다)
            int gone = _match.GoneCat;
            if (gone < 0)
            {
                _hasHeldNotice = true;
                _heldNotice = notice;
                return;
            }

            _desk.Offer(_match.IsGoneAlly ? CommentaryKind.AllyGone : CommentaryKind.RivalGone, gone);
        }

        private void OnAdvanced()
        {
            float delta = _match.Elapsed - _lastElapsed;
            _lastElapsed = _match.Elapsed;
            if (_match.IsPractice || delta <= 0f) return;
            EnsureCommentator();
            _desk.IsCrowded = IsStripCrowded();
            _commentator.Tick(delta);
        }

        // 자막의 띠 뒤에 고양이가 서 있는가. 화면 밖(띠보다 위)의 고양이는 세지 않는다.
        private bool IsStripCrowded()
        {
            // 다시 보기의 줄은 손이 쉬는 동안 읽는 것이다: 달리는 동안에만 비킨다
            if (_watched.Stage != MatchStage.Prep && _watched.Stage != MatchStage.Run) return false;
            int cats = _watched.World.CatCount;
            for (int i = 0; i < cats; i++)
            {
                if (_set.IsBehindStrip(_match.ViewOf(i).y)) return true;
            }

            return false;
        }

        private void OnDeskCleared()
        {
            _bus.Publish(new CommentaryCleared());
        }
    }
}
