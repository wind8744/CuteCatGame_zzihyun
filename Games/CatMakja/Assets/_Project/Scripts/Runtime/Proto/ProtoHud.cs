using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.UI;

namespace CatGames.CatMakja.Proto
{
    /// <summary>
    /// 임시 HUD (S1): 숫자와 도형뿐이다. 위에 시계와 전·후반 번호와 전반 기록, 왼쪽에 진행 막대와 유령 표식,
    /// 아래에 Input System 의 기본 화면 스틱과 단추, 가운데에 준비 숫자와 결과 카드.
    /// 세계를 읽기만 한다.
    /// </summary>
    [RequireComponent(typeof(SafeAreaFitter))]
    public sealed class ProtoHud : MonoBehaviour
    {
        private const string FontName = "LegacyRuntime.ttf";
        private const string StickPath = "<Gamepad>/leftStick";
        private const string ButtonPath = "<Gamepad>/buttonSouth";
        private const int ClockDigits = 4;
        private const int RecordDigits = 4;
        private const int ClockSize = 110;
        private const int SmallSize = 64;
        private const int BigSize = 300;
        private const int CardSize = 150;
        private const float Percent = 100f;
        private const float TopRow = -110f;
        private const float SideInset = 150f;
        private const float RecordInset = 115f;
        private const float RecordBadgeInset = 225f;
        private const float BadgeSize = 120f;
        private const float BarInset = 60f;
        private const float BarWidth = 22f;
        private const float BarBottom = 0.3f;
        private const float BarTop = 0.86f;
        private const float TickWidth = 44f;
        private const float TickHeight = 6f;
        private const float MarkerSize = 54f;
        private const float GhostSize = 44f;
        private const float StickBase = 340f;
        private const float StickKnob = 150f;
        private const float StickRange = 95f;
        private const float StickInsetX = 250f;
        private const float PadInsetY = 290f;
        private const float ButtonSize = 280f;
        private const float ButtonInsetX = 230f;
        private const float CardWidth = 760f;
        private const float CardHeight = 520f;
        private const float CardRow = 110f;
        private const float CardBadgeX = -270f;
        private const float CardStarX = 290f;
        private const float CardBadge = 90f;
        private const float CardStar = 130f;
        private const float CardNumberX = 20f;
        private const float BigY = 180f;
        private const float PadAlpha = 0.12f;
        private const float KnobAlpha = 0.3f;
        private const float DimAlpha = 0.82f;
        private const float TopBandHeight = 220f;

        // 위 띠가 노치 뒤까지 덮게 화면 밖으로 더 올리는 길이. 세이프에어리어만큼 내려와도 위에 빈 줄이 남지 않는다.
        private const float TopBandOverscan = 300f;

        private readonly Color _mine = new Color(0.3f, 0.7f, 1f);
        private readonly Color _enemy = new Color(1f, 0.5f, 0.3f);
        private readonly Color _flag = new Color(1f, 0.9f, 0.2f);
        private readonly Color _bar = new Color(0f, 0f, 0f, 0.55f);
        private readonly Color _tick = new Color(1f, 1f, 1f, 0.6f);
        private readonly Color _ghost = new Color(1f, 1f, 1f, 0.75f);
        private readonly Color _card = new Color(0.05f, 0.06f, 0.1f, DimAlpha);
        private readonly Color _countdown = new Color(1f, 0.85f, 0.2f);
        private readonly Color _topBand = new Color(0.05f, 0.06f, 0.1f, 0.6f);

        private ProtoDigits _clock;
        private ProtoDigits _half;
        private ProtoDigits _record;
        private ProtoDigits _big;
        private ProtoDigits _cardFirst;
        private ProtoDigits _cardSecond;
        private Image _halfBadge;
        private Image _recordBadge;
        private RectTransform _barRect;
        private RectTransform _marker;
        private RectTransform _ghostMarker;
        private Image _markerImage;
        private Image _cooldown;
        private GameObject _cardRoot;
        private Image _cardFirstBadge;
        private Image _cardSecondBadge;
        private RectTransform _cardStar;
        private Image _cardStarImage;
        private RectTransform _rect;

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        /// <summary>HUD 의 도형을 만든다. 씬에 한 번만 부른다.</summary>
        public void Build(World world, ProtoShapes shapes)
        {
            Font font = Resources.GetBuiltinResource<Font>(FontName);

            // 위 띠: 골목 위쪽에 선 고양이가 시계와 기록 숫자를 가리지 않게 숫자 뒤를 어둡게 깐다 (허브 §6.3)
            Image band = Icon("TopBand", shapes.Square, _rect, TopBandHeight);
            band.color = _topBand;
            RectTransform bandRect = band.rectTransform;
            bandRect.anchorMin = new Vector2(0f, 1f);
            bandRect.anchorMax = new Vector2(1f, 1f);
            bandRect.pivot = new Vector2(0.5f, 0f);
            bandRect.anchoredPosition = new Vector2(0f, -TopBandHeight);
            bandRect.sizeDelta = new Vector2(0f, TopBandHeight + TopBandOverscan);

            _clock = new ProtoDigits("Clock", _rect, font, ClockDigits, ClockSize);
            Place(_clock.Root, new Vector2(0.5f, 1f), new Vector2(0f, TopRow));

            _halfBadge = Icon("HalfBadge", shapes.Disc, _rect, BadgeSize);
            Place(_halfBadge.rectTransform, new Vector2(0f, 1f), new Vector2(SideInset, TopRow));
            _half = new ProtoDigits("Half", _halfBadge.rectTransform, font, 1, SmallSize);
            _half.Color = Color.black;

            _recordBadge = Icon("RecordBadge", shapes.Disc, _rect, BadgeSize * 0.4f);
            Place(_recordBadge.rectTransform, new Vector2(1f, 1f), new Vector2(-RecordBadgeInset, TopRow));
            _record = new ProtoDigits("Record", _rect, font, RecordDigits, SmallSize);
            Place(_record.Root, new Vector2(1f, 1f), new Vector2(-RecordInset, TopRow));

            BuildBar(world, shapes);
            BuildPad(shapes);

            _big = new ProtoDigits("Big", _rect, font, RecordDigits, BigSize);
            Place(_big.Root, new Vector2(0.5f, 0.5f), new Vector2(0f, BigY));
            _big.Color = _countdown;

            BuildCard(shapes, font);
            FitSafeArea();
        }

        /// <summary>한 프레임.</summary>
        public void Render(MatchDirector director)
        {
            World world = director.World;
            MatchStage stage = director.Stage;
            bool playing = stage == MatchStage.Prep || stage == MatchStage.Run;
            bool playerRuns = director.PlayerRuns;
            Color runnerColor = playerRuns ? _mine : _enemy;

            // 시계: 후반에 전반이 완주했으면 남은 시간이 내려간다 (허브 §4.3)
            bool chase = director.Half == 1 && director.FirstRecord.Finished;
            float seconds = chase ? Mathf.Max(0f, director.FirstRecord.Seconds - world.ClockSeconds) : world.ClockSeconds;
            _clock.Color = chase ? _countdown : Color.white;
            _clock.ShowSeconds(seconds);

            _halfBadge.color = runnerColor;
            _half.ShowWhole(director.Half + 1);

            bool hasRecord = director.HasFirstRecord;
            _recordBadge.enabled = hasRecord;
            _record.SetVisible(hasRecord);
            if (hasRecord)
            {
                // 전반을 달린 팀의 색
                _recordBadge.color = director.PlayerRunsFirst ? _mine : _enemy;
                ShowRecord(_record, director.FirstRecord);
            }

            float height = _barRect.rect.height;
            _marker.anchoredPosition = new Vector2(0f, world.Progress * height);
            _markerImage.color = runnerColor;
            bool ghost = director.Half == 1 && playing;
            if (_ghostMarker.gameObject.activeSelf != ghost) _ghostMarker.gameObject.SetActive(ghost);
            if (ghost) _ghostMarker.anchoredPosition = new Vector2(0f, director.GhostProgress * height);

            CatBody me = world.GetCat(director.PlayerCat);
            SimTuning tuning = world.Tuning;
            float longest = Mathf.Max(tuning.ShoveCooldown, tuning.ChargeCooldown);
            _cooldown.fillAmount = longest > 0f ? 1f - Mathf.Clamp01(me.Cooldown / longest) : 1f;

            switch (stage)
            {
                case MatchStage.Prep:
                    _big.Color = _countdown;
                    _big.ShowWhole(Mathf.CeilToInt(world.PrepSecondsLeft));
                    break;
                case MatchStage.HalfEnd:
                case MatchStage.Swap:
                    _big.Color = director.PlayerRunsFirst ? _mine : _enemy;
                    ShowRecord(_big, director.FirstRecord);
                    break;
                default:
                    _big.SetVisible(false);
                    break;
            }

            bool result = stage == MatchStage.Result;
            if (_cardRoot.activeSelf != result) _cardRoot.SetActive(result);
            if (!result) return;

            // 위 줄이 전반, 아래 줄이 후반. 이긴 쪽 줄에 별이 붙는다.
            bool playerFirst = director.PlayerRunsFirst;
            Color first = playerFirst ? _mine : _enemy;
            Color second = playerFirst ? _enemy : _mine;
            _cardFirstBadge.color = first;
            _cardSecondBadge.color = second;
            _cardFirst.Color = first;
            _cardSecond.Color = second;
            ShowRecord(_cardFirst, director.FirstRecord);
            ShowRecord(_cardSecond, director.SecondRecord);
            bool firstWon = director.PlayerWon == playerFirst;
            _cardStar.anchoredPosition = new Vector2(CardStarX, firstWon ? CardRow : -CardRow);
            _cardStarImage.color = director.PlayerWon ? _mine : _enemy;
        }

        // 완주는 초, 미완주는 코스의 % (정수)
        private static void ShowRecord(ProtoDigits digits, TurnRecord record)
        {
            if (record.Finished)
            {
                digits.ShowSeconds(record.Seconds);
            }
            else
            {
                digits.ShowWhole(Mathf.FloorToInt(record.Progress * Percent));
            }
        }

        // 자리를 다 잡은 뒤에 넘긴다: 지금 자리가 여백 0 의 자리가 된다.
        private void FitSafeArea()
        {
            var targets = new RectTransform[_rect.childCount];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = (RectTransform)_rect.GetChild(i);
            }

            GetComponent<SafeAreaFitter>().SetTargets(targets);
        }

        private void BuildBar(World world, ProtoShapes shapes)
        {
            Image bar = Icon("ProgressBar", shapes.Square, _rect, BarWidth);
            bar.color = _bar;
            _barRect = bar.rectTransform;
            _barRect.anchorMin = new Vector2(0f, BarBottom);
            _barRect.anchorMax = new Vector2(0f, BarTop);
            _barRect.pivot = new Vector2(0.5f, 0f);
            _barRect.anchoredPosition = new Vector2(BarInset, 0f);
            _barRect.sizeDelta = new Vector2(BarWidth, 0f);

            float length = world.Course.Length;
            for (int i = 0; i < world.ChokeCount; i++)
            {
                Image tick = Icon("Choke", shapes.Square, _barRect, TickWidth);
                tick.color = _tick;
                BarChild(tick.rectTransform, world.ChokeY(i) / length, new Vector2(TickWidth, TickHeight));
            }

            Image finish = Icon("Finish", shapes.Triangle, _barRect, MarkerSize);
            finish.color = _flag;
            BarChild(finish.rectTransform, 1f, new Vector2(MarkerSize, MarkerSize));

            Image ghost = Icon("Ghost", shapes.Ring, _barRect, GhostSize);
            ghost.color = _ghost;
            _ghostMarker = ghost.rectTransform;
            BarChild(_ghostMarker, 0f, new Vector2(GhostSize, GhostSize));

            _markerImage = Icon("Runner", shapes.Disc, _barRect, MarkerSize);
            _marker = _markerImage.rectTransform;
            BarChild(_marker, 0f, new Vector2(MarkerSize, MarkerSize));
        }

        private void BuildPad(ProtoShapes shapes)
        {
            Image stickBase = Icon("StickBase", shapes.Disc, _rect, StickBase);
            stickBase.color = new Color(1f, 1f, 1f, PadAlpha);
            Place(stickBase.rectTransform, new Vector2(0f, 0f), new Vector2(StickInsetX, PadInsetY));
            Image knob = Icon("Stick", shapes.Disc, stickBase.rectTransform, StickKnob);
            knob.color = new Color(1f, 1f, 1f, KnobAlpha);
            knob.raycastTarget = true;
            OnScreenStick stick = knob.gameObject.AddComponent<OnScreenStick>();
            stick.movementRange = StickRange;
            stick.controlPath = StickPath;

            Image button = Icon("ShoveButton", shapes.Disc, _rect, ButtonSize);
            button.color = new Color(_mine.r, _mine.g, _mine.b, PadAlpha);
            button.raycastTarget = true;
            Place(button.rectTransform, new Vector2(1f, 0f), new Vector2(-ButtonInsetX, PadInsetY));
            OnScreenButton onScreen = button.gameObject.AddComponent<OnScreenButton>();
            onScreen.controlPath = ButtonPath;

            // 쿨다운이 차오르는 원: 다 차면 밀칠 수 있다
            _cooldown = Icon("Cooldown", shapes.Disc, button.rectTransform, ButtonSize * 0.7f);
            _cooldown.color = new Color(1f, 1f, 1f, KnobAlpha);
            _cooldown.type = Image.Type.Filled;
            _cooldown.fillMethod = Image.FillMethod.Radial360;
            _cooldown.fillOrigin = (int)Image.Origin360.Top;
        }

        private void BuildCard(ProtoShapes shapes, Font font)
        {
            Image card = Icon("ResultCard", shapes.Square, _rect, CardWidth);
            card.color = _card;
            card.rectTransform.sizeDelta = new Vector2(CardWidth, CardHeight);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, BigY));
            _cardRoot = card.gameObject;

            _cardFirstBadge = Icon("FirstBadge", shapes.Disc, card.rectTransform, CardBadge);
            _cardFirstBadge.rectTransform.anchoredPosition = new Vector2(CardBadgeX, CardRow);
            _cardSecondBadge = Icon("SecondBadge", shapes.Disc, card.rectTransform, CardBadge);
            _cardSecondBadge.rectTransform.anchoredPosition = new Vector2(CardBadgeX, -CardRow);
            _cardFirst = new ProtoDigits("First", card.rectTransform, font, RecordDigits, CardSize);
            _cardFirst.Root.anchoredPosition = new Vector2(CardNumberX, CardRow);
            _cardSecond = new ProtoDigits("Second", card.rectTransform, font, RecordDigits, CardSize);
            _cardSecond.Root.anchoredPosition = new Vector2(CardNumberX, -CardRow);
            _cardStarImage = Icon("Star", shapes.Star, card.rectTransform, CardStar);
            _cardStar = _cardStarImage.rectTransform;
            _cardRoot.SetActive(false);
        }

        private static void BarChild(RectTransform rect, float progress, Vector2 size)
        {
            // 막대의 높이는 화면에 따라 달라서 세로 자리는 앵커로 준다
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchorMin = new Vector2(0.5f, progress);
            rect.anchorMax = new Vector2(0.5f, progress);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 offset)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
        }

        private static Image Icon(string name, Sprite sprite, RectTransform parent, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(size, size);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
