using System;
using UnityEngine;
using UnityEngine.EventSystems;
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
    /// 마지막 장면 (허브 §9.1). 해돋이의 풀밭에서 집사의 손이 컵의 공을 꺼내 한참 보다가 고양이에게 굴려 준다. 치는 것은 플레이어다: 칠 때까지 언제까지나 기다린다.
    /// 친 공은 그림을 나와 규칙서의 마지막 장들로 가고, 칠 때마다 손이 다시 굴려 주며 한 장씩 넘어간다. 마지막 톡에 공은 타이틀로 굴러간다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class EndingScreen : MonoBehaviour, IPointerDownHandler
    {
        // 장면의 때 (초)
        private const float QuietTime = 1.5f;
        private const float ReachTime = 1.1f;
        private const float GripTime = 0.35f;
        private const float RaiseTime = 0.9f;
        private const float LookTime = 2.6f;
        private const float LeaveTime = 0.8f;
        private const float PauseTime = 0.5f;
        private const float OfferTime = 0.7f;
        private const float RollTime = 1.5f;
        private const float FlyTime = 1.1f;
        private const float ReadTime = 2.4f;
        private const float TurnTime = 0.5f;
        private const float SendTime = 0.5f;
        private const float ReturnTime = 0.85f;
        private const float LastTime = 0.7f;
        private const float GuideDelay = 3.5f;
        private const float GuideSpeed = 3.2f;
        private const float GuideSize = 0.12f;
        private const float LineFade = 0.5f;
        private const float LookTilt = 5f;

        // 그림 안의 자리 (폭과 높이에 대한 비, 아래에서)
        private const float CupX = 0.635f;
        private const float CupY = 0.25f;
        private const float RaisedY = 0.44f;
        private const float AboveY = 1.25f;
        private const float OfferX = 0.62f;
        private const float OutsideX = 1.35f;
        private const float OfferY = 0.13f;
        private const float CaughtX = 0.45f;

        // 크레딧의 아래 줄에서 공이 서는 자리와 손이 받는 자리 (가운데에서 pt)
        private const float StageBallX = -52f;
        private const float StageHandX = 70f;
        private const float OutsideGap = 40f;
        private const float RollVolume = 0.5f;

        // 공의 고리가 들리는 빠르기 (u/s). 손이 굴린 공은 여기서 느려지고, 친 공은 그대로 간다.
        private const float HandSpeed = 2.4f;
        private const float TapSpeed = 3.4f;
        private const float KeepTime = 0.3f;

        [Header("The lawn at dawn")]
        [SerializeField] private CanvasGroup _scene;
        [SerializeField] private Image _picture;
        [SerializeField] private RectTransform _frame;
        [SerializeField] private Image _shoes;
        [SerializeField] private EndingCat _cat;
        [SerializeField] private Image _pickHand;
        [SerializeField] private Image _rollHand;
        [SerializeField] private RollingBall _sceneBall;
        [SerializeField] private CanvasGroup _firstLine;
        [SerializeField] private CanvasGroup _secondLine;

        [Header("The last pages")]
        [SerializeField] private CanvasGroup _pages;
        [SerializeField] private CreditsSheet _sheet;
        [SerializeField] private BookPageTurn _turn;
        [SerializeField] private EndingCat _stageCat;
        [SerializeField] private Image _stageHand;
        [SerializeField] private RectTransform _stage;

        [Header("Both")]
        [Tooltip("Crosses the paper outside the picture.")]
        [SerializeField] private RollingBall _ball;
        [SerializeField] private RectTransform _guide;
        [SerializeField] private Button _back;
        [SerializeField] private SoundSetAsset _sounds;

        private readonly PictureShelf _shelf = new PictureShelf();
        private SoundPlayer _player;
        private RollingBallSound _rolling;
        private BallKind _ballKind;
        private Beat _beat;
        private float _time;
        private Vector2 _from;

        // 장면의 차례
        private enum Beat
        {
            Quiet,
            Reach,
            Grip,
            Raise,
            Look,
            Leave,
            Pause,
            Offer,
            Roll,
            Wait,
            Fly,
            Read,
            Turn,
            Keep,
            Return,
            PageWait,
            Send,
            Last,
            Done,
        }

        /// <summary>마지막 장면이 끝나고 규칙서의 마지막 장들이 펴졌다.</summary>
        public event Action CreditsOpened;

        /// <summary>마지막 톡을 쳤다 (다시 볼 때는 뒤로를 눌렀을 때도).</summary>
        public event Action Finished;

        /// <summary>플레이어의 톡을 기다리는 중이다.</summary>
        public bool IsWaiting => isActiveAndEnabled && (_beat == Beat.Wait || _beat == Beat.PageWait);

        /// <summary>크레딧의 장이 보인다.</summary>
        public bool IsOnPages => isActiveAndEnabled && _beat >= Beat.Keep;

        /// <summary>보이는 크레딧의 장.</summary>
        public int CreditsPage => _sheet.Page;

        // 가운데에서 화면의 옆 바깥까지 (pt)
        private float OutOfScreen => ((RectTransform)transform).rect.width * 0.5f + OutsideGap;

        private void OnEnable()
        {
            _back.onClick.AddListener(Finish);
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            Play();
            ShowGuide();
        }

        private void OnDisable()
        {
            _back.onClick.RemoveListener(Finish);
            StopRoll();
            _picture.sprite = null;
            _shoes.sprite = null;
            _pickHand.sprite = null;
            _rollHand.sprite = null;
            _stageHand.sprite = null;
            _shelf.Release();
        }

        /// <param name="isAgain">이미 본 사람이 다시 본다: 뒤로 단추가 보인다.</param>
        public void Show(bool isAgain)
        {
            var choice = Services.Get<BallChoice>();
            HeroLookAsset look = Services.Get<HeroWardrobe>().Take(choice.Fur);
            _player = Services.Get<SoundPlayer>();
            _ballKind = choice.Ball;
            _rolling ??= new RollingBallSound(_player, _sounds);
            LayeredSong song = _sounds.EndingSong;
            _player.PlayLayeredMusic(song.Low, song.Top, _sounds.MusicVolume, _sounds.EndingFadeSeconds);
            gameObject.SetActive(true);
            _picture.sprite = _shelf.Take(PictureShelf.Story(PictureShelf.EndingStory));
            _shoes.sprite = _shelf.Take(PictureShelf.Shoes);
            _pickHand.sprite = _shelf.Take(PictureShelf.HandPick);
            Sprite hand = _shelf.Take(PictureShelf.HandRoll);
            _rollHand.sprite = hand;
            _stageHand.sprite = hand;
            _cat.Dress(look);
            _stageCat.Dress(look);
            _back.gameObject.SetActive(isAgain);
            _scene.alpha = 1f;
            _pages.alpha = 0f;
            _pages.gameObject.SetActive(false);
            _firstLine.alpha = 0f;
            _secondLine.alpha = 0f;
            _ball.gameObject.SetActive(false);
            _sceneBall.gameObject.SetActive(true);
            _pickHand.rectTransform.localRotation = Quaternion.identity;
            PutHand(_pickHand, CupX, AboveY);
            PutHand(_rollHand, OutsideX, OfferY);
            _sceneBall.Put(_ballKind, InFrame(CupX, CupY));
            Go(Beat.Quiet);
        }

        // 누르는 순간에 친다. 놓기를 기다리면 톡이 늦다.
        public void OnPointerDown(PointerEventData eventData)
        {
            if (_beat == Beat.Wait) Tap();
            else if (_beat == Beat.PageWait) TapOnPage();
            else if (_beat < Beat.Turn) _cat.Hop();
            else if (_beat < Beat.Done) _stageCat.Hop();
        }

        private static float Ease(float part)
        {
            return Mathf.SmoothStep(0f, 1f, part);
        }

        // 손에서 떠난 공은 점점 느려진다
        private static float Slow(float part)
        {
            float left = 1f - Mathf.Clamp01(part);
            return 1f - left * left;
        }

        private Vector2 InFrame(float x, float y)
        {
            return Vector2.Scale(_frame.rect.size, new Vector2(x, y));
        }

        private void PutHand(Image hand, float x, float y)
        {
            hand.rectTransform.anchoredPosition = InFrame(x, y);
        }

        private void Go(Beat beat)
        {
            _beat = beat;
            _time = 0f;
        }

        private void Play()
        {
            switch (_beat)
            {
                case Beat.Quiet:
                    if (_time >= QuietTime) Go(Beat.Reach);
                    break;
                case Beat.Reach:
                    PutHand(_pickHand, CupX, Mathf.Lerp(AboveY, CupY, Ease(_time / ReachTime)));
                    if (_time < ReachTime) break;
                    Sound(GolfSoundId.HandPick);
                    Go(Beat.Grip);
                    break;
                case Beat.Grip:
                    if (_time >= GripTime) Go(Beat.Raise);
                    break;
                case Beat.Raise:
                    CarryBall(Mathf.Lerp(CupY, RaisedY, Ease(_time / RaiseTime)));
                    if (_time >= RaiseTime) Go(Beat.Look);
                    break;
                case Beat.Look:
                    LookAtBall();
                    break;
                case Beat.Leave:
                    CarryBall(Mathf.Lerp(RaisedY, AboveY, Ease(_time / LeaveTime)));
                    if (_time >= LeaveTime) Go(Beat.Pause);
                    break;
                case Beat.Pause:
                    if (_time < PauseTime) break;
                    _sceneBall.Put(_ballKind, InFrame(OutsideX, OfferY));
                    Go(Beat.Offer);
                    break;
                case Beat.Offer:
                    float x = Mathf.Lerp(OutsideX, OfferX, Ease(_time / OfferTime));
                    PutHand(_rollHand, x, OfferY);
                    _sceneBall.Carry(InFrame(x, OfferY));
                    if (_time < OfferTime) break;
                    Sound(GolfSoundId.HandRoll);
                    StartRoll();
                    Go(Beat.Roll);
                    break;
                case Beat.Roll:
                    _sceneBall.RollTo(InFrame(Mathf.Lerp(OfferX, CaughtX, Slow(_time / RollTime)), OfferY));
                    FollowHandRoll(RollTime);
                    _firstLine.alpha = _time / LineFade;
                    if (_time < RollTime) break;
                    StopRoll();
                    Go(Beat.Wait);
                    break;
                case Beat.Fly:
                    Fly();
                    break;
                case Beat.Read:
                    if (_time >= ReadTime) OpenPages();
                    break;
                case Beat.Turn:
                    _scene.alpha = 1f - _time / TurnTime;
                    _pages.alpha = _time / TurnTime;
                    if (_time >= TurnTime) GiveBack();
                    break;
                case Beat.Keep:
                    if (_time < KeepTime) break;
                    Sound(GolfSoundId.HandRoll);
                    StartRoll();
                    Go(Beat.Return);
                    break;
                case Beat.Return:
                    FollowHandRoll(ReturnTime);
                    _ball.RollTo(OnStage(Mathf.Lerp(StageHandX, StageBallX, Slow(_time / ReturnTime))));
                    if (_time < ReturnTime) break;
                    StopRoll();
                    Go(Beat.PageWait);
                    break;
                case Beat.Send:
                    Send();
                    break;
                case Beat.Last:
                    PutStageHand(Ease(_time / LastTime));
                    _ball.RollTo(OnStage(Mathf.Lerp(StageBallX, OutOfScreen, _time / LastTime)));
                    if (_time >= LastTime) Finish();
                    break;
            }
        }

        private void CarryBall(float y)
        {
            PutHand(_pickHand, CupX, y);
            _sceneBall.Carry(InFrame(CupX, y));
        }

        // 공을 이리저리 돌려 본다. 급할 것이 없다.
        private void LookAtBall()
        {
            float part = _time / LookTime;
            _pickHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, LookTilt * Mathf.Sin(part * 2f * Mathf.PI));
            if (_time < LookTime) return;
            _pickHand.rectTransform.localRotation = Quaternion.identity;
            Go(Beat.Leave);
        }

        private void Tap()
        {
            _cat.Bat();
            HitSound();

            // 가락은 공을 칠 때 들어온다
            _player.SetMusicLayer(1f, _sounds.EndingTuneSeconds);
            _sceneBall.gameObject.SetActive(false);
            _ball.gameObject.SetActive(true);
            _from = _ball.transform.parent.InverseTransformPoint(_sceneBall.transform.position);
            _ball.Put(_ballKind, _from);
            StartRoll();
            _rolling.Follow(TapSpeed, RollVolume);
            Go(Beat.Fly);
        }

        // 공이 그림의 테를 넘어 종이를 가로지른다. 손은 비켜 준다.
        private void Fly()
        {
            float part = Mathf.Clamp01(_time / FlyTime);
            _ball.RollTo(new Vector2(Mathf.Lerp(_from.x, OutOfScreen, part), _from.y));
            PutHand(_rollHand, Mathf.Lerp(OfferX, OutsideX, Ease(Mathf.Clamp01(3f * part))), OfferY);
            _secondLine.alpha = _time / LineFade;
            if (_time < FlyTime) return;
            StopRoll();
            Go(Beat.Read);
        }

        private void OpenPages()
        {
            _pages.gameObject.SetActive(true);
            _sheet.Show(0);
            _stageCat.Hop();
            PutStageHand(1f);
            Sound(GolfSoundId.PageTurn);
            _player.PlayMusic(_sounds.CreditsSong, _sounds.MusicVolume, true, _sounds.CreditsFadeSeconds);
            Go(Beat.Turn);
            CreditsOpened?.Invoke();
        }

        // 손이 나와 공을 다시 굴려 준다
        private void GiveBack()
        {
            _scene.alpha = 0f;
            _pages.alpha = 1f;
            PutStageHand(0f);
            _ball.Put(_ballKind, OnStage(StageHandX));
            Sound(GolfSoundId.HandRoll);
            StartRoll();
            Go(Beat.Return);
        }

        private void TapOnPage()
        {
            _stageCat.Bat();
            HitSound();
            StartRoll();
            _rolling.Follow(TapSpeed, RollVolume);
            Go(_sheet.Page < CreditsSheet.PageCount - 1 ? Beat.Send : Beat.Last);
        }

        private void Send()
        {
            _ball.RollTo(OnStage(Mathf.Lerp(StageBallX, StageHandX, _time / SendTime)));
            if (_time < SendTime) return;
            StopRoll();
            Sound(GolfSoundId.HandCatch);
            Sound(GolfSoundId.PageTurn);
            _sheet.Show(_sheet.Page + 1);
            _turn.Turn(1);
            Go(Beat.Keep);
        }

        private Vector2 OnStage(float x)
        {
            return _ball.transform.parent.InverseTransformPoint(_stage.TransformPoint(new Vector2(x, 0f)));
        }

        private void PutStageHand(float away)
        {
            _stageHand.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(StageHandX, OutOfScreen, away), 0f);
        }

        // 한참 안 치면 손이 톡 치는 법을 보인다. 저절로 넘어가지는 않는다.
        private void ShowGuide()
        {
            bool isShown = IsWaiting && _time >= GuideDelay;
            if (_guide.gameObject.activeSelf != isShown) _guide.gameObject.SetActive(isShown);
            if (!isShown) return;
            Transform ball = _beat == Beat.Wait ? _sceneBall.transform : _ball.transform;
            _guide.position = ball.position;
            float size = 1f + GuideSize * Mathf.Max(0f, Mathf.Sin((_time - GuideDelay) * GuideSpeed));
            _guide.localScale = new Vector3(size, size, 1f);
        }

        private void Finish()
        {
            if (_beat == Beat.Done) return;
            Go(Beat.Done);
            StopRoll();
            Finished?.Invoke();
        }

        private void HitSound()
        {
            Sound(GolfSoundId.TapMid);
            _player.Play(_sounds.HeroVoice.Get(CatVoiceId.Happy), _sounds.VoiceVolume);
        }

        private void StartRoll()
        {
            _rolling.Start(_ballKind);
        }

        // Slow 로 느려지는 공의 빠르기
        private void FollowHandRoll(float rollTime)
        {
            _rolling.Follow(HandSpeed * (1f - Mathf.Clamp01(_time / rollTime)), RollVolume);
        }

        private void StopRoll()
        {
            _rolling?.Stop();
        }

        private void Sound(GolfSoundId id)
        {
            _player.Play(_sounds.Get(id));
        }
    }
}
