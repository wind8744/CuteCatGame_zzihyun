using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class TapRouterTests
    {
        private const TapFacts Everything =
            TapFacts.Fishing | TapFacts.Farm | TapFacts.Cast | TapFacts.Forage | TapFacts.OwnCell
            | TapFacts.HoldsDish | TapFacts.Interactable | TapFacts.Decor | TapFacts.Pet | TapFacts.OpensOnTap;

        [Test]
        public void Route_NoFacts_Moves()
        {
            Assert.AreEqual(TapIntent.Move, TapRouter.Route(TapFacts.None));
        }

        [Test]
        public void Route_Fishing_PullsBeforeAnythingElse()
        {
            Assert.AreEqual(TapIntent.Pull, TapRouter.Route(Everything));
        }

        [Test]
        public void Route_EachFactAlone_GoesToItsOwnIntent()
        {
            Assert.AreEqual(TapIntent.Farm, TapRouter.Route(TapFacts.Farm));
            Assert.AreEqual(TapIntent.Cast, TapRouter.Route(TapFacts.Cast));
            Assert.AreEqual(TapIntent.Forage, TapRouter.Route(TapFacts.Forage));
            Assert.AreEqual(TapIntent.Decor, TapRouter.Route(TapFacts.Decor));
            Assert.AreEqual(TapIntent.Pet, TapRouter.Route(TapFacts.Pet));
            Assert.AreEqual(TapIntent.Move, TapRouter.Route(TapFacts.Interactable));
        }

        [Test]
        public void Route_SeveralFacts_FollowsPriorityOrder()
        {
            TapFacts facts = Everything & ~TapFacts.Fishing;
            Assert.AreEqual(TapIntent.Farm, TapRouter.Route(facts));

            facts &= ~TapFacts.Farm;
            Assert.AreEqual(TapIntent.Cast, TapRouter.Route(facts));

            facts &= ~TapFacts.Cast;
            Assert.AreEqual(TapIntent.Forage, TapRouter.Route(facts));

            // 같은 칸에 대상이 있으면 먹지 않는다. 꾸미기가 다음이다.
            facts &= ~TapFacts.Forage;
            Assert.AreEqual(TapIntent.Decor, TapRouter.Route(facts));

            facts &= ~TapFacts.Decor;
            Assert.AreEqual(TapIntent.Pet, TapRouter.Route(facts));

            // 창을 여는 대상은 애완동물 다음, 평소의 이동 앞이다.
            facts &= ~TapFacts.Pet;
            Assert.AreEqual(TapIntent.Open, TapRouter.Route(facts));

            facts &= ~TapFacts.OpensOnTap;
            Assert.AreEqual(TapIntent.Move, TapRouter.Route(facts));
        }

        [Test]
        public void Route_TargetThatOpensOnTap_Opens()
        {
            Assert.AreEqual(TapIntent.Open, TapRouter.Route(TapFacts.Interactable | TapFacts.OpensOnTap));
        }

        [Test]
        public void Route_OpensOnTapWithoutTarget_Moves()
        {
            // 두 비트는 함께 서야 한다. 대상 없이 선 OpensOnTap 은 잘못 모은 답이라 평소의 이동으로 둔다.
            Assert.AreEqual(TapIntent.Move, TapRouter.Route(TapFacts.OpensOnTap));
        }

        [Test]
        public void Route_DishOnOwnCellWithOpeningTarget_Opens()
        {
            TapFacts facts = TapFacts.OwnCell | TapFacts.HoldsDish | TapFacts.Interactable | TapFacts.OpensOnTap;
            Assert.AreEqual(TapIntent.Open, TapRouter.Route(facts));
        }

        [Test]
        public void Route_DishOnOwnCellWithoutTarget_Eats()
        {
            TapFacts facts = TapFacts.OwnCell | TapFacts.HoldsDish | TapFacts.Decor | TapFacts.Pet;
            Assert.AreEqual(TapIntent.Eat, TapRouter.Route(facts));
        }

        [Test]
        public void Route_DishOnOtherCell_DoesNotEat()
        {
            Assert.AreEqual(TapIntent.Move, TapRouter.Route(TapFacts.HoldsDish));
        }

        [Test]
        public void Route_DishOnOwnCellWithTarget_MovesToTarget()
        {
            TapFacts facts = TapFacts.OwnCell | TapFacts.HoldsDish | TapFacts.Interactable;
            Assert.AreEqual(TapIntent.Move, TapRouter.Route(facts));
        }
    }
}
