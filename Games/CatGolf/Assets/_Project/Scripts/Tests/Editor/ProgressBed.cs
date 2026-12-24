using System;
using System.Collections.Generic;
using System.IO;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>임시 폴더의 저장과 그 위의 섹션, 흐름 한 벌. Open 이 앱을 새로 켠 것이다. 시계와 시간대는 가짜다.</summary>
    internal sealed class ProgressBed : IDisposable
    {
        public const long Start = 1_700_000_000L;
        public const string Stamp = "0x0123456789ABCDEF";

        public ProgressBed()
        {
            Folder = Path.Combine(Path.GetTempPath(), "CatGolfTests", Guid.NewGuid().ToString("N"));
            Open();
        }

        public string Folder { get; }
        public long Now { get; set; } = Start;
        public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Utc;
        public SaveSystem Saves { get; private set; }
        public CourseProgress Course { get; private set; }
        public Rulebook Rules { get; private set; }
        public BallChoice Balls { get; private set; }
        public GhostBook Ghosts { get; private set; }
        public DailyDiary Diary { get; private set; }
        public SeenNews Seen { get; private set; }
        public DayClock Clock { get; private set; }
        public GolfLedger Ledger { get; private set; }
        public GameFlow Flow { get; private set; }
        public string MainFile => Path.Combine(Folder, SaveSystem.FileName);
        public string BackupFile => MainFile + ".bak";
        public string TempFile => MainFile + ".tmp";

        /// <summary>그 타수의 판. 굴러가는지는 따지지 않는다.</summary>
        public static StrokeRecord[] Round(int strokes)
        {
            var records = new StrokeRecord[strokes];
            for (int i = 0; i < strokes; i++) records[i] = new StrokeRecord(new ShotInput((ushort)(100 + i), 8800), 0, default);
            return records;
        }

        public void Open()
        {
            Saves = new SaveSystem(Folder, () => Now);
            Course = new CourseProgress(Saves);
            Rules = new Rulebook(Saves);
            Balls = new BallChoice(Saves, Course);
            Ghosts = new GhostBook(Saves);
            Diary = new DailyDiary(Saves);
            Seen = new SeenNews(Saves, Course);
            Clock = new DayClock(() => Now, () => Zone);
            Ledger = new GolfLedger(Saves, Course, Rules, Ghosts, Diary);
            Flow = new GameFlow(Course, Rules, Ledger, Clock);
        }

        /// <summary>파일을 모두 치운다. 메모리의 것은 그대로다.</summary>
        public void Wipe()
        {
            foreach (string file in Directory.GetFiles(Folder)) File.Delete(file);
        }

        public string ReadMain()
        {
            return File.ReadAllText(MainFile);
        }

        public bool HasFileWith(string text)
        {
            return Array.Exists(Directory.GetFiles(Folder), file => File.ReadAllText(file) == text);
        }

        /// <summary>지금 홀을 그 타수로 넣는다 (파는 2).</summary>
        public HoleNews Finish(int strokes)
        {
            for (int i = 1; i <= strokes; i++) Flow.CountTap(i);
            return Flow.Finish(new HoleResult(Flow.HoleNumber, 2, strokes), Stamp, Round(strokes));
        }

        /// <summary>1번부터 그 홀까지 저마다 그 타수로 넣는다.</summary>
        public List<HoleNews> FinishThrough(int last, int strokes)
        {
            var news = new List<HoleNews>();
            for (int number = HoleNumbers.First; number <= last; number++)
            {
                Flow.GoTo(number);
                news.Add(Finish(strokes));
            }

            return news;
        }

        public void Dispose()
        {
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        }
    }
}
