using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 코스 사이의 그림 한 장과 한두 줄 (허브 §9.1). 아무 데나 누르면 넘어가고, 두면 6초 안에 저절로 넘어간다. 고양이는 지금 고른 털로 그림 위에 선다.
    /// 넘기면 밑에 다음 홀이 먼저 열리고 그림이 옅어진다. 옅어지는 동안의 누름은 여기서 멈춘다: 두 번 두드려도 홀에 닿지 않는다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class StoryScreen : MonoBehaviour, IPointerClickHandler
    {
        private const float FadeInTime = 0.3f;
        private const float FadeOutTime = 0.22f;
        private const float DeafTime = 0.35f;
        private const float ShowTime = 5.7f;

        // 한 프레임이 보탤 수 있는 시간 (초). 앱이 뒤에 있던 시간은 본 시간이 아니고, 다음 홀을 여느라 길어진 프레임에 그림이 툭 사라지면 안 된다.
        private const float MostStep = 0.05f;
        private const float HintTime = 1.4f;
        private const float HintSpeed = 4f;
        private const float BreathSpeed = 2.4f;
        private const float BreathSize = 0.012f;

        // 그림마다 고양이가 서는 자리 (그림의 폭과 높이에 대한 비, 아래에서)와 크기
        private static Vector3[] CatPlaces => new[]
        {
            new Vector3(0.24f, 0.09f, 1f),
            new Vector3(0.27f, 0.08f, 1.07f),
            new Vector3(0.24f, 0.06f, 1f),
            new Vector3(0.24f, 0.06f, 1f),
        };

        [Tooltip("Everything but the paper.")]
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private Image _picture;
        [SerializeField] private Image _cat;
        [Tooltip("What moves in each picture, in the order of StoryPage.")]
        [SerializeField] private StoryLife[] _lives = Array.Empty<StoryLife>();
        [SerializeField] private LocalizeStringEvent _line;
        [Tooltip("Breathes once the page may be turned.")]
        [SerializeField] private CanvasGroup _hint;
        [SerializeField] private SoundSetAsset _sounds;

        private readonly PictureShelf _shelf = new PictureShelf();
        private CanvasGroup _group;
        private SoundPlayer _player;
        private SoundHandle _sound;
        private StoryPage _page;
        private bool _hasSounded;
        private Vector3 _catScale;
        private float _time;
        private bool _isLeaving;

        /// <summary>넘겼다. 그림은 아직 옅어지는 중이다.</summary>
        public event Action Finished;

        /// <summary>떠 있고 아직 넘기지 않았다.</summary>
        public bool IsShown => isActiveAndEnabled && !_isLeaving;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        private void Update()
        {
            _time += Mathf.Min(Time.unscaledDeltaTime, MostStep);
            if (_isLeaving)
            {
                _group.alpha = 1f - _time / FadeOutTime;
                if (_time >= FadeOutTime) gameObject.SetActive(false);
                return;
            }

            if (!_hasSounded && _time >= _sounds.StorySoundDelay)
            {
                _hasSounded = true;
                _sound = _player.Play(_sounds.Get(SoundOf(_page)));
            }

            _content.alpha = Mathf.Clamp01(_time / FadeInTime);
            _hint.alpha = _time < HintTime ? 0f : 0.5f - 0.5f * Mathf.Cos((_time - HintTime) * HintSpeed);
            _cat.transform.localScale = Vector3.Scale(_catScale, new Vector3(1f, 1f + BreathSize * Mathf.Sin(_time * BreathSpeed), 1f));
            if (_time >= ShowTime) Leave();
        }

        private void OnDisable()
        {
            _picture.sprite = null;
            _shelf.Release();
        }

        public void Show(StoryPage page)
        {
            _isLeaving = false;
            _time = 0f;
            _page = page;
            _hasSounded = false;
            _player = Services.Get<SoundPlayer>();
            _player.PlayMusic(_sounds.GetStorySong(page), _sounds.MusicVolume, false, _sounds.StoryFadeSeconds);
            HeroLookAsset look = Services.Get<HeroWardrobe>().Take(Services.Get<BallChoice>().Fur);
            Vector3 place = CatPlaces[(int)page];
            var cat = (RectTransform)_cat.transform;
            cat.anchorMin = place;
            cat.anchorMax = place;
            cat.anchoredPosition = Vector2.zero;
            _catScale = new Vector3(place.z, place.z, 1f);
            cat.localScale = _catScale;

            // 울타리 틈을 들여다보는 그림에서만 뒷모습이다
            _cat.enabled = look != null;
            if (look != null) _cat.sprite = page == StoryPage.AfterBackyard ? look.RunBack.GetSprite(CatRunBackStep.Left) : look.Poses.GetSprite(CatPose.Stand);
            _picture.sprite = _shelf.Take(PictureShelf.Story((int)page));
            for (int i = 0; i < _lives.Length; i++) _lives[i].gameObject.SetActive(i == (int)page);
            LabelText.Show(_line, GameText.Story(page));
            gameObject.SetActive(true);
            _group.alpha = 1f;
            _content.alpha = 0f;
            _hint.alpha = 0f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isLeaving || _time < DeafTime) return;
            _player.Play(_sounds.Get(GolfSoundId.UiTap));
            Leave();
        }

        private static GolfSoundId SoundOf(StoryPage page)
        {
            switch (page)
            {
                case StoryPage.Start:
                    return GolfSoundId.StoryStart;
                case StoryPage.AfterLiving:
                    return GolfSoundId.StoryAfterLiving;
                case StoryPage.AfterBackyard:
                    return GolfSoundId.StoryAfterBackyard;
                default:
                    return GolfSoundId.StoryAfterAlley;
            }
        }

        private void Leave()
        {
            _isLeaving = true;
            _time = 0f;

            // 다음 홀의 곡은 이보다 천천히 들어온다
            _player.StopMusic(_sounds.StoryStopSeconds);
            if (_hasSounded) _player.Stop(_sound, _sounds.StoryStopSeconds);
            Finished?.Invoke();
        }
    }
}
