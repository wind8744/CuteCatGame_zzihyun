using System;
using UnityEditor;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>임시 폴더의 저장 (SaveBed) 위에서 화면 없이 트는 옆 당구대의 판 하나. Restart 가 앱을 새로 켠 것이다: 메모리의 것은 모두 사라진다.</summary>
    internal sealed class CaromBed : IDisposable
    {
        private readonly CaromHallAsset _hall = AssetDatabase.LoadAssetAtPath<CaromHallAsset>(CaromPaths.Hall);
        private readonly CaromFeelAsset _feel = AssetDatabase.LoadAssetAtPath<CaromFeelAsset>(CaromPaths.Feel);
        private readonly PoolFeelAsset _hurry = AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel);
        private CaromBot _me;

        public SaveBed Saved { get; } = new SaveBed();
        public CaromBook Book => Saved.Carom;
        public CaromPlay Play { get; private set; }
        public CaromKeeper Keeper { get; private set; }

        public void Restart()
        {
            Release();
            Saved.Open();
        }

        public static CaromDeal DealOf(CaromHallAsset hall, CaromCell cell)
        {
            CaromRival rival = hall.Rivals[cell.Rival].ToRival();
            return new CaromDeal(cell.Game, rival.MyTargetIn(cell.Game, cell.Step), rival.TargetIn(cell.Game), rival.Cushions);
        }

        public void Open(CaromCell cell, ulong seed, int first)
        {
            CaromDeal deal = DealOf(_hall, cell);
            Prepare(new CaromGoing(cell, deal, new CaromState(SetupOf(deal).BallCount)));
            Play.Open(seed, first);
        }

        public void OpenDuo(CaromDeal deal, ulong seed, int first)
        {
            Prepare(new CaromGoing(deal, new CaromState(SetupOf(deal).BallCount)));
            Play.Open(seed, first);
        }

        public bool TryResume(CaromGoing going)
        {
            Prepare(going);
            return Play.TryResume(going.State);
        }

        public bool TryResume() => TryResume(Book.Latest);

        /// <summary>사람이 정할 때면 봇이 정하고, 아니면 때를 흘린다.</summary>
        public void Step(double seconds = 0.05)
        {
            if (Play.TakeOver()) return;
            if (Play.Stage == CaromStage.Seat)
            {
                Play.Sit(_me.ChooseSeat(Play.Match));
                return;
            }

            if (Play.Stage == CaromStage.Aim)
            {
                if (Play.Setup.Game == CaromGame.Three) Play.Sit(_me.ChooseSeat(Play.Match));
                CaromShot shot = _me.Tremble(Play.Match, _me.ChooseShot(Play.Match));
                Play.Aim(shot.DirectionX, shot.DirectionY);
                Play.SetTip(shot.TipX, shot.TipY);
                Play.Shoot(shot.Power);
                return;
            }

            Play.Tick(seconds);
        }

        public void PlayToTheEnd()
        {
            while (Play.Stage != CaromStage.Over) Step();
        }

        public CaromSetup SetupOf(CaromDeal deal) => deal.ToSetup(_hall.Tuning.ToTuning(), _hall.Table.ToTable());

        public void Dispose()
        {
            Release();
            Saved.Dispose();
        }

        private void Prepare(CaromGoing going)
        {
            Release();
            CaromSetup setup = SetupOf(going.Deal);
            CaromHand hand = _hall.NormalHand.ToHand();
            CaromRivalMind mind = going.IsDuo ? null : new CaromRivalMind(setup, _hall.Rivals[going.Cell.Rival].ToRival(), hand, false);
            _me = CaromBot.Of(_hall.Rivals[1].ToRival(), setup, hand);
            Play = new CaromPlay(setup, mind, _feel, _hurry);
            Keeper = new CaromKeeper(Saved.Saves, Book, going);
            CaromPlay play = Play;
            CaromKeeper keeper = Keeper;
            play.Happened += moment => keeper.On(play, moment);
        }

        private void Release()
        {
            Play?.Mind?.Dispose();
            Play = null;
            Keeper = null;
        }
    }
}
