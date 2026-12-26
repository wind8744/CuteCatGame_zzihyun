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

        // 켜면 자세 그림이 원래 보는 쪽과 상관없이 정한 쪽을 보게 뒤집는다 (마주 선 둘, 나란히 달리는 둘)
        [SerializeField] private bool _isFacingSet;
        [SerializeField] private CatFacing _facing;

        // 이름이 바뀌는 자리에만 있다 (주인공의 이름은 온라인 경기에서만 바뀐다: 사람이 모는 고양이는 중계가 부르는 이름으로 적는다)
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private string _namePrefix;

        // 그 고양이가 즐겨 가져오는 소품. 아이콘의 자리는 ItemKind 의 번호 − 1 이다. 내 것은 ItemPicker 가 채운다.
        [SerializeField] private Image _item;
        [SerializeField] private Sprite[] _icons = Array.Empty<Sprite>();

        // 이 판에 달리는 사람의 표시 (깃발). 사람이 둘인 팀의 얼굴에만 켠다 (LineupReady.RunnerMask). 없는 자리도 있다.
        [SerializeField] private GameObject _runMark;

        public void Show(in LineupReady lineup)
        {
            if (_runMark != null) _runMark.SetActive((lineup.RunnerMask & (1 << (int)_role)) != 0);
            if (_role == LineupRole.Hero)
            {
                Draw(lineup.HeroLook);
                if (_name != null && lineup.HeroNameKey != null) _name.SetEntry(lineup.HeroNameKey);
                return;
            }

            PersonaAsset persona = PersonaOf(lineup);
            CatLookAsset humanLook = HumanLookOf(lineup);
            Draw(humanLook != null ? humanLook : persona.Look);
            if (_name != null) _name.SetEntry(HumanNameOf(lineup) ?? _namePrefix + persona.PersonaName);
            if (_item == null) return;
            ItemKind kind = persona.Item;
            bool hasItem = kind != ItemKind.None && (lineup.EnemiesHaveItems || _role == LineupRole.Partner);
            _item.enabled = hasItem;
            if (hasItem) _item.sprite = _icons[(int)kind - 1];
        }

        private void Draw(CatLookAsset look)
        {
            _image.sprite = look.GetPicture(_pose);
            if (_isFacingSet) _image.transform.localScale = new Vector3(look.GetPictureFacing(_pose) == _facing ? 1f : -1f, 1f, 1f);
        }

        // 그 자리를 사람이 몰면 그 사람이 고른 털의 그림, 아니면 null
        private CatLookAsset HumanLookOf(in LineupReady lineup)
        {
            switch (_role)
            {
                case LineupRole.Partner:
                    return lineup.PartnerLook;
                case LineupRole.EnemyRunner:
                    return lineup.EnemyLook;
                default:
                    return lineup.EnemyMateLook;
            }
        }

        private string HumanNameOf(in LineupReady lineup)
        {
            switch (_role)
            {
                case LineupRole.Partner:
                    return lineup.PartnerNameKey;
                case LineupRole.EnemyRunner:
                    return lineup.EnemyNameKey;
                default:
                    return lineup.EnemyMateNameKey;
            }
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
