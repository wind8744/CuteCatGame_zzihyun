using System;
using System.IO;
using UnityEditor;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>임시 폴더의 저장과 그 위의 섹션 일곱, 그리고 화면 없이 트는 판 하나. Open 이 앱을 새로 켠 것이다. 시계는 가짜다.</summary>
    internal sealed class SaveBed : IDisposable
    {
        private static readonly Footprint[] s_run = { new Footprint(500, 40, 90), new Footprint(480, 110, 95) };

        private readonly PoolFeelAsset _feel = AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel);
        private readonly PoolData _data = new PoolData(PoolPaths.DataSources);

        public SaveBed()
        {
            Folder = Path.Combine(Path.GetTempPath(), "CatPoolTests", Guid.NewGuid().ToString("N"));
            NightPlan = AssetDatabase.LoadAssetAtPath<NightAsset>(PoolPaths.Night);
            Open();
        }

        public string Folder { get; }
        public NightAsset NightPlan { get; }
        public long Now { get; set; } = 1_700_000_000L;
        public SaveSystem Saves { get; private set; }
        public NightBook Night { get; private set; }
        public MatchBook Book { get; private set; }
        public DuoBook Duo { get; private set; }
        public CaromBook Carom { get; private set; }
        public OneShotBook OneShots { get; private set; }
        public LooksChoice Looks { get; private set; }
        public FirstTips Tips { get; private set; }
        public MatchKeeper Keeper { get; private set; }

        /// <summary>지금 트는 판. 없으면 null 이다.</summary>
        public MatchPlay Play { get; private set; }

        /// <summary>내 대신 정하는 봇. 답은 판에서만 나온다.</summary>
        public PoolBot Mind { get; private set; }
        public string MainFile => Path.Combine(Folder, SaveSystem.FileName);
        public string BackupFile => MainFile + ".bak";
        public string TempFile => MainFile + ".tmp";

        /// <summary>내가 한 번 뛰어나가 남긴 것으로 치는 발자국의 수.</summary>
        public static int RunLength => s_run.Length;

        /// <summary>앱을 새로 켠다. 메모리의 것은 모두 사라지고 파일만 남는다.</summary>
        public void Open()
        {
            Saves = new SaveSystem(Folder, () => Now);
            Night = new NightBook(Saves);
            Book = new MatchBook(Saves);
            OneShots = new OneShotBook(Saves);
            Looks = new LooksChoice(Saves);
            Tips = new FirstTips(Saves);
            Duo = new DuoBook(Saves);
            Carom = new CaromBook(Saves);
            Keeper = new MatchKeeper(Saves, Night, Book, Tips);
            Play = null;
        }

        public void OpenMatch(int hour, ulong seed, bool isHard = false)
        {
            Prepare(hour, isHard);
            Play.Open(seed, Night.FirstOf(hour, isHard));
        }

        public bool TryResume()
        {
            if (!Book.HasMatch) return false;
            Prepare(Book.Hour, Book.IsHard);
            return Play.TryResume(Book.State);
        }

        public void OpenDuo(int hour, ulong seed)
        {
            PrepareDuo(hour);
            Play.Open(seed, Duo.First);
        }

        public bool TryResumeDuo()
        {
            if (!Duo.HasMatch) return false;
            PrepareDuo(Duo.Hour);
            return Play.TryResume(Duo.State);
        }

        /// <summary>내가 정할 때면 봇이 정하고, 아니면 때를 흘린다.</summary>
        public void Step(double seconds = 0.05)
        {
            if (Play.TakeOver()) return;
            if (Play.Stage == PlayStage.Seat)
            {
                Play.Sit(Mind.ChooseSeat(Play.Match));
                return;
            }

            if (Play.Stage == PlayStage.Aim)
            {
                Shot shot = Mind.Tremble(Play.Match, Mind.ChooseShot(Play.Match));
                Play.Aim(shot.DirectionX, shot.DirectionY);
                Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
                return;
            }

            Play.Tick(seconds);
        }

        public void PlayToTheEnd()
        {
            while (Play.Stage != PlayStage.Over) Step();
        }

        public MatchSetup SetupOf(int hour)
        {
            NightPlan.TryGet(hour, out RivalAsset asset);
            return asset.ToSetup(_data.Tuning, asset.ToRival());
        }

        /// <summary>파일을 모두 치운다. 메모리의 것은 그대로다.</summary>
        public void Wipe()
        {
            foreach (string file in Directory.GetFiles(Folder)) File.Delete(file);
        }

        public string ReadMain() => File.ReadAllText(MainFile);

        public bool HasFileWith(string text)
        {
            return Array.Exists(Directory.GetFiles(Folder), file => File.ReadAllText(file) == text);
        }

        public void Dispose()
        {
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        }

        private void PrepareDuo(int hour)
        {
            NightPlan.TryGet(hour, out RivalAsset asset);
            MatchSetup setup = asset.ToDuoSetup(_data.Tuning);
            Mind = new PoolBot(setup, BotStyle.Sight(), _data.Hand(PoolData.NormalHand));
            Play = new MatchPlay(setup, null, _feel);
            var keeper = new DuoKeeper(Saves, Duo);
            MatchPlay play = Play;
            play.Happened += moment => keeper.On(play, hour, moment);
        }

        private void Prepare(int hour, bool isHard)
        {
            NightPlan.TryGet(hour, out RivalAsset asset);
            Rival rival = asset.ToRival();
            MatchSetup setup = asset.ToSetup(_data.Tuning, rival);
            Hand hand = _data.Hand(PoolData.NormalHand);
            Mind = new PoolBot(setup, BotStyle.Sight(), hand);
            Play = new MatchPlay(setup, new RivalMind(setup, rival, hand, false), _feel);
            MatchPlay play = Play;
            play.Happened += moment => Keeper.On(play, hour, moment, s_run, isHard);
        }
    }
}
