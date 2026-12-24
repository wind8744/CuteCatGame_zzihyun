using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 저장 섹션 `seen`: 새 표시를 끈 것 (허브 §9.2, §16.4). 공 모음에서 본 공과 오늘의 홀의 창을 열어 봤는지다. 조문의 새 표시는 Rulebook 이 갖는다.
    /// 새것인지는 얻은 것에서 본 것을 빼서 안다: 소식을 놓치거나 "나중에" 로 얻어도 표시가 남는다. 아무것도 보기 전에는 섹션을 쓰지 않는다. 바뀌면 곧바로 저장한다.
    /// </summary>
    public sealed class SeenNews : ISaveable
    {
        public const string SectionId = "seen";
        public const int Version = 1;

        // 방울공은 처음부터 있어서 새것이 아니다
        private const BallKind FirstReward = BallKind.Yarn;

        private readonly SaveSystem _saves;
        private readonly CourseProgress _course;
        private readonly bool[] _balls = new bool[(int)BallKind.Moon + 1];
        private bool _hasSeenDaily;
        private bool _isDailyTold;

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public SeenNews(SaveSystem saves, CourseProgress course)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _course = course ?? throw new ArgumentNullException(nameof(course));
            _saves.Register(this);
        }

        /// <summary>얻고 아직 공 모음에서 보지 않은 공이 있다.</summary>
        public bool HasNewBall
        {
            get
            {
                for (BallKind ball = FirstReward; ball <= BallKind.Moon; ball++)
                {
                    if (IsNew(ball)) return true;
                }

                return false;
            }
        }

        /// <summary>오늘의 홀이 열렸고 아직 그 창을 열지 않았다.</summary>
        public bool IsDailyNew => !_hasSeenDaily && ProgressRules.IsDailyOpen(_course.Marks);

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>얻고 아직 보지 않은 공인가.</summary>
        public bool IsNew(BallKind ball)
        {
            return ball >= FirstReward && !_balls[(int)ball] && _course.Owns(ball);
        }

        /// <summary>공 모음을 보았다: 지금 가진 공의 새 표시를 모두 끈다.</summary>
        public void SeeBalls()
        {
            bool isChanged = false;
            for (BallKind ball = FirstReward; ball <= BallKind.Moon; ball++)
            {
                if (!IsNew(ball)) continue;
                _balls[(int)ball] = true;
                isChanged = true;
            }

            if (isChanged) _saves.Save();
        }

        /// <summary>오늘의 홀이 새로 열린 것을 알릴 때면 true. 앱을 켠 동안 한 번이고, 저장하지 않는다.</summary>
        public bool TryTellDaily()
        {
            if (_isDailyTold || !IsDailyNew) return false;
            _isDailyTold = true;
            return true;
        }

        /// <summary>오늘의 홀의 창을 열었다.</summary>
        public void SeeDaily()
        {
            if (!IsDailyNew) return;
            _hasSeenDaily = true;
            _saves.Save();
        }

        public string CaptureState()
        {
            var balls = new List<int>();
            for (int i = 0; i < _balls.Length; i++)
            {
                if (_balls[i]) balls.Add(i);
            }

            return balls.Count == 0 && !_hasSeenDaily ? null : JsonUtility.ToJson(new Data(balls, SaveFlag.Write(_hasSeenDaily)));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Balls == null) throw new FormatException("seen 섹션에 공의 목록이 없다");
            var balls = new bool[_balls.Length];
            foreach (int ball in data.Balls)
            {
                if (ball < (int)FirstReward || ball >= balls.Length || balls[ball]) throw new FormatException("없거나 두 번 적힌 공이다: " + ball);
                balls[ball] = true;
            }

            bool hasSeenDaily = SaveFlag.Read(data.Daily, "_daily");
            Array.Copy(balls, _balls, balls.Length);
            _hasSeenDaily = hasSeenDaily;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다 (CourseProgress 와 같다).
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<int> _balls = new List<int> { SaveFlag.Missing };
            [SerializeField] private int _daily = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(List<int> balls, int daily)
            {
                _balls = balls;
                _daily = daily;
            }

            public List<int> Balls => _balls;
            public int Daily => _daily;
        }
    }
}
