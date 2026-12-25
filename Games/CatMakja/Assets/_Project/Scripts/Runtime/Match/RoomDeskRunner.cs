using UnityEngine;
using CatGames.Core;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 방의 주인 (RoomDesk) 을 프레임마다 돌린다. 씬을 넘어 산다: 방과 링크는 타이틀과 경기 사이에서 끊기지 않는다.
    /// 서비스에서 그 주인이 내려가면 (시험이 서비스를 비웠다) 쥔 것을 닫고 스스로 사라진다.
    /// </summary>
    public sealed class RoomDeskRunner : MonoBehaviour
    {
        private const string ObjectName = "RoomDesk";

        private RoomDesk _desk;

        /// <summary>
        /// 방의 주인을 서비스에 올리고 (이미 있으면 그것을) 돌리는 것을 붙인다. 온라인으로 들어가는 문이 있는 빌드에서 타이틀이 부른다.
        /// 시험은 제 시계를 쥔 주인을 먼저 올려 둔다.
        /// </summary>
        public static RoomDesk Ensure()
        {
            if (!Services.TryGet(out RoomDesk desk))
            {
                desk = new RoomDesk();
                Services.Register(desk);
            }

            if (desk.IsDriven) return desk;
            var runner = new GameObject(ObjectName).AddComponent<RoomDeskRunner>();
            DontDestroyOnLoad(runner.gameObject);
            runner._desk = desk;
            desk.IsDriven = true;
            return desk;
        }

        private void Update()
        {
            if (!Services.TryGet(out RoomDesk desk) || desk != _desk)
            {
                Destroy(gameObject);
                return;
            }

            _desk.Update();
        }

        private void OnDestroy()
        {
            if (_desk == null) return;
            _desk.Shutdown();
            _desk.IsDriven = false;
        }
    }
}
