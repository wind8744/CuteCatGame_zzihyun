using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 저장 섹션 `rulebook`: 얻은 조문과 부칙, 저마다 새 표시를 껐는지 (허브 §10, §16.4). 안내 손이 가르친 두 가지도 여기 있다: 이미 배운 것을 다시 말하지 않는다는 점이 같다.
    /// 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class Rulebook : ISaveable
    {
        public const string SectionId = "rulebook";
        public const int Version = 1;

        /// <summary>부칙의 수.</summary>
        public const int ExtraCount = (int)RuleExtra.EveryStamp + 1;

        private readonly PageState[] _articles = new PageState[ProgressRules.HoleCount];
        private readonly PageState[] _extras = new PageState[ExtraCount];

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public Rulebook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        // 한 쪽: 없다, 새로 얻었다, 읽었다
        private enum PageState
        {
            None,
            New,
            Read,
        }

        /// <summary>당겨서 톡 쳐 보았다. 그 전에는 처음 두 홀에서 안내 손이 보인다.</summary>
        public bool HasLearnedTap { get; set; }

        /// <summary>당겨서 덮쳐 쳐 보았다 (잡기는 세지 않는다).</summary>
        public bool HasLearnedPounce { get; set; }

        /// <summary>아직 펴 보지 않은 조문이나 부칙이 있다.</summary>
        public bool HasNew => Array.IndexOf(_articles, PageState.New) >= 0 || Array.IndexOf(_extras, PageState.New) >= 0;

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public bool Has(int article)
        {
            return _articles[IndexOf(article)] != PageState.None;
        }

        public bool Has(RuleExtra extra)
        {
            return _extras[(int)extra] != PageState.None;
        }

        public bool IsNew(int article)
        {
            return _articles[IndexOf(article)] == PageState.New;
        }

        public bool IsNew(RuleExtra extra)
        {
            return _extras[(int)extra] == PageState.New;
        }

        /// <summary>조문을 얻는다. 이미 있으면 false 다.</summary>
        public bool Add(int article)
        {
            return Add(_articles, IndexOf(article));
        }

        /// <summary>부칙을 얻는다. 이미 있으면 false 다.</summary>
        public bool Add(RuleExtra extra)
        {
            return Add(_extras, (int)extra);
        }

        /// <summary>펴 보았다: 새 표시를 끈다. 얻지 않은 쪽이면 아무 일도 없다.</summary>
        public void MarkRead(int article)
        {
            MarkRead(_articles, IndexOf(article));
        }

        public void MarkRead(RuleExtra extra)
        {
            MarkRead(_extras, (int)extra);
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(ToPages(_articles, HoleNumbers.First), ToPages(_extras, 0), SaveFlag.Write(HasLearnedTap), SaveFlag.Write(HasLearnedPounce)));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Articles == null || data.Extras == null) throw new FormatException("rulebook 섹션에 조문의 목록이 없다");
            PageState[] articles = FromPages(data.Articles, HoleNumbers.First, _articles.Length);
            PageState[] extras = FromPages(data.Extras, 0, _extras.Length);
            bool hasLearnedTap = SaveFlag.Read(data.Tap, "_tap");
            bool hasLearnedPounce = SaveFlag.Read(data.Pounce, "_pounce");
            Array.Copy(articles, _articles, articles.Length);
            Array.Copy(extras, _extras, extras.Length);
            HasLearnedTap = hasLearnedTap;
            HasLearnedPounce = hasLearnedPounce;
        }

        private static int IndexOf(int article)
        {
            if (!ProgressRules.IsValid(article)) throw new ArgumentOutOfRangeException(nameof(article), article, "없는 조문이다");
            return article - HoleNumbers.First;
        }

        private static bool Add(PageState[] pages, int index)
        {
            if (pages[index] != PageState.None) return false;
            pages[index] = PageState.New;
            return true;
        }

        private static void MarkRead(PageState[] pages, int index)
        {
            if (pages[index] == PageState.New) pages[index] = PageState.Read;
        }

        private static List<Page> ToPages(PageState[] states, int first)
        {
            var pages = new List<Page>();
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i] != PageState.None) pages.Add(new Page(first + i, SaveFlag.Write(states[i] == PageState.Read)));
            }

            return pages;
        }

        private static PageState[] FromPages(List<Page> pages, int first, int count)
        {
            var states = new PageState[count];
            foreach (Page page in pages)
            {
                int index = page.Number - first;
                if (index < 0 || index >= count || states[index] != PageState.None) throw new FormatException("없거나 두 번 적힌 조문이다: " + page.Number);
                states[index] = SaveFlag.Read(page.IsRead, "_read") ? PageState.Read : PageState.New;
            }

            return states;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다 (CourseProgress 와 같다).
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<Page> _articles = new List<Page> { new Page() };
            [SerializeField] private List<Page> _extras = new List<Page> { new Page() };
            [SerializeField] private int _tap = SaveFlag.Missing;
            [SerializeField] private int _pounce = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(List<Page> articles, List<Page> extras, int tap, int pounce)
            {
                _articles = articles;
                _extras = extras;
                _tap = tap;
                _pounce = pounce;
            }

            public List<Page> Articles => _articles;
            public List<Page> Extras => _extras;
            public int Tap => _tap;
            public int Pounce => _pounce;
        }

        [Serializable]
        private sealed class Page
        {
            [SerializeField] private int _number = SaveFlag.Missing;
            [SerializeField] private int _read = SaveFlag.Missing;

            public Page()
            {
            }

            public Page(int number, int read)
            {
                _number = number;
                _read = read;
            }

            public int Number => _number;
            public int IsRead => _read;
        }
    }
}
