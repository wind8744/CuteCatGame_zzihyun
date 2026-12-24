using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;

namespace CatGames.CatGolf.UI
{
    /// <summary>규칙서의 코스 한 장: 코스의 그림과 이름, 모은 도장, 홀 아홉. 코스 넷이 이 한 장을 돌려쓴다.</summary>
    public sealed class BookCoursePage : MonoBehaviour
    {
        [SerializeField] private Image _card;
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private LocalizeStringEvent _stamps;
        [SerializeField] private HoleSlot[] _slots = Array.Empty<HoleSlot>();
        [Tooltip("The small map of every hole, from the first.")]
        [SerializeField] private Sprite[] _maps = Array.Empty<Sprite>();

        /// <summary>열린 홀을 골랐다.</summary>
        public event Action<int> HolePicked;

        private void OnEnable()
        {
            foreach (HoleSlot slot in _slots) slot.Pressed += OnSlotPressed;
        }

        private void OnDisable()
        {
            foreach (HoleSlot slot in _slots) slot.Pressed -= OnSlotPressed;
        }

        public void Show(int course, Sprite card)
        {
            var progress = Services.Get<CourseProgress>();
            var flow = Services.Get<GameFlow>();
            int first = HoleNumbers.First + course * HoleNumbers.CourseLength;
            int stamps = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                int number = first + i;
                HoleMark mark = progress.MarkOf(number);
                stamps += mark.StampCount;
                _slots[i].Show(number, mark, flow.IsOpen(number), number == flow.ResumeHole, _maps[number - HoleNumbers.First]);
            }

            _card.sprite = card;
            LabelText.Show(_name, GameText.Course(course));
            LabelText.Show(_stamps, GameText.BookStamps, stamps, HoleNumbers.CourseLength * ProgressRules.StampsPerHole);
        }

        private void OnSlotPressed(HoleSlot slot)
        {
            if (Services.Get<GameFlow>().IsOpen(slot.Number)) HolePicked?.Invoke(slot.Number);
            else slot.Nod();
        }
    }
}
