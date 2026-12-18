using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 결과 카드에 매달린 소식들: 왕관, 새 스티커, 발도장, 깬 기록. 누르는 것이 없고 아무것도 막지 않는다.
    /// 자리보다 많으면 마지막 자리에 몇 개가 더 있는지 적는다.
    /// </summary>
    public sealed class NewsBoard : MonoBehaviour
    {
        [SerializeField] private StickerAlbumAsset _album;
        [SerializeField] private NewsChip[] _chips = Array.Empty<NewsChip>();
        [SerializeField] private Sprite _crown;
        [SerializeField] private Sprite _stamp;
        [SerializeField] private Sprite _clock;
        [SerializeField] private Color _crownColor = Color.yellow;
        [SerializeField] private Color _stickerColor = Color.white;
        [SerializeField] private Color _recordColor = Color.white;

        // 칩 하나만 있는 줄은 가운데에 선다
        [SerializeField] private float _asideX = 235f;

        [Header("Keys")]
        [SerializeField] private string _crownKind;
        [SerializeField] private string _crownName;
        [SerializeField] private string _stickerKind;
        [SerializeField] private string _stickerNamePrefix;
        [SerializeField] private string _stampKind;
        [SerializeField] private string _stampName;
        [SerializeField] private string _runKind;
        [SerializeField] private string _runName;
        [SerializeField] private string _holdKind;
        [SerializeField] private string _holdName;
        [SerializeField] private string _moreKind;
        [SerializeField] private string _moreName;

        public void Show(in MatchNews news)
        {
            int total = CountOf(news);
            int shown = 0;
            if (news.IsCrowned) Put(ref shown, total, _crown, _crownColor, _crownKind, _crownName);
            for (int i = 0; i < StickerSet.StickerCount; i++)
            {
                var id = (StickerId)i;
                if (!news.Stickers.Has(id)) continue;
                NewsChip chip = Put(ref shown, total, _album.GetPicture(id), _stickerColor, _stickerKind, _stickerNamePrefix + id);
                if (chip != null) chip.Picture.Show(_album, id, true);
            }

            if (news.IsStamped) Put(ref shown, total, _stamp, _stickerColor, _stampKind, _stampName);
            if (news.IsRunRecord) Put(ref shown, total, _clock, _recordColor, _runKind, _runName, LineText.Seconds(news.RunTicks));
            if (news.IsHoldRecord) Put(ref shown, total, _clock, _recordColor, _holdKind, _holdName, LineText.Seconds(news.HoldTicks));

            int used = Mathf.Min(total, _chips.Length);
            for (int i = 0; i < _chips.Length; i++)
            {
                _chips[i].gameObject.SetActive(i < used);
                var rect = (RectTransform)_chips[i].transform;
                bool isAlone = i == used - 1 && i % 2 == 0;
                rect.anchoredPosition = new Vector2(isAlone ? 0f : i % 2 == 0 ? -_asideX : _asideX, rect.anchoredPosition.y);
            }

            gameObject.SetActive(used > 0);
        }

        private static int CountOf(in MatchNews news)
        {
            return news.Stickers.Count + (news.IsCrowned ? 1 : 0) + (news.IsStamped ? 1 : 0) + (news.IsRunRecord ? 1 : 0) + (news.IsHoldRecord ? 1 : 0);
        }

        // 넘치면 마지막 칩에 남은 수를 적고 null 을 돌려준다
        private NewsChip Put(ref int shown, int total, Sprite picture, Color color, string kind, string name, string value = null)
        {
            int index = shown++;
            int last = _chips.Length - 1;
            if (index > last) return null;
            NewsChip chip = _chips[index];
            bool isMore = index == last && total > _chips.Length;
            chip.Plate.color = color;
            chip.Picture.ShowPlain(picture);
            LineText.Write(chip.Kind, isMore ? _moreKind : kind);
            if (isMore) LineText.Write(chip.Name, _moreName, NumberText.Whole(total - last));
            else if (value != null) LineText.Write(chip.Name, name, value);
            else LineText.Write(chip.Name, name);
            return isMore ? null : chip;
        }
    }
}
