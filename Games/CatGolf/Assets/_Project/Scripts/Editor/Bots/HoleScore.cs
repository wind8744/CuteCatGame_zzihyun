using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 합격 기준(허브 §17.2)이 읽는 잰 값 한 벌. 도장의 글에 `이름=값` 으로 적히고, 빌더와 테스트가 다시 읽어 판정한다.
    /// 비율은 % (0–100) 이고, 재지 않은 것은 NaN 이라 적지 않는다.
    /// </summary>
    public sealed class HoleScore
    {
        private const char Equal = '=';
        private const char Dot = '.';
        private const string NumberFormat = "0.####";

        /// <summary>홀의 글에 적힌 파.</summary>
        public double Par { get; set; } = double.NaN;

        /// <summary>한 타로는 못 끝내는 홀이면 1.</summary>
        public double Long { get; set; } = double.NaN;

        /// <summary>한 수: 전문, 사람, 초보 오차로 가장 나은 길이 들어가는 비율.</summary>
        public double Expert { get; set; } = double.NaN;
        public double Human { get; set; } = double.NaN;
        public double Novice { get; set; } = double.NaN;

        /// <summary>덮치기 없는 사람 오차의 한 수.</summary>
        public double Plain { get; set; } = double.NaN;

        /// <summary>갈래가 다르고 전문이 기준만큼 넣는 길의 수 (셋까지 본다).</summary>
        public double Ways { get; set; } = double.NaN;

        /// <summary>길 셋 가운데 가장 적게 튕기는 길의 튕김. 긴 홀은 두 타로 끝낸 판의 한 타에 튕긴 수다.</summary>
        public double Bounces { get; set; } = double.NaN;

        /// <summary>고양이가 어디에나 있다면 들어갈 톡 가운데 진짜 고양이가 못 따라가는 비율.</summary>
        public double Filtered { get; set; } = double.NaN;

        /// <summary>보이는 봇의 평균 타수: 덮치기 없이, 쓰면. 앞의 것을 반올림한 것이 파다.</summary>
        public double SightPlain { get; set; } = double.NaN;
        public double Sight { get; set; } = double.NaN;

        /// <summary>보이는 봇이 첫 판에 한 타로 넣은 비율.</summary>
        public double FirstTry { get; set; } = double.NaN;

        /// <summary>보이는 봇이 덮치기를 써서 파 + 1 안에 끝낸 비율.</summary>
        public double Safe { get; set; } = double.NaN;

        /// <summary>보이는 봇이 못 끝낸 판의 수.</summary>
        public double Unfinished { get; set; } = double.NaN;

        /// <summary>보이는 봇이 아홉 타를 넘긴 판의 수. 기준은 없고 적어만 둔다.</summary>
        public double Slow { get; set; } = double.NaN;

        /// <summary>고양이가 못 가는 데에 공이 서는 톡의 수.</summary>
        public double Stranded { get; set; } = double.NaN;

        /// <summary>긴 홀: 고르는 봇이 두 타 안에 끝낸 비율, 평균 타수, 덮치기 없는 봇의 평균 타수.</summary>
        public double Two { get; set; } = double.NaN;
        public double Plan { get; set; } = double.NaN;
        public double PlanPlain { get; set; } = double.NaN;

        /// <summary>오늘의 홀에서만 잰다: 바탕 홀의 답 셋의 첫 톡을 그대로 치고 덮치기만 새로 골라 사람이 넣는 비율 가운데 가장 큰 것.</summary>
        public double OldTap { get; set; } = double.NaN;

        public bool IsLong => Long > 0.0;

        /// <summary>장치를 하나씩 뺀 홀의 값. 장치가 없는 홀은 비어 있다.</summary>
        public List<GimmickScore> Gimmicks { get; } = new List<GimmickScore>();

        /// <summary>`Par=2 Long=0 …` 를 읽는다. 모르는 이름이나 수가 아닌 값이면 던진다.</summary>
        public static HoleScore Parse(IEnumerable<string> words)
        {
            var score = new HoleScore();
            foreach (string word in words)
            {
                int equal = word.IndexOf(Equal);
                string name = equal > 0 ? word.Substring(0, equal) : string.Empty;
                int dot = name.IndexOf(Dot);
                object owner = dot > 0 ? score.GimmickOf(name.Substring(0, dot)) : (object)score;
                PropertyInfo property = owner.GetType().GetProperty(name.Substring(dot + 1));
                if (property == null || !property.CanWrite || !double.TryParse(word.Substring(equal + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    throw new FormatException("잰 값은 `이름=수` 다: " + word);
                }

                property.SetValue(owner, value);
            }

            return score;
        }

        /// <summary>선언한 차례대로 적는다.</summary>
        public string Format()
        {
            var text = new StringBuilder();
            Append(text, string.Empty, this);
            foreach (GimmickScore gimmick in Gimmicks) Append(text, gimmick.Gimmick + Dot, gimmick);
            return text.ToString();
        }

        private static void Append(StringBuilder text, string prefix, object owner)
        {
            foreach (PropertyInfo property in owner.GetType().GetProperties())
            {
                if (!property.CanWrite) continue;
                var value = (double)property.GetValue(owner);
                if (double.IsNaN(value)) continue;
                if (text.Length > 0) text.Append(' ');
                text.Append(prefix).Append(property.Name).Append(Equal).Append(value.ToString(NumberFormat, CultureInfo.InvariantCulture));
            }
        }

        private GimmickScore GimmickOf(string name)
        {
            GimmickScore score = Gimmicks.Find(other => other.Gimmick == name);
            if (score != null) return score;
            score = new GimmickScore(name);
            Gimmicks.Add(score);
            return score;
        }
    }
}
