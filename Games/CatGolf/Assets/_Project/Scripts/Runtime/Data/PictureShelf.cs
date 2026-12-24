using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.Core;

namespace CatGames.CatGolf.Data
{
    /// <summary>
    /// 큰 그림(이야기, 코스의 카드, 규칙서의 겉)을 보일 때만 읽고 화면을 닫을 때 놓는다. 그림마다 Addressables 묶음이 하나다 (빌더 PictureBuilder).
    /// 화면마다 하나씩 만들어 쓴다.
    /// </summary>
    public sealed class PictureShelf
    {
        public const string Cover = "Picture_Cover";
        public const string HandPick = "Picture_HandPick";
        public const string HandRoll = "Picture_HandRoll";
        public const string Shoes = "Picture_Shoes";

        /// <summary>엔딩의 바탕 그림. 이야기의 그림 넷 다음 번호다.</summary>
        public const int EndingStory = 4;

        private readonly Dictionary<string, AsyncOperationHandle<Sprite>> _taken = new Dictionary<string, AsyncOperationHandle<Sprite>>();

        /// <summary>이야기의 그림의 주소 (0 부터, StoryPage 의 차례). EndingStory 는 엔딩의 바탕이다.</summary>
        public static string Story(int page)
        {
            return "Picture_Story" + page;
        }

        /// <summary>코스의 카드의 주소 (0 거실 … 3 골프장).</summary>
        public static string Card(int course)
        {
            return "Picture_Card" + course;
        }

        /// <summary>그림을 그 자리에서 꺼낸다. 읽지 못하면 null 이고 까닭을 로그에 남긴다.</summary>
        public Sprite Take(string address)
        {
            if (!_taken.TryGetValue(address, out AsyncOperationHandle<Sprite> handle))
            {
                handle = Addressables.LoadAssetAsync<Sprite>(address);
                _taken.Add(address, handle);
            }

            Sprite picture = handle.WaitForCompletion();
            if (picture == null) CatLog.Error("그림을 읽지 못했다: " + address);
            return picture;
        }

        /// <summary>꺼낸 그림을 모두 놓는다.</summary>
        public void Release()
        {
            foreach (AsyncOperationHandle<Sprite> handle in _taken.Values)
            {
                if (handle.IsValid()) Addressables.Release(handle);
            }

            _taken.Clear();
        }
    }
}
