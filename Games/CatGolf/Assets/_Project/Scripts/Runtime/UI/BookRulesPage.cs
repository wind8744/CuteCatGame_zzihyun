using System;
using UnityEngine;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatGolf.UI
{
    /// <summary>규칙서의 조문 모음: 코스마다 아홉 조씩 넉 장, 그 뒤에 부칙 한 장. 새 표시는 그 장을 보고 떠날 때 꺼진다.</summary>
    public sealed class BookRulesPage : MonoBehaviour
    {
        /// <summary>조문의 장 수. 마지막이 부칙이다.</summary>
        public const int PageCount = ProgressRules.CourseCount + 1;

        private const int NoPage = -1;

        [SerializeField] private RuleLine[] _lines = Array.Empty<RuleLine>();

        private int _shown = NoPage;

        // 창을 닫든 다른 장으로 넘기든 이 장은 꺼진다
        private void OnDisable()
        {
            MarkRead();
        }

        public void Show(int page)
        {
            MarkRead();
            _shown = page;
            var rules = Services.Get<Rulebook>();
            bool isExtras = page == ProgressRules.CourseCount;
            for (int i = 0; i < _lines.Length; i++)
            {
                bool isUsed = !isExtras || i < Rulebook.ExtraCount;
                _lines[i].gameObject.SetActive(isUsed);
                if (!isUsed) continue;
                if (isExtras) ShowExtra(_lines[i], rules, (RuleExtra)i);
                else ShowArticle(_lines[i], rules, HoleNumbers.First + page * HoleNumbers.CourseLength + i);
            }
        }

        private static void ShowArticle(RuleLine line, Rulebook rules, int article)
        {
            line.Show(GameText.BookArticle, article, rules.Has(article) ? GameText.Rule(article) : null, rules.IsNew(article));
        }

        private static void ShowExtra(RuleLine line, Rulebook rules, RuleExtra extra)
        {
            line.Show(GameText.BookExtra, (int)extra, rules.Has(extra) ? GameText.Extra(extra) : null, rules.IsNew(extra));
        }

        private void MarkRead()
        {
            if (_shown == NoPage || !Services.TryGet(out Rulebook rules)) return;
            int page = _shown;
            _shown = NoPage;
            bool hadNew = rules.HasNew;
            if (page == ProgressRules.CourseCount)
            {
                for (int i = 0; i < Rulebook.ExtraCount; i++) rules.MarkRead((RuleExtra)i);
            }
            else
            {
                int first = HoleNumbers.First + page * HoleNumbers.CourseLength;
                for (int i = 0; i < HoleNumbers.CourseLength; i++) rules.MarkRead(first + i);
            }

            if (hadNew) Services.Get<SaveSystem>().Save();
        }
    }
}
