using System;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Progress
{
    /// <summary>저장 섹션 `balls`: 고른 공과 털 (허브 §16.4). 얻은 공은 저장하지 않는다 (BallRewards). 값이 바뀌면 곧바로 저장한다.</summary>
    public sealed class BallChoice : ISaveable
    {
        public const string SectionId = "balls";
        public const int Version = 1;

        private readonly SaveSystem _saves;
        private readonly CourseProgress _course;
        private BallKind _ball = BallKind.Bell;

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public BallChoice(SaveSystem saves, CourseProgress course)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _course = course ?? throw new ArgumentNullException(nameof(course));
            _saves.Register(this);
        }

        /// <summary>쓸 공. 고른 공을 아직 못 얻었으면 (진행만 잃은 저장) 방울공이고, 고른 것은 남는다.</summary>
        public BallKind Ball => _course.Owns(_ball) ? _ball : BallKind.Bell;

        /// <summary>고른 털의 이름 ("Tuxedo"). 고르기 전에는 빈 글자이고, 빈 글자와 모르는 이름은 그리는 쪽이 기본 털로 보인다.</summary>
        public string Fur { get; private set; } = string.Empty;

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>공을 고른다. 아직 못 얻은 공이면 false 이고 그대로다.</summary>
        public bool ChooseBall(BallKind ball)
        {
            if (!_course.Owns(ball)) return false;
            if (ball == _ball) return true;
            _ball = ball;
            _saves.Save();
            return true;
        }

        public void ChooseFur(string fur)
        {
            if (string.IsNullOrEmpty(fur)) throw new ArgumentException("털의 이름이 비어 있다", nameof(fur));
            if (fur == Fur) return;
            Fur = fur;
            _saves.Save();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data((int)_ball, Fur));
        }

        // 모르는 털은 그대로 들고 있는다 (더 새 버전이 더한 것일 수 있다)
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json) ?? throw new FormatException("balls 섹션이 비어 있다");
            if (data.Ball < (int)BallKind.Bell || data.Ball > (int)BallKind.Moon) throw new FormatException("없는 공이다: " + data.Ball);
            _ball = (BallKind)data.Ball;
            Fur = data.Fur ?? string.Empty;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private int _ball = SaveFlag.Missing;
            [SerializeField] private string _fur;

            public Data()
            {
            }

            public Data(int ball, string fur)
            {
                _ball = ball;
                _fur = fur;
            }

            public int Ball => _ball;
            public string Fur => _fur;
        }
    }
}
