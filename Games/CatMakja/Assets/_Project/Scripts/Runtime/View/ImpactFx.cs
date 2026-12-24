using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 판 위의 효과: 부딪친 자리의 별, 발밑과 구르는 몸의 먼지, 돌진의 속도선, 글자 딱지, 이긴 순간의 색종이.
    /// 전부 미리 만들어 두고 돌려 쓴다. 수치는 ImpactFxAsset 의 것이다.
    /// </summary>
    internal sealed class ImpactFx
    {
        private const float FullTurn = Mathf.PI * 2f;
        private const float FeetDrop = CatView.FeetDrop;

        private readonly ImpactFxAsset _fx;
        private readonly CatMoveAsset _move;
        private readonly SpritePool _bursts;
        private readonly SpritePool _sparks;
        private readonly SpritePool _dust;
        private readonly SpritePool _lines;
        private readonly SpritePool _confetti;
        private readonly WordSticker[] _stickers;
        private readonly Sprite[] _starBig;
        private readonly Sprite[] _starSmall;
        private readonly Sprite[] _dustFrames;
        private readonly Sprite[] _line;
        private readonly Sprite[] _boxScrap;
        private readonly Sprite[] _yarnEnd;
        private readonly Sprite[] _springPopped;
        private readonly Sprite[] _cucumber;
        private bool _leavesCucumber;
        private readonly Sprite[][] _confettiKinds;
        private readonly float[] _rollDust = new float[World.MaxCats];
        private readonly float[] _chaseLine = new float[World.MaxCats];
        private IMatchScene _scene;
        private int _nextSticker;

        // 시뮬레이션의 난수를 건드리지 않는 그림만의 난수
        private uint _noise = 2463534242u;

        public ImpactFx(Transform parent, MatchArtAsset art, ImpactFxAsset fx, CatMoveAsset move, WordSticker stickerPrefab)
        {
            _fx = fx;
            _move = move;
            _starBig = new[] { art.StarBig };
            _starSmall = new[] { art.StarSmall };
            _line = new[] { art.SpeedLine };
            _boxScrap = new[] { art.BoxScrap };
            _yarnEnd = new[] { art.YarnUnravelled };
            _springPopped = new[] { art.SpringPopped };
            _cucumber = new[] { art.Cucumber };
            _dustFrames = art.CopyDust();
            _confettiKinds = art.CopyConfetti();
            _bursts = new SpritePool(parent, "Burst", fx.BurstPool, art.StarBig, art.SpriteMaterial);
            _sparks = new SpritePool(parent, "Spark", fx.SparkPool, art.StarSmall, art.SpriteMaterial);
            _dust = new SpritePool(parent, "Dust", fx.DustPool, _dustFrames[0], art.SpriteMaterial);
            _lines = new SpritePool(parent, "SpeedLine", fx.LinePool, art.SpeedLine, art.SpriteMaterial);
            _confetti = new SpritePool(parent, "Confetti", fx.ConfettiCount, _confettiKinds[0][0], art.SpriteMaterial);
            _stickers = new WordSticker[fx.WordPool];
            for (int i = 0; i < _stickers.Length; i++)
            {
                _stickers[i] = Object.Instantiate(stickerPrefab, parent);
                _stickers[i].name = "WordSticker" + i;
                _stickers[i].Build(fx, DrawOrder.Word);
            }
        }

        /// <summary>흔들림 줄이기를 쓰는가: 쫓는 동안 되풀이되는 선을 그리지 않는다. 돌진의 한 줄은 신호라 남긴다.</summary>
        public bool IsCalm { get; set; }

        /// <summary>지금 보이는 속도선의 수 (테스트가 본다).</summary>
        public int LinesShown => _lines.Visible;

        /// <summary>내리고 있는 색종이의 수 (테스트가 본다).</summary>
        public int ConfettiShown => _confetti.Visible;

        /// <summary>마지막에 뜬 딱지가 아직 보이면 그 낱말 (테스트가 본다).</summary>
        public bool TryGetWord(out WordKind word)
        {
            WordSticker last = _stickers[(_nextSticker + _stickers.Length - 1) % _stickers.Length];
            word = last.Word;
            return last.IsShown;
        }

        public void BeginTurn(IMatchScene scene)
        {
            _scene = scene;
            _leavesCucumber = false;
            _bursts.Clear();
            _sparks.Clear();
            _dust.Clear();
            _lines.Clear();
            _confetti.Clear();
            foreach (WordSticker sticker in _stickers) sticker.Hide();
        }

        public void OnSimEvent(SimEvent e)
        {
            World world = _scene.World;

            // 맵의 장치와 임자 없는 오이의 사건에는 Actor 가 없다 (−1)
            CatBody actor = world.GetCat(Mathf.Max(0, e.Actor));
            bool isMine = e.Actor == _scene.PlayerCat;
            switch (e.Type)
            {
                case SimEventType.LungeStart:
                    Line(actor, (e.Flags & SimEvent.FlagCharged) != 0);
                    break;
                case SimEventType.Hit:
                    bool isCharged = (e.Flags & SimEvent.FlagCharged) != 0;
                    CatBody target = world.GetCat(e.Target);
                    Burst(Middle(actor, target), Mathf.Max(actor.Y, target.Y), isCharged);
                    Puff(target, _fx.LandDust);
                    if (isCharged) Say(WordKind.Charge, actor, target, _fx.WordSizeCharge);
                    else if (isMine || e.Target == _scene.PlayerCat) Say(WordKind.Hit, actor, target, _fx.WordSizeShove);
                    break;
                case SimEventType.Clash:
                    Burst(new Vector2(e.X, e.Y), Mathf.Max(actor.Y, world.GetCat(e.Target).Y), false);
                    Say(WordKind.Clash, actor, world.GetCat(e.Target), _fx.WordSizeShove);
                    break;
                case SimEventType.ArmorBounce:
                    Burst(Middle(actor, world.GetCat(e.Target)), Mathf.Max(actor.Y, world.GetCat(e.Target).Y), true);
                    Say(WordKind.Bounce, actor, world.GetCat(e.Target), _fx.WordSizeShove);
                    break;
                case SimEventType.ArmorOn:
                    Scatter(new Vector2(e.X, e.Y + _fx.BurstLift), _fx.SparksCharge, 1f, _starSmall, DrawOrder.Depth(actor.Y) + DrawOrder.Under);

                    // 맞은 순간에 켜지므로 그 낱말과 겹친다: 근성만 남긴다
                    foreach (WordSticker sticker in _stickers) sticker.Hide();
                    Say(WordKind.Grit, actor, actor, _fx.WordSizeCharge);
                    break;
                case SimEventType.Whiff:
                    if (isMine) Say(WordKind.Whiff, actor, actor, _fx.WordSizeShove);
                    break;
                case SimEventType.WallBounce:
                case SimEventType.Bowl:
                    Scatter(new Vector2(e.X, e.Y + _fx.BurstLift), _fx.SparksShove, 1f);
                    break;
                case SimEventType.BoxTilt:
                    Scatter(new Vector2(e.X, e.Y + _fx.BurstLift), _fx.SparksShove, 1f);
                    break;
                case SimEventType.BoxCollapse:
                    Scatter(new Vector2(e.X, e.Y + _fx.BurstLift), _fx.SparksCharge, _fx.SparkPowerBox);
                    break;
                default:
                    OnItemEvent(e, world);
                    break;
            }
        }

        // 소품의 사건 (허브 §8)
        private void OnItemEvent(SimEvent e, World world)
        {
            // 앞의 사건들은 Target 이 고양이가 아닐 수 있다 (길목, 상자 더미)
            if (e.Type < SimEventType.ItemUsed) return;

            // 장치가 움직이기 시작한 사건의 Target 은 장치 번호다. 장화나 순찰이 있는 맵의 거대 털실은 고양이의 수를 넘는다.
            if (e.Type >= SimEventType.WindWarn && e.Type <= SimEventType.GiantYarnStart) return;
            CatBody actor = world.GetCat(e.Actor >= 0 ? e.Actor : 0);
            CatBody target = world.GetCat(e.Target >= 0 ? e.Target : actor.Index);
            var at = new Vector2(e.X, e.Y);
            switch (e.Type)
            {
                case SimEventType.YarnHit:
                    Burst(at, target.Y, false);
                    Puff(target, _fx.LandDust);
                    Say(WordKind.Hit, target, target, _fx.WordSizeShove);
                    break;
                case SimEventType.YarnReturned:
                    Burst(at, actor.Y, false);
                    Say(WordKind.Bounce, actor, actor, _fx.WordSizeShove);
                    break;
                case SimEventType.YarnBounce:
                    Scatter(at, _fx.SparksBounce, _fx.SparkPowerBounce, _starSmall);
                    break;
                case SimEventType.ItemBlocked:
                    Burst(Middle(actor, target), Mathf.Max(actor.Y, target.Y), false);
                    Say(WordKind.Bounce, actor, target, _fx.WordSizeShove);
                    break;
                case SimEventType.BoxOff:
                    // 시간이 다해 벗은 상자는 조용히 접힌다
                    Scatter(at + Vector2.up * _fx.BurstLift, e.Flags == 0 ? _fx.ScrapsFold : _fx.ScrapsTorn, _fx.ScrapPower, _boxScrap);
                    Puff(actor, _fx.LandDust);
                    break;
                case SimEventType.SpringLaunch:
                    Leave(_springPopped, at, _fx.PoppedSeconds);
                    Puff(target, _fx.LandDust);
                    Say(WordKind.Spring, target, target, _fx.WordSizeShove);
                    break;
                case SimEventType.SpringLand:
                    Puff(actor, _fx.LandDust);
                    break;
                case SimEventType.SpringBump:
                case SimEventType.VacuumBump:
                    Burst(Middle(actor, target), Mathf.Max(actor.Y, target.Y), false);
                    Puff(target, _fx.LandDust);
                    break;
                case SimEventType.CucumberScare:
                    Scatter(at + Vector2.up * _fx.BurstLift, _fx.SparksShove, 1f, _starSmall, DrawOrder.Depth(target.Y) + DrawOrder.Under);
                    Say(WordKind.Scare, target, target, _fx.WordSizeCharge);
                    _leavesCucumber = true;
                    break;
                case SimEventType.VacuumCrash:
                    Burst(at, actor.Y, false);
                    Say(WordKind.Dizzy, actor, actor, _fx.WordSizeShove);
                    break;
                case SimEventType.HazardBump:
                    Burst(at, target.Y, true);
                    Puff(target, _fx.LandDust);
                    Say(WordKind.Hit, target, target, _fx.WordSizeShove);
                    break;
                case SimEventType.FallReturn:
                    Puff(actor, _fx.LandDust);
                    break;
                case SimEventType.ItemRefill:
                    Scatter(at + Vector2.up * _fx.BurstLift, _fx.SparksBounce, _fx.SparkPowerBounce, _starSmall);
                    break;
                case SimEventType.ItemGone:
                    OnItemGone((ItemKind)Mathf.RoundToInt(e.Value), at, (e.Flags & SimEvent.FlagCleared) != 0);
                    break;
            }
        }

        private void OnItemGone(ItemKind kind, Vector2 at, bool wasCleared)
        {
            if (kind == ItemKind.Yarn)
            {
                Leave(_yarnEnd, at, _fx.YarnEndSeconds);
            }
            else if (kind == ItemKind.Cucumber && wasCleared)
            {
                // 털실이나 청소기가 치운 오이는 튕겨 나간다
                Scatter(at, 1, _fx.ScrapPower, _cucumber);
            }
            else if (kind == ItemKind.Cucumber && _leavesCucumber)
            {
                // 놀래킨 오이는 그 자리에 잠깐 남는다. 고양이가 무엇에 놀랐는지가 보인다 (같은 틱에 놀람 → 사라짐의 순서로 온다).
                Leave(_cucumber, at, _fx.CucumberStaySeconds);
            }

            if (kind == ItemKind.Cucumber) _leavesCucumber = false;
        }

        // 소품이 있던 자리에 잠깐 남는 그림
        private void Leave(Sprite[] frames, Vector2 at, float seconds)
        {
            var bit = new SpritePool.Bit
            {
                Frames = frames,
                Position = at + Vector2.down * FeetDrop,
                StartSize = 1f,
                EndSize = 1f,
                Seconds = seconds,
            };
            _bursts.Emit(bit, DrawOrder.Depth(at.y - FeetDrop) + DrawOrder.Behind);
        }

        /// <summary>발 하나를 굴렀다. 뒤쪽으로 작은 먼지가 인다.</summary>
        public void Step(CatBody cat, Vector2 velocity)
        {
            float heaviness = _move.Heaviness(cat.Spec.Weight);
            var at = new Vector2(cat.X + (Random() - 0.5f) * _fx.DustDrift * 2f, cat.Y - FeetDrop);
            EmitDust(at, -velocity * _fx.DustDrift + Vector2.up * _fx.DustRise, _fx.DustSize.At(heaviness), cat.Y);
        }

        /// <summary>날아가던 몸이 땅에 닿았다.</summary>
        public void Land(CatBody cat)
        {
            Puff(cat, _fx.LandDust);
        }

        /// <summary>우리가 이겼다: 화면 위에서 색종이가 내린다.</summary>
        public void Celebrate(Vector2 top)
        {
            for (int i = 0; i < _fx.ConfettiCount; i++)
            {
                var bit = new SpritePool.Bit
                {
                    Frames = _confettiKinds[(int)(Random() * _confettiKinds.Length) % _confettiKinds.Length],
                    Position = top + new Vector2((Random() * 2f - 1f) * _fx.ConfettiSpread, Random() * _fx.ConfettiFall + _fx.ConfettiAbove),
                    Velocity = new Vector2((Random() * 2f - 1f), -_fx.ConfettiFall * Around(_fx.ConfettiFallJitter)),
                    Angle = Random() * 360f,
                    Spin = (Random() * 2f - 1f) * _fx.ConfettiSpin,
                    StartSize = _fx.ConfettiSize,
                    EndSize = _fx.ConfettiSize,
                    Seconds = _fx.ConfettiSeconds * Around(_fx.ConfettiSecondsJitter),
                };
                _confetti.Emit(bit, DrawOrder.Star);
            }
        }

        /// <summary>한 프레임. worldDelta 는 히트스톱 동안 0 이다: 먼지는 판과 함께 멈추고 별과 딱지는 계속 터진다.</summary>
        public void Render(float deltaTime, float worldDelta)
        {
            TrailRolls(worldDelta);
            if (!IsCalm) TrailChases(worldDelta);
            _bursts.Render(deltaTime);
            _sparks.Render(deltaTime);
            _dust.Render(worldDelta);
            _lines.Render(worldDelta);
            _confetti.Render(deltaTime);
            for (int i = 0; i < _stickers.Length; i++) _stickers[i].Render(deltaTime);
        }

        private void TrailRolls(float worldDelta)
        {
            World world = _scene.World;
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                var velocity = new Vector2(cat.Vx, cat.Vy);
                bool isRolling = cat.State == CatState.Roll && velocity.sqrMagnitude > _fx.RollDustMinSpeed * _fx.RollDustMinSpeed;
                _rollDust[i] = isRolling ? _rollDust[i] + worldDelta : 0f;
                if (_rollDust[i] < _fx.RollDustEvery) continue;
                _rollDust[i] -= _fx.RollDustEvery;
                Step(cat, velocity);
            }
        }

        // 깃발을 쫓아 빨라진 고양이의 뒤에 작은 선이 끊어지지 않고 이어진다
        private void TrailChases(float worldDelta)
        {
            World world = _scene.World;
            if (world.Phase == TurnPhase.Done) return;
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);

                // 걷는 고양이의 속도(Vx, Vy)는 0 이다: 날아갈 때만 쓰는 값이라 보는 쪽으로 긋는다
                bool isChasing = cat.Chasing && cat.State == CatState.Free;
                _chaseLine[i] = isChasing ? _chaseLine[i] + worldDelta : 0f;
                if (_chaseLine[i] < _fx.ChaseLineEvery) continue;
                _chaseLine[i] -= _fx.ChaseLineEvery;
                EmitLine(cat, new Vector2(cat.FaceX, cat.FaceY), _fx.ChaseLineSize, Vector2.zero);
            }
        }

        private void Burst(Vector2 at, float upperY, bool isCharged)
        {
            float size = isCharged ? _fx.BurstSizeCharge : _fx.BurstSizeShove;
            var bit = new SpritePool.Bit
            {
                Frames = _starBig,
                Position = at + Vector2.up * _fx.BurstLift,
                Angle = Random() * 360f,
                StartSize = size,
                EndSize = size * _fx.BurstGrow,
                Seconds = _fx.BurstSeconds,
            };

            // 뒤에 선 고양이보다도 뒤에 그린다: 얼굴은 그대로 보이고 별의 뿔이 둘레로 나온다
            _bursts.Emit(bit, DrawOrder.Depth(upperY) + DrawOrder.Behind);

            // 작은 별도 몸 밑에서 튀어나온다: 부딪친 얼굴 위에 얹히지 않는다
            int count = isCharged ? _fx.SparksCharge : _fx.SparksShove;
            Scatter(at + Vector2.up * _fx.BurstLift, count, isCharged ? _fx.SparkPowerCharge : 1f, _starSmall, DrawOrder.Depth(upperY) + DrawOrder.Under);
        }

        private void Scatter(Vector2 at, int count, float power)
        {
            Scatter(at, count, power, _starSmall);
        }

        private void Scatter(Vector2 at, int count, float power, Sprite[] frames)
        {
            Scatter(at, count, power, frames, DrawOrder.Star);
        }

        private void Scatter(Vector2 at, int count, float power, Sprite[] frames, int order)
        {
            if (count <= 0) return;
            float first = Random() * FullTurn;
            for (int i = 0; i < count; i++)
            {
                float angle = first + FullTurn * i / count;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var bit = new SpritePool.Bit
                {
                    Frames = frames,
                    Position = at + direction * _fx.SparkStart,
                    Velocity = direction * (_fx.SparkSpeed * power * Around(_fx.SparkSpeedJitter)),
                    Drag = _fx.SparkDrag,
                    Angle = Random() * 360f,
                    Spin = i % 2 == 0 ? _fx.SparkSpin : -_fx.SparkSpin,
                    StartSize = _fx.SparkSize * power,
                    EndSize = _fx.SparkSize * power * _fx.SparkShrink,
                    Seconds = _fx.SparkSeconds,
                };
                _sparks.Emit(bit, order);
            }
        }

        private void Puff(CatBody cat, int count)
        {
            float size = _fx.DustSize.At(_move.Heaviness(cat.Spec.Weight));
            for (int i = 0; i < count; i++)
            {
                float angle = FullTurn * (i + 0.5f) / count;
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * _fx.LandDustFlat) * _fx.LandDustSpeed;
                EmitDust(new Vector2(cat.X, cat.Y - FeetDrop), velocity, size, cat.Y);
            }
        }

        private void EmitDust(Vector2 at, Vector2 velocity, float size, float catY)
        {
            var bit = new SpritePool.Bit
            {
                Frames = _dustFrames,
                Position = at,
                Velocity = velocity,
                Drag = _fx.DustDrag,
                StartSize = size,
                EndSize = size * _fx.DustGrow,
                Seconds = _fx.DustSeconds,
            };
            _dust.Emit(bit, DrawOrder.Depth(catY - FeetDrop) + DrawOrder.Behind);
        }

        private void Line(CatBody cat, bool isCharged)
        {
            var direction = new Vector2(cat.LungeX, cat.LungeY);
            EmitLine(cat, direction, isCharged ? _fx.LineSizeCharge : _fx.LineSize, direction * _fx.SparkSpeed);
        }

        private void EmitLine(CatBody cat, Vector2 direction, float size, Vector2 velocity)
        {
            var bit = new SpritePool.Bit
            {
                Frames = _line,
                Position = new Vector2(cat.X, cat.Y) - direction * _fx.LineBehind,
                Velocity = velocity,
                Drag = _fx.SparkDrag,
                Angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f,
                StartSize = size,
                EndSize = size,
                Seconds = _fx.LineSeconds,
            };
            _lines.Emit(bit, DrawOrder.Depth(cat.Y - FeetDrop) + DrawOrder.Behind);
        }

        // 딱지는 둘 가운데 위에 선 고양이의 머리 위에 붙고, 둘이 움직이면 그 위로 따라 올라간다 (얼굴을 덮지 않는다)
        private void Say(WordKind word, CatBody a, CatBody b, float size)
        {
            float x = Mathf.Clamp((a.X + b.X) * 0.5f, -_fx.WordLimitX, _fx.WordLimitX);
            WordSticker sticker = _stickers[_nextSticker];
            _nextSticker = (_nextSticker + 1) % _stickers.Length;
            sticker.Show(word, a, b, x, size, (Random() * 2f - 1f) * _fx.WordTilt);
        }

        private static Vector2 Middle(CatBody a, CatBody b)
        {
            return new Vector2((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f);
        }

        // 1 을 가운데로 위아래 jitter 만큼 흩는다
        private float Around(float jitter)
        {
            return 1f + (Random() * 2f - 1f) * jitter;
        }

        private float Random()
        {
            _noise ^= _noise << 13;
            _noise ^= _noise >> 17;
            _noise ^= _noise << 5;
            return (_noise & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
