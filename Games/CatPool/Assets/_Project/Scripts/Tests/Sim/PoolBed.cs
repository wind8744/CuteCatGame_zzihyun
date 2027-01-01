using System.IO;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>시험이 쓰는 판. 수치와 당구대는 게임과 같은 글에서 읽고, 공은 시험이 놓는다.</summary>
    internal static class PoolBed
    {
        /// <summary>보통 대의 구멍 번호. 왼아래부터 시계 방향이다.</summary>
        public const int NearLeft = 0;
        public const int MidLeft = 1;
        public const int FarLeft = 2;
        public const int FarRight = 3;
        public const int MidRight = 4;
        public const int NearRight = 5;
        private const string Folder = "Assets/_Project/Scripts/Editor/Data/";

        public static PoolTuning Tuning => PoolTuningText.Parse(Read("PoolTuning"));

        public static string[] RivalNames
        {
            get
            {
                string[] files = Directory.GetFiles(Folder + "Rivals", "*.txt");
                for (int i = 0; i < files.Length; i++) files[i] = Path.GetFileNameWithoutExtension(files[i]);
                System.Array.Sort(files, System.StringComparer.Ordinal);
                return files;
            }
        }

        public static Hand NormalHand => HandText.Parse(Read("Hands/Normal"));

        public static Rival Rival(string name) => RivalText.Parse(Read("Rivals/" + name));

        public static MatchSetup Setup(Rival rival)
        {
            PoolTuning tuning = Tuning;
            return new MatchSetup(tuning, Table(rival.Table), Rack(rival.Rack), tuning.PawReach, rival.Reach);
        }

        public static MatchSetup Setup(string table = "Plain", string rack = "Paw", bool hasCats = true)
        {
            PoolTuning tuning = Tuning;
            return new MatchSetup(tuning, Table(table), Rack(rack), tuning.PawReach, tuning.PawReach, hasCats);
        }

        /// <summary>흰 공만 있는 판. 0번 편이 칠 차례고 고양이는 양옆 가운데에 앉아 있다.</summary>
        public static PoolMatch Empty(double cueX, double cueY, MatchSetup setup = null)
        {
            var match = new PoolMatch(setup ?? Setup());
            for (int ball = 1; ball < match.Balls.Count; ball++) match.Balls.Remove(ball);
            match.Balls.Put(BallSet.Cue, cueX, cueY);
            return match;
        }

        /// <summary>공을 거의 안 움직이는 샷. 멎은 뒤의 일만 볼 때 쓴다.</summary>
        public static Shot Nudge => Shot.Toward(0.0, 1.0, 0.05);

        /// <summary>한 점에서 다른 점 쪽으로.</summary>
        public static Shot Aim(PoolMatch match, double x, double y, double speed)
        {
            return Shot.Toward(x - match.Balls.X(BallSet.Cue), y - match.Balls.Y(BallSet.Cue), speed);
        }

        public static PoolTable Table(string name) => PoolTableText.Parse(Read("Tables/" + name));

        public static Rack Rack(string name) => RackText.Parse(Read("Racks/" + name));

        private static string Read(string name) => File.ReadAllText(Folder + name + ".txt");
    }
}
