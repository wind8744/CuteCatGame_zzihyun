using System;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 기기 설정 파일의 섹션 `commentary`: 고른 중계 말투. 이 게임에만 있는 설정이라 공통 DeviceSettings 에 넣지 않고,
    /// 취향이라 진행과 같은 파일(게임 저장)에도 넣지 않는다. 두 섹션이 한 파일에 나란히 산다. 값이 바뀌면 곧바로 저장한다.
    /// </summary>
    public sealed class CommentarySettings : ISaveable
    {
        public const string SectionId = "commentary";
        public const int Version = 1;

        private readonly SaveSystem _store;

        // 파일에는 이름으로 적는다: 차례가 바뀌어도 고른 것이 그대로다
        private string _tone = nameof(CommentaryTone.Solemn);

        /// <summary>기기 설정의 store 에 자신을 등록한다 (등록이 저장된 값을 복원한다). null 이면 파일 없이 메모리에만 둔다.</summary>
        public CommentarySettings(SaveSystem store)
        {
            _store = store;
            _store?.Register(this);
        }

        /// <summary>고른 말투. 이 빌드가 모르는 이름이면 기본값이다 (이름은 다시 고를 때까지 남는다).</summary>
        public CommentaryTone Tone
        {
            get
            {
                foreach (CommentaryTone tone in Enum.GetValues(typeof(CommentaryTone)))
                {
                    if (tone.ToString() == _tone) return tone;
                }

                return CommentaryTone.Solemn;
            }
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public void Choose(CommentaryTone tone)
        {
            string name = tone.ToString();
            if (name == _tone) return;
            _tone = name;
            _store?.Save();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_tone));
        }

        // 읽을 수 없으면 던지지 않고 기본값이다: 말투 하나 때문에 기기 설정 파일이 손상으로 다뤄지지 않게 (DeviceSettings 와 같다)
        public void RestoreState(int version, string json)
        {
            _tone = nameof(CommentaryTone.Solemn);
            try
            {
                Data data = JsonUtility.FromJson<Data>(json);
                if (data != null && !string.IsNullOrEmpty(data.Tone)) _tone = data.Tone;
            }
            catch (ArgumentException exception)
            {
                CatLog.Warn("[CommentarySettings] BrokenJson: 말투를 읽을 수 없어 기본값을 쓴다: " + exception.Message);
            }
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private string _tone;

            public Data()
            {
            }

            public Data(string tone)
            {
                _tone = tone;
            }

            public string Tone => _tone;
        }
    }
}
