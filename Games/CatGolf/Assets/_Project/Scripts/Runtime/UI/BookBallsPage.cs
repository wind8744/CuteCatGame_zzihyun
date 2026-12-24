using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;

namespace CatGames.CatGolf.UI
{
    /// <summary>규칙서의 공 모음. 얻은 공을 누르면 그 공을 쓰고, 못 얻은 공을 누르면 얻는 법이 아래에 나온다. 처음에는 다음에 나올 공의 얻는 법이다.</summary>
    public sealed class BookBallsPage : MonoBehaviour
    {
        // 거실, 마당, 골목. 골프장의 끝은 엔딩이고 골프공이 따로 있다 (BallRewards).
        private const int RewardedCourses = 3;

        [Tooltip("In the order of BallKind.")]
        [SerializeField] private BallSlot[] _slots = Array.Empty<BallSlot>();
        [SerializeField] private LocalizeStringEvent _hint;

        private CourseProgress _course;
        private BallChoice _choice;

        /// <summary>얻은 공을 골랐다.</summary>
        public event Action Chosen;

        private void OnEnable()
        {
            foreach (BallSlot slot in _slots) slot.Pressed += OnSlotPressed;
        }

        private void OnDisable()
        {
            foreach (BallSlot slot in _slots) slot.Pressed -= OnSlotPressed;
        }

        public void Show()
        {
            _course = Services.Get<CourseProgress>();
            _choice = Services.Get<BallChoice>();
            ShowSlots();
            ShowHint(NextBall());
        }

        private void ShowSlots()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                var ball = (BallKind)i;
                _slots[i].Show(ball, _course.Owns(ball), _choice.Ball == ball);
            }
        }

        // 고비를 넘으면 나올 공. 다 나왔으면 골프공, 그다음은 달이다.
        private BallKind NextBall()
        {
            for (BallKind ball = BallKind.Bell; ball <= BallKind.Moon; ball++)
            {
                if (!_course.Owns(ball)) return ball;
            }

            return BallKind.Bell;
        }

        private void ShowHint(BallKind ball)
        {
            if (_course.Owns(ball)) LabelText.Show(_hint, GameText.BallOwned);
            else if (ball == BallKind.Golf) LabelText.Show(_hint, GameText.BallGolf);
            else if (ball == BallKind.Moon) LabelText.Show(_hint, GameText.BallMoon, ProgressRules.CountStamps(_course.Marks, StampKind.Trick), ProgressRules.HoleCount);
            else if (ball != NextBall()) LabelText.Show(_hint, GameText.BallLater);
            else ShowNextHint();
        }

        private void ShowNextHint()
        {
            int step = BallRewards.NextStampStep(_course.Marks);
            bool hasCourse = false;
            for (int course = 0; course < RewardedCourses; course++) hasCourse |= !ProgressRules.IsCourseDone(_course.Marks, course);
            int left = step - ProgressRules.CountStamps(_course.Marks);
            if (step == 0) LabelText.Show(_hint, GameText.BallNextCourse);
            else if (hasCourse) LabelText.Show(_hint, GameText.BallNext, left);
            else LabelText.Show(_hint, GameText.BallNextStamps, left);
        }

        private void OnSlotPressed(BallSlot slot)
        {
            var ball = (BallKind)Array.IndexOf(_slots, slot);
            ShowHint(ball);
            if (!_choice.ChooseBall(ball)) return;
            ShowSlots();
            Chosen?.Invoke();
        }
    }
}
