using System;
using System.Collections.Generic;
using System.Globalization;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 사람이 읽는 홀의 글을 읽는다 (허브 §16.2, 문법은 M1 부록). 한 줄에 하나이고, 한 줄로 이어 쓸 때는 `/` 가 줄바꿈이다.
    /// `!` 줄은 이 홀의 장치라 장치를 빼 보는 시험에서 빠지고, `?` 줄은 그때만 들어온다.
    /// </summary>
    public static class HoleText
    {
        private const string GimmickMark = "!";
        private const string StandInMark = "?";
        private const string CloseWord = "close";
        private const char Comment = '#';

        /// <summary>글을 읽는다. withoutGimmick 이면 장치를 뺀 홀이다.</summary>
        public static HoleData Parse(string text, bool withoutGimmick = false)
        {
            var reader = new Reader();
            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string line = comment >= 0 ? raw.Substring(0, comment) : raw;
                foreach (string part in line.Split('/'))
                {
                    string[] words = part.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (words.Length == 0) continue;
                    int first = 0;
                    if (words[0] == GimmickMark || words[0] == StandInMark)
                    {
                        if (withoutGimmick == (words[0] == GimmickMark)) continue;
                        first = 1;
                    }

                    reader.Read(new Line(part.Trim(), words, first));
                }
            }

            return reader.Finish();
        }

        /// <summary>장치를 빼 보는 시험이 있는 홀인가.</summary>
        public static bool HasGimmick(string text)
        {
            foreach (string raw in text.Split('\n', '/'))
            {
                string line = raw.TrimStart();
                if (line.StartsWith(GimmickMark, StringComparison.Ordinal) || line.StartsWith(StandInMark, StringComparison.Ordinal)) return true;
            }

            return false;
        }

        private readonly struct Line
        {
            private readonly string _text;
            private readonly string[] _words;
            private readonly int _first;

            public Line(string text, string[] words, int first)
            {
                _text = text;
                _words = words;
                _first = first;
            }

            public string Name => Word(0);
            public int Count => _words.Length - _first;

            public string Word(int index)
            {
                if (_first + index >= _words.Length) throw Error("값이 모자라다");
                return _words[_first + index];
            }

            public double Number(int index)
            {
                if (!double.TryParse(Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) throw Error("수가 아니다: " + Word(index));
                return value;
            }

            public void Expect(int count)
            {
                if (Count != count) throw Error("값의 수가 " + count + " 이 아니다");
            }

            public FormatException Error(string message)
            {
                return new FormatException("홀의 글: " + message + " (" + _text + ")");
            }
        }

        private sealed class Reader
        {
            private readonly HoleData _hole = new HoleData();
            private readonly List<WallSegment> _walls = new List<WallSegment>();
            private readonly List<ZoneData> _zones = new List<ZoneData>();
            private readonly List<MochiData> _mochis = new List<MochiData>();
            private readonly List<PusherData> _nabis = new List<PusherData>();
            private readonly List<PusherData> _kkamis = new List<PusherData>();
            private readonly List<BoxData> _boxes = new List<BoxData>();
            private bool _hasTee;
            private bool _hasCup;

            public void Read(Line line)
            {
                switch (line.Name)
                {
                    case "size":
                        line.Expect(3);
                        _hole.Width = line.Number(1);
                        _hole.Height = line.Number(2);
                        break;
                    case "par":
                        line.Expect(2);
                        _hole.Par = (int)line.Number(1);
                        break;
                    case "tee":
                        line.Expect(3);
                        _hole.TeeX = line.Number(1);
                        _hole.TeeY = line.Number(2);
                        _hasTee = true;
                        break;
                    case "cup":
                        line.Expect(3);
                        _hole.CupX = line.Number(1);
                        _hole.CupY = line.Number(2);
                        _hasCup = true;
                        break;
                    case "wall":
                        ReadWall(line);
                        break;
                    case "box":
                        ReadBlock(line);
                        break;
                    case "water":
                        ReadZone(line, ZoneKind.Water);
                        break;
                    case "sand":
                        ReadZone(line, ZoneKind.Sand);
                        break;
                    case "foil":
                        ReadZone(line, ZoneKind.Foil);
                        break;
                    case "sun":
                        ReadZone(line, ZoneKind.Sun);
                        break;
                    case "nip":
                        ReadZone(line, ZoneKind.Catnip);
                        break;
                    case "slope":
                        ReadZone(line, ZoneKind.Slope);
                        break;
                    case "mochi":
                        line.Expect(4);
                        _mochis.Add(new MochiData(line.Number(1), line.Number(2), line.Number(3)));
                        break;
                    case "nabi":
                        _nabis.Add(ReadPusher(line));
                        break;
                    case "kkami":
                        _kkamis.Add(ReadPusher(line));
                        break;
                    case "tele":
                        line.Expect(6);
                        _boxes.Add(new BoxData(line.Number(1), line.Number(2), line.Number(3), line.Number(4), line.Number(5)));
                        break;
                    default:
                        throw line.Error("모르는 말");
                }
            }

            public HoleData Finish()
            {
                if (_hole.Width <= 0.0 || _hole.Height <= 0.0) throw new FormatException("홀의 글: size 가 없다");
                if (!_hasTee || !_hasCup) throw new FormatException("홀의 글: tee 나 cup 이 없다");
                _hole.Walls = _walls.ToArray();
                _hole.Zones = _zones.ToArray();
                _hole.Mochis = _mochis.ToArray();
                _hole.Nabis = _nabis.ToArray();
                _hole.Kkamis = _kkamis.ToArray();
                _hole.Boxes = _boxes.ToArray();
                return _hole;
            }

            // wall high|low x y x y … [close]
            private void ReadWall(Line line)
            {
                bool isHigh = ReadHeight(line);
                bool isClosed = line.Word(line.Count - 1) == CloseWord;
                int numbers = line.Count - 2 - (isClosed ? 1 : 0);
                if (numbers < 4 || numbers % 2 != 0) throw line.Error("점은 둘 이상이고 x y 가 짝이어야 한다");
                int points = numbers / 2;
                for (int i = 0; i < (isClosed ? points : points - 1); i++)
                {
                    int next = (i + 1) % points;
                    _walls.Add(new WallSegment(line.Number(2 + 2 * i), line.Number(3 + 2 * i), line.Number(2 + 2 * next), line.Number(3 + 2 * next), isHigh));
                }
            }

            // box high|low x1 y1 x2 y2: 벽 넷으로 두른 덩이
            private void ReadBlock(Line line)
            {
                line.Expect(6);
                bool isHigh = ReadHeight(line);
                double x1 = line.Number(2);
                double y1 = line.Number(3);
                double x2 = line.Number(4);
                double y2 = line.Number(5);
                _walls.Add(new WallSegment(x1, y1, x2, y1, isHigh));
                _walls.Add(new WallSegment(x2, y1, x2, y2, isHigh));
                _walls.Add(new WallSegment(x2, y2, x1, y2, isHigh));
                _walls.Add(new WallSegment(x1, y2, x1, y1, isHigh));
            }

            private static bool ReadHeight(Line line)
            {
                switch (line.Word(1))
                {
                    case "high": return true;
                    case "low": return false;
                    default: throw line.Error("high 나 low 여야 한다");
                }
            }

            // rect x1 y1 x2 y2 | circle x y r. 비탈은 끝에 가속도 둘이 붙는다.
            private void ReadZone(Line line, ZoneKind kind)
            {
                bool isCircle = line.Word(1) == "circle";
                if (!isCircle && line.Word(1) != "rect") throw line.Error("rect 나 circle 이어야 한다");
                int end = isCircle ? 5 : 6;
                double pullX = 0.0;
                double pullY = 0.0;
                if (kind == ZoneKind.Slope)
                {
                    pullX = line.Number(end);
                    pullY = line.Number(end + 1);
                    end += 2;
                }

                line.Expect(end);
                if (!isCircle && (line.Number(2) >= line.Number(4) || line.Number(3) >= line.Number(5))) throw line.Error("네모는 왼쪽 아래, 오른쪽 위의 차례다");
                _zones.Add(isCircle
                    ? ZoneData.Circle(kind, line.Number(2), line.Number(3), line.Number(4), pullX, pullY)
                    : ZoneData.Rect(kind, line.Number(2), line.Number(3), line.Number(4), line.Number(5), pullX, pullY));
            }

            private static PusherData ReadPusher(Line line)
            {
                line.Expect(6);
                return new PusherData(line.Number(1), line.Number(2), line.Number(3), line.Number(4), line.Number(5));
            }
        }
    }
}
