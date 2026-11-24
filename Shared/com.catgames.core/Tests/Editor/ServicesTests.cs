using System;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    public sealed class ServicesTests
    {
        private interface IMeowService
        {
        }

        private interface IPurrService
        {
        }

        private sealed class MeowService : IMeowService
        {
        }

        private sealed class PurrService : IPurrService
        {
        }

        [SetUp]
        public void SetUp()
        {
            Services.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Services.Clear();
        }

        [Test]
        public void Get_AfterRegister_ReturnsSameInstance()
        {
            var service = new MeowService();

            Services.Register<IMeowService>(service);

            Assert.AreSame(service, Services.Get<IMeowService>());
        }

        [Test]
        public void Register_WhenAlreadyRegistered_Throws()
        {
            Services.Register<IMeowService>(new MeowService());

            Assert.Throws<InvalidOperationException>(() => Services.Register<IMeowService>(new MeowService()));
        }

        [Test]
        public void Register_WhenNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Services.Register<IMeowService>(null));
        }

        [Test]
        public void Get_WhenNotRegistered_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Services.Get<IMeowService>());
        }

        [Test]
        public void TryGet_WhenNotRegistered_ReturnsFalseAndNull()
        {
            bool found = Services.TryGet(out IMeowService service);

            Assert.IsFalse(found);
            Assert.IsNull(service);
        }

        [Test]
        public void TryGet_WhenRegistered_ReturnsTrueAndInstance()
        {
            var registered = new MeowService();
            Services.Register<IMeowService>(registered);

            bool found = Services.TryGet(out IMeowService service);

            Assert.IsTrue(found);
            Assert.AreSame(registered, service);
        }

        [Test]
        public void Unregister_WhenRegistered_RemovesOnlyThatService()
        {
            Services.Register<IMeowService>(new MeowService());
            Services.Register<IPurrService>(new PurrService());

            bool removed = Services.Unregister<IMeowService>();

            Assert.IsTrue(removed);
            Assert.IsFalse(Services.IsRegistered<IMeowService>());
            Assert.IsTrue(Services.IsRegistered<IPurrService>());
        }

        [Test]
        public void Unregister_WhenNotRegistered_ReturnsFalse()
        {
            Assert.IsFalse(Services.Unregister<IMeowService>());
        }

        [Test]
        public void Clear_RemovesAllServices()
        {
            Services.Register<IMeowService>(new MeowService());
            Services.Register<IPurrService>(new PurrService());

            Services.Clear();

            Assert.IsFalse(Services.IsRegistered<IMeowService>());
            Assert.IsFalse(Services.IsRegistered<IPurrService>());
        }
    }
}
