using System;
using System.Globalization;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 자동 대전의 실행 인자 (M2 S5a). 모양은 `-makjaDuel host port=47001 matches=20 seed=7 delay=40 jitter=10 loss=2 out=/폴더 tag=h1` 이다:
    /// 깃발 다음이 역할 (host, guest, probe) 이고, 그 뒤로 이름=값 이 이어진다 (다른 깃발이 나오면 끝).
    /// 사람이 셋·넷인 방은 모든 기기에 `people=4` 를 주고 (방장이 그 수가 찰 때까지 기다린다), 자리를 고르려면 `seat=1` 을 준다 (협동: 손님이 방장의 팀으로 간다).
    /// iOS 시뮬레이터처럼 인자를 주기 어려운 곳에서는 같은 글을 환경 변수 MAKJA_DUEL 에 넣는다 (`SIMCTL_CHILD_MAKJA_DUEL`).
    /// </summary>
    public sealed class DuelArgs
    {
        /// <summary>이 깃발이 없으면 자동 대전이 아니다: 앱이 평소처럼 켜진다.</summary>
        public const string Flag = "-makjaDuel";

        /// <summary>인자 대신 읽는 환경 변수. 깃발을 뺀 나머지 글이다 (`host port=47001 …`).</summary>
        public const string EnvVariable = "MAKJA_DUEL";

        private const int MaxPort = 65535;
        private const int MaxPercent = 100;
        private const int MinPeople = 2;
        private const int MaxPeople = 4;
        private const double BaseSeconds = 120.0;
        private const double SecondsPerMatch = 180.0;

        public DuelRole Role { get; private set; }

        /// <summary>방 코드가 되는 포트. 방장은 이 포트에 묶고 (0 이면 운영체제가 고른다) 손님은 이 포트로 들어간다.</summary>
        public int Port { get; set; }

        /// <summary>
        /// 할 경기 수. 한 팀에 사람이 둘인 방에서는 시리즈 (3판 2선승) 하나가 한 경기다. 방장의 값이 쓰이고, 손님은 제 값만큼 하면 나간다 (모두 같게 준다).
        /// </summary>
        public int Matches { get; private set; } = 1;

        /// <summary>방의 사람 수 (2–4, 방장 포함). 방장은 이만큼 모여야 시작하고, 그보다 줄면 잃은 것으로 본다. 모든 기기에 같게 준다.</summary>
        public int People { get; set; } = MinPeople;

        /// <summary>앉을 방의 자리 (0–3: 0·1 이 팀 0, 2·3 이 팀 1). −1 이면 방장이 앉혀 준 자리에 그대로 있는다 (팀을 번갈아 채운다).</summary>
        public int Seat { get; set; } = -1;

        /// <summary>방의 씨앗 (방장). 0 이면 러너가 시계에서 하나 고른다.</summary>
        public uint Seed { get; private set; }

        /// <summary>흉내 지연과 흔들림 (밀리초), 손실 (백분율). 이 기기가 보내는 묶음에 건다: 둘 다 주면 왕복이 두 배다.</summary>
        public int DelayMs { get; private set; }
        public int JitterMs { get; private set; }
        public int LossPercent { get; private set; }

        /// <summary>결과 폴더. 없으면 앱의 임시 폴더 아래 duel 이다. 저장도 이 아래로 돌린다 (실제 저장 폴더를 쓰지 않는다).</summary>
        public string OutDir { get; private set; }

        /// <summary>결과 파일의 이름 (여러 쌍이 한 폴더에 쓸 때 가른다). 없으면 역할의 이름이다.</summary>
        public string Tag { get; private set; }

        /// <summary>온 일의 기한 (초). 넘으면 어느 단계에 있든 적고 끝낸다. 없으면 판 수에서 셈한다.</summary>
        public double DeadlineSeconds { get; private set; }

        /// <summary>만날 때까지의 기한 (초): 방장은 손님을, 손님은 방을 이만큼 기다린다.</summary>
        public double MeetSeconds { get; private set; } = 60.0;

        /// <summary>확정 해시를 견주는 프레임 간격. 1 이면 어긋난 첫 프레임이 나온다.</summary>
        public int HashEvery { get; private set; } = 1;

        /// <summary>
        /// 시험이 부르는 길: 역할과 판 수, 기한만 정한다. 나머지는 기본값이다 (포트는 Port 로 뒤에 준다).
        /// </summary>
        public static DuelArgs For(DuelRole role, int matches, uint seed = 0u, double deadlineSeconds = 0.0, double meetSeconds = 0.0)
        {
            var args = new DuelArgs { Role = role, Matches = matches, Seed = seed, Tag = NameOf(role) };
            args.DeadlineSeconds = deadlineSeconds > 0.0 ? deadlineSeconds : BaseSeconds + (matches * SecondsPerMatch);
            if (meetSeconds > 0.0) args.MeetSeconds = meetSeconds;
            return args;
        }

        /// <summary>
        /// 프로세스의 인자에서 읽는다. 깃발이 없으면 환경 변수를 보고, 그것도 없으면 null 이다 (자동 대전이 아니다).
        /// 모양이 틀리면 ArgumentException.
        /// </summary>
        public static DuelArgs Parse(string[] commandLine, string environment)
        {
            if (commandLine != null)
            {
                for (int i = 0; i < commandLine.Length; i++)
                {
                    if (commandLine[i] != Flag) continue;
                    int end = i + 1;
                    while (end < commandLine.Length && !commandLine[end].StartsWith("-", StringComparison.Ordinal)) end++;
                    var words = new string[end - i - 1];
                    Array.Copy(commandLine, i + 1, words, 0, words.Length);
                    return Read(words);
                }
            }

            if (string.IsNullOrWhiteSpace(environment)) return null;
            return Read(environment.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static DuelArgs Read(string[] words)
        {
            if (words.Length == 0) throw new ArgumentException("역할이 없다 (host, guest, probe)");
            var args = new DuelArgs { Role = RoleOf(words[0]) };
            for (int i = 1; i < words.Length; i++)
            {
                int cut = words[i].IndexOf('=');
                if (cut <= 0) throw new ArgumentException("이름=값 이 아니다: " + words[i]);
                args.Set(words[i].Substring(0, cut), words[i].Substring(cut + 1));
            }

            if (args.Role == DuelRole.Guest && args.Port == 0) throw new ArgumentException("손님은 port 가 있어야 한다 (방 코드)");
            if (string.IsNullOrEmpty(args.Tag)) args.Tag = NameOf(args.Role);
            if (args.DeadlineSeconds <= 0.0) args.DeadlineSeconds = BaseSeconds + (args.Matches * SecondsPerMatch);
            return args;
        }

        private void Set(string name, string value)
        {
            switch (name)
            {
                case "port":
                    Port = Whole(name, value, 0, MaxPort);
                    break;
                case "matches":
                    Matches = Whole(name, value, 1, int.MaxValue);
                    break;
                case "people":
                    People = Whole(name, value, MinPeople, MaxPeople);
                    break;
                case "seat":
                    Seat = Whole(name, value, 0, MaxPeople - 1);
                    break;
                case "seed":
                    if (!uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out uint seed)) throw new ArgumentException("seed 가 수가 아니다: " + value);
                    Seed = seed;
                    break;
                case "delay":
                    DelayMs = Whole(name, value, 0, int.MaxValue);
                    break;
                case "jitter":
                    JitterMs = Whole(name, value, 0, int.MaxValue);
                    break;
                case "loss":
                    LossPercent = Whole(name, value, 0, MaxPercent);
                    break;
                case "out":
                    OutDir = value;
                    break;
                case "tag":
                    Tag = value;
                    break;
                case "deadline":
                    DeadlineSeconds = Whole(name, value, 1, int.MaxValue);
                    break;
                case "meet":
                    MeetSeconds = Whole(name, value, 1, int.MaxValue);
                    break;
                case "hashEvery":
                    HashEvery = Whole(name, value, 1, int.MaxValue);
                    break;
                default:
                    throw new ArgumentException("모르는 인자: " + name);
            }
        }

        private static int Whole(string name, string value, int min, int max)
        {
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number < min || number > max)
            {
                throw new ArgumentException(name + " 의 값이 범위 밖이다: " + value);
            }

            return number;
        }

        private static DuelRole RoleOf(string word)
        {
            switch (word)
            {
                case "host":
                    return DuelRole.Host;
                case "guest":
                    return DuelRole.Guest;
                case "probe":
                    return DuelRole.Probe;
                default:
                    throw new ArgumentException("모르는 역할: " + word);
            }
        }

        private static string NameOf(DuelRole role)
        {
            return role == DuelRole.Host ? "host" : (role == DuelRole.Guest ? "guest" : "probe");
        }
    }
}
