using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.UI
{
    /// <summary>카드에 선 고양이 하나: 그림, 있으면 이름과 가져온 소품. 경기가 차려질 때 카드가 채운다.</summary>
    public sealed class LineupFace : MonoBehaviour
    {
        [SerializeField] private LineupRole _role;
        [SerializeField] private CatPose _pose;
        [SerializeField] private Image _image;

        // 이름이 바뀌는 자리에만 있다 (주인공의 이름은 늘 같다)
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private string _namePrefix;

        // 그 고양이가 즐겨 가져오는 소품. 아이콘의 자리는 ItemKind 의 번호 − 1 이다. 내 것은 ItemPicker 가 채운다.
        [SerializeField] private Image _item;
        [SerializeField] private Sprite[] _icons = Array.Empty<Sprite>();

        public void Show(in LineupReady lineup)
        {
            if (_role == LineupRole.Hero)
            {
                _image.sprite = lineup.HeroLook.Poses.GetSprite(_pose);
                return;
            }

            PersonaAsset persona = PersonaOf(lineup);
            _image.sprite = persona.Look.Poses.GetSprite(_pose);
            if (_name != null) _name.SetEntry(_namePrefix + persona.PersonaName);
            if (_item == null) return;
            ItemKind kind = persona.Item;
            bool hasItem = kind != ItemKind.None && (lineup.EnemiesHaveItems || _role == LineupRole.Partner);
            _item.enabled = hasItem;
            if (hasItem) _item.sprite = _icons[(int)kind - 1];
        }

        private PersonaAsset PersonaOf(in LineupReady lineup)
        {
            switch (_role)
            {
                case LineupRole.Partner:
                    return lineup.Partner;
                case LineupRole.EnemyRunner:
                    return lineup.EnemyRunner;
                default:
                    return lineup.EnemyMate;
            }
        }
    }
}
