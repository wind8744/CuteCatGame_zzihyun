using UnityEngine;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>타이틀 씬의 주인공 그림: 켜질 때마다 고른 털로 바꾼다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class HeroFace : MonoBehaviour
    {
        [SerializeField] private HeroFursAsset _furs;
        [SerializeField] private CatPose _pose;

        private void OnEnable()
        {
            GetComponent<Image>().sprite = _furs.GetLook(Services.Get<PlayerProfile>().Fur).Poses.GetSprite(_pose);
        }
    }
}
