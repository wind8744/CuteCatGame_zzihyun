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

        /// <summary>장치를 뺀 홀의 한 수 (전문, 사람)와, 덮치기 없는 사람의 한 수.</summary>
        public double BareExpert { get; set; } = double.NaN;
        public double BareHuman { get; set; } = double.NaN;
        public double BarePlain { get; set; } = double.NaN;

        /// <summary>장치를 빼면 생기거나 사라지는 길 (전문의 확률이 달라지는 만큼 가운데 가장 큰 것).</summary>
        public double RouteChange { get; set; } = double.NaN;

        /// <summary>긴 홀: 고르는 봇이 두 타 안에 끝낸 비율, 평균 타수, 덮치기 없는 봇의 평균 타수, 장치를 뺀 홀의 두 타 비율.</summary>
        public double Two { get; set; } = double.NaN;
        public double Plan { get; set; } = double.NaN;
        public double PlanPlain { get; set; } = double.NaN;
        public double BareTwo { get; set; } = double.NaN;

        public bool IsLong => Long > 0.0;

        /// <summary>장치를 빼 본 홀인가.</summary>
        public bool HasGimmick => !double.IsNaN(BareExpert);

        /// <summary>`Par=2 Long=0 …` 를 읽는다. 모르는 이름이나 수가 아닌 값이면 던진다.</summary>
        public static HoleScore Parse(IEnumerable<string> words)
        {
            var score = new HoleScore();
            foreach (string word in words)
            {
                int equal = word.IndexOf(Equal);
                PropertyInfo property = equal > 0 ? typeof(HoleScore).GetProperty(word.Substring(0, equal)) : null;
                if (property == null || !property.CanWrite || !double.TryParse(word.Substring(equal + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    throw new FormatException("잰 값은 `이름=수` 다: " + word);
                }

                property.SetValue(score, value);
            }

            return score;
        }

        /// <summary>선언한 차례대로 적는다.</summary>
        public string Format()
        {
            var text = new StringBuilder();
            foreach (PropertyInfo property in typeof(HoleScore).GetProperties())
            {
                if (!property.CanWrite) continue;
                var value = (double)property.GetValue(this);
                if (double.IsNaN(value)) continue;
                if (text.Length > 0) text.Append(' ');
                text.Append(property.Name).Append(Equal).Append(value.ToString(NumberFormat, CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }
    }
}
