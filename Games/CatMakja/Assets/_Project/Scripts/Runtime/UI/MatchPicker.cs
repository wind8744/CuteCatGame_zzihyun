using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 대진 카드에서 맵과 상대를 다음 것으로 바꾸는 단추 둘. 대회(M1 S5)가 들어오기 전까지 넷째 맵까지 해 보는 임시 길이다.
    /// 무엇을 골랐는지는 경기가 기억하고, 여기서는 프레임의 값을 그리기만 한다.
    /// </summary>
    public sealed class MatchPicker : MonoBehaviour
    {
        private const int Unset = -1;

        [SerializeField] private Button _courseButton;
        [SerializeField] private Button _rivalsButton;

        // 맵의 이름 (MapKind 의 순서)과 그 맵의 몇째 코스인지
        [SerializeField] private CanvasGroup[] _mapNames = Array.Empty<CanvasGroup>();
        [SerializeField] private TMP_Text _courseNumber;

        // 상대마다 미리 차려 둔 두 팀의 그림
        [SerializeField] private GameObject[] _teams = Array.Empty<GameObject>();

        private EventBus _bus;
        private int _shownMap = Unset;
        private int _shownNumber = Unset;
        private int _shownRivals = Unset;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _courseButton.onClick.AddListener(OnCourseClicked);
            _rivalsButton.onClick.AddListener(OnRivalsClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _courseButton.onClick.RemoveListener(OnCourseClicked);
            _rivalsButton.onClick.RemoveListener(OnRivalsClicked);
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            if (frame.Stage != MatchStage.Lineup) return;
            int map = (int)frame.Map;
            if (map != _shownMap)
            {
                _shownMap = map;
                for (int i = 0; i < _mapNames.Length; i++) _mapNames[i].alpha = i == map ? 1f : 0f;
            }

            if (frame.CourseNumber != _shownNumber)
            {
                _shownNumber = frame.CourseNumber;
                _courseNumber.text = NumberText.Whole(frame.CourseNumber);
            }

            if (frame.Rivals == _shownRivals) return;
            _shownRivals = frame.Rivals;
            for (int i = 0; i < _teams.Length; i++) _teams[i].SetActive(i == frame.Rivals);
        }

        private void OnCourseClicked()
        {
            _bus.Publish(new MatchChoiceRequested(MatchChoice.Course));
        }

        private void OnRivalsClicked()
        {
            _bus.Publish(new MatchChoiceRequested(MatchChoice.Rivals));
        }
    }
}
