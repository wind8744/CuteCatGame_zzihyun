using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Progress
{
    /// <summary>
    /// 저장 섹션 `campaign`: 대회의 판마다 이겼는지와 순한 맛으로 이겼는지, 내리 진 횟수와 도움을 권할 셈, 엔딩을 봤는지 (허브 §14.2).
    /// 버전 2 부터 판마다 `_stumbles` 가 있다. 버전 1 의 저장은 진 횟수를 그대로 옮겨 읽는다.
    /// 해금은 여기서 계산하고 (CupBoard) 따로 적지 않는다. 값이 바뀌면 곧바로 저장한다.
    /// 이 빌드가 모르는 판도 읽은 그대로 다시 적는다.
    /// </summary>
    public sealed class CampaignProgress : ISaveable
    {
        public const string SectionId = "campaign";
        public const int Version = 2;

        // 판마다 넘어진 횟수(_stumbles)를 적기 시작한 버전
        private const int StumblesVersion = 2;

        private readonly SaveSystem _saves;
        private readonly List<Round> _rounds = new List<Round>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public CampaignProgress(SaveSystem saves)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _saves.Register(this);
        }

        /// <summary>엔딩을 봤거나 건너뛰었다.</summary>
        public bool IsEndingSeen { get; private set; }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public bool IsWon(string round)
        {
            Round found = Find(round);
            return found != null && found.IsWon;
        }

        /// <summary>순한 맛으로만 이긴 판인가. 보통으로 이기면 지워진다.</summary>
        public bool IsGentleWin(string round)
        {
            Round found = Find(round);
            return found != null && found.IsWon && found.IsGentle;
        }

        /// <summary>마지막으로 이긴 뒤에 이 판에서 내리 진 횟수.</summary>
        public int LossesIn(string round)
        {
            Round found = Find(round);
            return found != null ? found.Losses : 0;
        }

        /// <summary>
        /// 마지막으로 이긴 뒤에 이 판에서 넘어진 횟수: 진 경기(여러 경기짜리 판이면 경기마다)와 하던 경기를 처음부터 다시 한 횟수.
        /// "순한 맛으로 다시" 를 권할 때만 본다. 패배 기록(LossesIn)과 다르다.
        /// </summary>
        public int StumblesIn(string round)
        {
            Round found = Find(round);
            return found != null ? found.Stumbles : 0;
        }

        /// <summary>그 판을 이겼다. 보통으로 이긴 판을 순한 맛으로 다시 이겨도 표시가 돌아오지 않는다.</summary>
        public void Win(string round, bool isGentle)
        {
            Round entry = FindOrAdd(round);
            entry.Set(true, isGentle && (!entry.IsWon || entry.IsGentle), 0, 0);
            _saves.Save();
        }

        /// <summary>그 판을 졌다 (여러 경기짜리면 판이 갈린 마지막 경기). 이미 이긴 판이면 이긴 것은 그대로다.</summary>
        public void Lose(string round)
        {
            Round entry = FindOrAdd(round);
            entry.Set(entry.IsWon, entry.IsGentle, Next(entry.Losses), Next(entry.Stumbles));
            _saves.Save();
        }

        /// <summary>판은 아직 갈리지 않았지만 넘어졌다: 여러 경기짜리 판의 한 경기를 졌거나, 하던 경기를 처음부터 다시 했다. 패배 기록은 그대로다.</summary>
        public void Stumble(string round)
        {
            Round entry = FindOrAdd(round);
            entry.Set(entry.IsWon, entry.IsGentle, entry.Losses, Next(entry.Stumbles));
            _saves.Save();
        }

        public void FinishEnding()
        {
            if (IsEndingSeen) return;
            IsEndingSeen = true;
            _saves.Save();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_rounds, SaveFlag.Write(IsEndingSeen)));
        }

        // 다 읽고 확인한 뒤에만 옮긴다: 가운데서 던져도 반쯤 읽은 진행이 남지 않는다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Rounds == null) throw new FormatException("campaign 섹션에 판의 목록이 없다");
            bool isEndingSeen = SaveFlag.Read(data.Ending, "_ending");
            for (int i = 0; i < data.Rounds.Count; i++)
            {
                Round round = data.Rounds[i];
                if (version < StumblesVersion) round.FillStumbles();
                round.Check();
                for (int j = 0; j < i; j++)
                {
                    if (data.Rounds[j].Id == round.Id) throw new FormatException("같은 판이 두 번 있다: " + round.Id);
                }
            }

            _rounds.Clear();
            _rounds.AddRange(data.Rounds);
            IsEndingSeen = isEndingSeen;
        }

        private static int Next(int count)
        {
            return count < int.MaxValue ? count + 1 : count;
        }

        private Round Find(string id)
        {
            for (int i = 0; i < _rounds.Count; i++)
            {
                if (_rounds[i].Id == id) return _rounds[i];
            }

            return null;
        }

        private Round FindOrAdd(string id)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("판의 이름이 비어 있다", nameof(id));
            Round found = Find(id);
            if (found != null) return found;
            var added = new Round(id);
            _rounds.Add(added);
            return added;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다.
        [Serializable]
        private sealed class Data
        {
            // JsonUtility 는 빠진 목록을 빈 목록으로 채운다. 쓸 수 없는 항목 하나를 두면 키가 빠졌을 때 그것이 남아 걸린다.
            [SerializeField] private List<Round> _rounds = new List<Round> { new Round() };
            [SerializeField] private int _ending = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(List<Round> rounds, int ending)
            {
                _rounds = rounds;
                _ending = ending;
            }

            public List<Round> Rounds => _rounds;
            public int Ending => _ending;
        }

        [Serializable]
        private sealed class Round
        {
            [SerializeField] private string _id;
            [SerializeField] private int _won = SaveFlag.Missing;
            [SerializeField] private int _gentle = SaveFlag.Missing;
            [SerializeField] private int _losses = SaveFlag.Missing;
            [SerializeField] private int _stumbles = SaveFlag.Missing;

            public Round()
            {
            }

            public Round(string id)
            {
                _id = id;
                Set(false, false, 0, 0);
            }

            public string Id => _id;
            public bool IsWon => SaveFlag.Read(_won, nameof(_won));
            public bool IsGentle => SaveFlag.Read(_gentle, nameof(_gentle));
            public int Losses => _losses;
            public int Stumbles => _stumbles;

            public void Set(bool isWon, bool isGentle, int losses, int stumbles)
            {
                _won = SaveFlag.Write(isWon);
                _gentle = SaveFlag.Write(isGentle);
                _losses = losses;
                _stumbles = stumbles;
            }

            /// <summary>버전 1 의 저장에는 넘어진 횟수가 없다: 진 판마다 적어도 한 번은 넘어졌으므로 진 횟수를 옮긴다.</summary>
            public void FillStumbles()
            {
                _stumbles = _losses;
            }

            public void Check()
            {
                if (string.IsNullOrEmpty(_id)) throw new FormatException("판의 이름이 비어 있다");
                if (_losses < 0) throw new FormatException("진 횟수가 이상하다: " + _id + " = " + _losses);
                if (_stumbles < 0) throw new FormatException("넘어진 횟수가 이상하다: " + _id + " = " + _stumbles);

                // 둘 다 먼저 읽는다: 한쪽만 읽고 넘어가면 쓸 수 없는 값이 나중에 화면에서 던진다
                bool isWon = IsWon;
                bool isGentle = IsGentle;
                if (isGentle && !isWon) throw new FormatException("이기지 않은 판에 순한 맛 표시가 있다: " + _id);
            }
        }
    }
}
