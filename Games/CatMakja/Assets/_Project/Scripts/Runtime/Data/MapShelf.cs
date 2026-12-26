using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.CatMakja.Sim;
using CatGames.Core;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 지금 쓰는 맵의 그림 하나만 들고 있다. 맵마다 Addressables 묶음이 하나이고 (빌더 MapGroupBuilder), 다른 맵을 청하면 앞의 것을 놓는다.
    /// 타이틀이 경기를 열기 전에 Request 로 미리 읽고, 경기의 그림이 Take 로 꺼낸다. 미리 읽지 않았으면 그 자리에서 끝까지 읽는다.
    /// </summary>
    public sealed class MapShelf
    {
        private const string AddressPrefix = "Map_";

        private AsyncOperationHandle<MapAsset> _handle;
        private MapKind _kind;

        /// <summary>청한 맵을 다 읽었거나 읽지 못했거나, 청한 것이 없다.</summary>
        public bool IsSettled => !_handle.IsValid() || _handle.IsDone;

        /// <summary>그 맵을 들고 있는가 (읽는 중이어도 참이다). 그 맵을 그리는 동안은 참이어야 한다.</summary>
        public bool IsHolding(MapKind kind)
        {
            return _handle.IsValid() && _kind == kind;
        }

        /// <summary>그 맵의 Addressables 주소.</summary>
        public static string AddressOf(MapKind kind)
        {
            return AddressPrefix + kind;
        }

        /// <summary>그 맵을 읽기 시작한다. 이미 들고 있거나 읽는 중이면 그대로 둔다.</summary>
        public void Request(MapKind kind)
        {
            if (_handle.IsValid() && _kind == kind) return;
            Release();
            _kind = kind;
            _handle = Addressables.LoadAssetAsync<MapAsset>(AddressOf(kind));
        }

        /// <summary>그 맵을 꺼낸다. 읽지 못하면 null 이고 까닭을 로그에 남긴다. 앞의 맵은 이미 놓았다.</summary>
        public MapAsset Take(MapKind kind)
        {
            Request(kind);
            MapAsset map = _handle.WaitForCompletion();
            if (map != null) return map;
            CatLog.Error("맵을 읽지 못했다: " + AddressOf(kind));
            Release();
            return null;
        }

        /// <summary>들고 있던 맵을 놓는다. 그 그림을 그리던 것은 이미 치웠어야 한다.</summary>
        public void Release()
        {
            if (_handle.IsValid()) Addressables.Release(_handle);
            _handle = default;
        }
    }
}
