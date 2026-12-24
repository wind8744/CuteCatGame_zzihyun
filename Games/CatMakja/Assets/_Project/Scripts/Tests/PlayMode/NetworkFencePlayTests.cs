using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 네트워크의 울타리 가운데 돌려 봐야 아는 것 (M2 §3.11 의 넷째): Boot → Title → 오프라인 한 판 동안 전송이 만들어지지 않는다.
    /// 나머지 (코드, 어셈블리, 패키지, Unity 의 서비스) 는 EditMode 의 NetworkFenceTests 가 본다. UGS (S8) 를 넣으면 그 초기화도 여기서 본다.
    /// </summary>
    public sealed class NetworkFencePlayTests : GameSceneTestBase
    {
        [UnityTest]
        public IEnumerator OfflineMatch_FromBootToResult_OpensNoTransport()
        {
            int opened = TransportChannel.OpenedCount;

            yield return BootToTitle();
            yield return TouchStart();
            yield return PlayToResult();

            Assert.AreEqual(opened, TransportChannel.OpenedCount, "오프라인 경기가 전송을 열었다");
            Assert.AreEqual(0, TransportChannel.LiveCount, "열린 채널이 있다");
        }
    }
}
