"""소리마다의 들여오기 값과 트는 법. make_sounds.py 가 재어 본 길이·크기와 함께 sounds.json 에 적는다.

compression  맑은 음은 ADPCM 으로 누르면 빈 대역에 지글거림이 남아 (냥막자에서 잰 것) Vorbis 70 으로 한다. 잡음 같은 소리만 ADPCM
volume       음량의 시작값. 파일의 크기는 이미 맞춰 두었으므로 효과음은 모두 같고 고리는 게임이 빠르기로 곱한다
pitchJitter  높이가 있는 소리는 0 (곡의 음계에서 벗어나지 않게)
"""
SFX_VOLUME, BGM_VOLUME = 0.58, 0.42
NOISY = ("Tap_Soft", "Tap_Mid", "Tap_Hard", "Roll_Wood", "Roll_Foil", "Books_Bounce", "Pounce_Purr", "Pounce_Leap", "Pounce_Hit", "Pounce_Catch", "Belly_In",
         "Roll_Grass", "Roll_Sand", "Roll_Asphalt", "Roll_Box", "Ball_Yarn", "Ball_Foil", "Ball_Mouse", "Ball_Snowball", "Hedge_Bounce", "Sand_In", "Sand_Dig", "Box_In", "Box_Cat",
         "Catnip_Step", "Sun_Flop", "Sun_Stretch", "Nabi_Bat", "Kkami_Push", "Step_Wood", "Step_Grass", "Step_Sand", "Step_Stone", "Page_Turn", "Hand_Roll", "Hand_Catch")

ROLLING = "이 공이 구르는 동안 바닥 위에 얹는다. 높이 = clamp(v / 3.4, 0.75, 1.25), 음량은 방울처럼 sqrt(clamp(v / 0.9, 0, 1))"
STEP = "고양이가 달리는 동안 발이 닿을 때. 달리는 그림이 두 번 바뀔 때마다 하나 (1 u, 1초에 일곱 번쯤)."

#        묶음            (높이 흔들림, 함께 나는 수, 틈 초, 우선순위, 쓰는 때)
PLAY = {
    "Tap_Soft": (0.03, 2, 0.05, 6, "톡, 세기 p < 0.34. 발이 공에 닿는 프레임"),
    "Tap_Mid": (0.03, 2, 0.05, 6, "톡, 0.34 ≤ p < 0.72"),
    "Tap_Hard": (0.03, 2, 0.05, 6, "톡, p ≥ 0.72"),
    "Aim_Tick": (0.0, 2, 0.03, 1, "당김이 10 % 를 넘을 때마다. 변형 둘이 번갈아 난다. 높이를 1.0 + 0.35 × p 로 준다"),
    "Roll_Wood": (0.0, 1, 0.0, 3, "공이 마루를 구르는 동안. 높이 = clamp(v / 4.0, 0.6, 1.3), 음량 = clamp(v / 7.4, 0, 1)^0.7. 서면 0.08 초에 줄여 끈다. 느린 시간에는 v × 0.45 로 듣는다 (어림값. 0.2 그대로면 멎은 듯 들릴까 봐 덜 줄였다. 들어 보고 정한다)"),
    "Roll_Foil": (0.0, 1, 0.0, 3, "공이 은박지 위에 있는 동안. Roll_Wood 와 0.05 초에 갈아탄다. 높이와 음량은 같은 식"),
    "Bell_Slow": (0.0, 1, 0.0, 4, "방울 공. 셋을 함께 돌리고 빠르기로 섞는다: 1.4 u/s 에서 이것만"),
    "Bell_Mid": (0.0, 1, 0.0, 4, "방울 공. 3.4 u/s 에서 이것만. 사이는 √ 로 섞는다"),
    "Bell_Fast": (0.0, 1, 0.0, 4, "방울 공. 6.2 u/s 위에서 이것만. 높이는 늘 1"),
    "Wall_Bounce": (0.04, 2, 0.05, 5, "벽에 튕김. 음량에 부딪친 빠르기를 곱한다"),
    "Books_Bounce": (0.04, 2, 0.05, 5, "책 더미 같은 낮은 것에 튕김"),
    "Pounce_Ready": (0.0, 1, 0.3, 7, "덮칠 수 있게 된 순간 (한 타에 한 번)"),
    "Pounce_Purr": (0.0, 1, 0.0, 6, "느려진 동안. 0.15 초에 올리고, 누르면 음량 ×1.4, 놓으면 0.12 초에 내린다"),
    "Pounce_Leap": (0.03, 1, 0.1, 7, "놓은 순간 (0.2 초를 난다)"),
    "Pounce_Hit": (0.02, 1, 0.1, 9, "치기가 닿는 순간. 0.06 초 멈춤 뒤의 통은 파일 안에 있다"),
    "Pounce_Catch": (0.03, 1, 0.1, 8, "잡기가 닿는 순간"),
    "Pounce_Dunk": (0.0, 1, 0.1, 9, "컵 위에서 잡음. Catch 와 Cup_In 대신 이것 하나"),
    "Cup_In": (0.0, 1, 0.1, 9, "공이 컵에 떨어지는 프레임 (결과 띠보다 먼저)"),
    "Cup_Lip": (0.0, 1, 0.2, 8, "컵 가장자리를 돌아 나갈 때"),
    "Jingle_Ace": (0.0, 1, 0.5, 9, "한 번에 넣음. Stamp_Best 0.25 초 뒤. 곡을 DipMusic(0.35, 1.6, 0.8) 로 물린다"),
    "Stamp_In": (0.0, 1, 0.05, 8, "도장: 넣었다"),
    "Stamp_Par": (0.0, 1, 0.05, 8, "도장: 파"),
    "Stamp_Best": (0.0, 1, 0.05, 8, "도장: 고양이의 한 수"),
    "Shot_Rewind": (0.0, 1, 0.1, 7, "다시 하기 (0.35 초)"),
    "UI_Tap": (0.0, 1, 0.05, 5, "단추"),
    "UI_Back": (0.0, 1, 0.05, 5, "닫기, 뒤로"),
    "Belly_In": (0.03, 1, 0.1, 7, "공이 모찌의 배에 닿음"),
    "Belly_Out": (0.02, 1, 0.1, 8, "모찌가 품은 공을 덮쳐 침. Pounce_Hit 과 함께, Hit 은 0.6 배로"),
    "Mochi_SleepTalk": (0.02, 1, 2.0, 2, "Belly_In 0.5 초 뒤, 셋에 한 번쯤"),

    # 바닥 (sfx_course.py). 높이와 음량은 Roll_Wood 와 같은 식이고 0.05 초에 갈아탄다
    "Roll_Grass": (0.0, 1, 0.0, 3, "마당과 골프장의 바닥"),
    "Roll_Sand": (0.0, 1, 0.0, 3, "모래 위"),
    "Roll_Asphalt": (0.0, 1, 0.0, 3, "골목의 바닥"),
    "Roll_Box": (0.0, 1, 0.0, 3, "BoxEntered 부터 BoxLeft 까지 상자 안"),

    # 공. BallKind 의 이름과 같다. 방울공만 Bell_* 셋이다
    **{f"Ball_{name}": (0.0, 1, 0.0, 4, ROLLING) for name in ("Yarn", "PingPong", "Walnut", "Tomato", "Foil", "Mouse", "BottleCap", "Acorn", "Snowball", "Golf")},
    "Ball_Moon": (0.0, 1, 0.0, 4, "달이 구르는 동안. 음이 있어 높이는 늘 1, 음량만 빠르기를 따른다"),

    # 튕김. 음량에 부딪친 빠르기를 곱한다
    "Fence_Bounce": (0.04, 2, 0.05, 5, "마당의 높은 벽 (하얀 나무 울타리)"),
    "Stone_Bounce": (0.04, 2, 0.05, 5, "골목의 높은 벽 (돌담). 골프장을 두른 자연석도"),
    "Hedge_Bounce": (0.04, 2, 0.05, 5, "골프장의 높은 벽 (산울타리). 마당을 두른 산울타리도"),
    "Brick_Bounce": (0.04, 2, 0.05, 5, "마당과 골목의 낮은 것 (벽돌)"),
    "Log_Bounce": (0.04, 2, 0.05, 5, "골프장의 낮은 것 (통나무)"),

    # 장치
    "Water_In": (0.02, 1, 0.1, 8, "Splashed"),
    "Water_Back": (0.0, 1, 0.1, 6, "젖은 공이 물에서 나오는 순간 (Splashed 0.25 초 뒤). 0.45 초에 친 자리에 닿는다"),
    "Sand_In": (0.03, 1, 0.1, 6, "SandEntered. 음량에 들어선 빠르기를 곱한다"),
    "Sand_Dig": (0.03, 1, 0.2, 5, "모래에 선 공을 팔 때"),
    "Box_In": (0.02, 1, 0.1, 7, "BoxEntered"),
    "Box_Out": (0.02, 1, 0.1, 7, "BoxLeft"),
    "Box_Cat": (0.03, 1, 0.1, 5, "CatBoxed 와 CatUnboxed. 두 벌이 들고 나는 짝이다"),
    "Catnip_Step": (0.02, 1, 0.3, 6, "CatnipStepped. 0.1 초 뒤 목소리 Happy"),
    "Sun_Flop": (0.03, 1, 0.3, 6, "SunNapped. 0.35 초 뒤 목소리 Yawn"),
    "Sun_Stretch": (0.02, 1, 0.3, 4, "공이 서서 볕에서 일어날 때"),
    "Nabi_Bat": (0.03, 1, 0.1, 8, "NabiBatted"),
    "Kkami_Push": (0.02, 1, 0.1, 7, "KkamiPushed"),

    # 컵. 방울공과 달은 Cup_In
    "Cup_Soft": (0.0, 1, 0.1, 9, "Cup_In 대신: 털실공, 방울토마토, 쥐 인형, 눈송이 공"),
    "Cup_Hard": (0.0, 1, 0.1, 9, "Cup_In 대신: 탁구공, 호두, 도토리, 골프공"),
    "Cup_Tin": (0.0, 1, 0.1, 9, "Cup_In 대신: 은박 뭉치, 병뚜껑"),

    # 발소리
    "Step_Wood": (0.05, 2, 0.12, 0, STEP + " 거실. 상자 안에서도"),
    "Step_Grass": (0.05, 2, 0.12, 0, STEP + " 마당과 골프장"),
    "Step_Sand": (0.05, 2, 0.12, 0, STEP + " 모래 위"),
    "Step_Stone": (0.05, 2, 0.12, 0, STEP + " 골목"),

    # 책과 소식 (sfx_book.py)
    "Page_Turn": (0.03, 1, 0.06, 5, "책장이 넘어갈 때 (갈피, 앞뒤 단추, 밀기, 크레딧). UI_Tap 대신"),
    "News_Ball": (0.0, 1, 0.3, 8, "새 공의 소식이 뜰 때. 곡을 DipMusic(0.6, 0.8, 0.5)"),
    "News_Rule": (0.0, 1, 0.3, 8, "새 부칙의 소식이 뜰 때. 공과 겹치면 공을 먼저, 0.9 초 뒤에"),
    "News_Daily": (0.0, 1, 0.3, 8, "오늘의 홀이 처음 열려 타이틀에 나타날 때"),
    "Daily_Paw": (0.0, 1, 0.1, 8, "달력에 발자국이 찍히는 프레임 (지금의 Stamp_Best 대신), 오늘의 홀의 결과 띠"),

    # 집사의 손
    "Hand_Pick": (0.0, 1, 0.1, 7, "엔딩에서 손이 컵에 닿는 프레임 (지금의 Cup_Lip 대신). 쥐고 들어 올리는 것은 파일의 0.35 초 (장면의 GripTime 과 같다)"),
    "Hand_Roll": (0.03, 1, 0.1, 6, "손이 공을 굴려 주는 순간. 공의 고리와 함께"),
    "Hand_Catch": (0.03, 1, 0.1, 6, "크레딧에서 손이 공을 받는 순간 (지금의 Pounce_Catch 대신)"),

    # 이야기 그림. 그림이 뜨고 0.15 초 뒤 한 번. 넘기면 0.2 초에 줄여 끈다
    "Story_Start": (0.0, 1, 0.5, 7, "처음: 문, 가방, 떨어진 공"),
    "Story_AfterLiving": (0.0, 1, 0.5, 7, "거실 뒤: 고양이 문, 풀밭, 새"),
    "Story_AfterBackyard": (0.0, 1, 0.5, 7, "마당 뒤: 널, 아스팔트, 풀벌레"),
    "Story_AfterAlley": (0.0, 1, 0.5, 7, "골목 뒤: 바람, 깃털, 서는 공"),

    "Jingle_Course": (0.0, 1, 0.5, 9, "코스의 마지막 홀을 마친 결과 띠. 도장 0.25 초 뒤, 곡을 DipMusic(0.35, 2.2, 0.8). 한 번에 넣었으면 Jingle_Ace 만"),
}


def sfx_import(name, group, seconds):
    key = next(k for k in PLAY if name == f"SFX_{k}" or (name.startswith(f"SFX_{k}_") and name[-2:].isdigit()))
    jitter, voices, gap, priority, use = PLAY[key]
    noisy = key in NOISY
    return {"group": group, "cue": key, "forceToMono": True, "loadType": "DecompressOnLoad" if seconds <= 0.4 else "CompressedInMemory",
            "compression": "ADPCM" if noisy else "Vorbis", "quality": None if noisy else 0.7, "preload": True, "loadInBackground": False,
            "volume": SFX_VOLUME, "pitchJitter": jitter, "maxVoices": voices, "minInterval": gap, "priority": priority, "use": use}


def _bgm(use, layer_of=None, preload=False):
    return {"group": "BGM", "cue": None, "forceToMono": False, "loadType": "CompressedInMemory", "compression": "Vorbis", "quality": 0.55,
            "preload": preload, "loadInBackground": not preload, "volume": BGM_VOLUME, "layerOf": layer_of, "use": use}


def _course(name, where):
    return {f"BGM_{name}_Low": _bgm(f"{where}. 거실의 곡과 같은 법으로 튼다"), f"BGM_{name}_Top": _bgm("층. 거실의 곡과 같다", f"BGM_{name}_Low")}


BGM_IMPORT = {
    "BGM_LivingRoom_Low": _bgm("PlayLayeredMusic(Low, Top, 음량, fade) 의 바탕. 덮치는 동안 이것만 남는다"),
    "BGM_LivingRoom_Top": _bgm("층. 바로 이어 SetMusicLayer(1, fade). 느려지면 SetMusicLayer(0, 0.12), 끝나면 SetMusicLayer(1, 0.4)", "BGM_LivingRoom_Low"),
    **_course("Backyard", "마당 (홀 10–18)"),
    **_course("Alley", "골목 (홀 19–27)"),
    **_course("Lawn", "새벽의 골프장 (홀 28–36)"),
    # 그림이 뜨자마자 나야 하므로 미리 읽는다. 한 번만 난다
    **{f"BGM_Story_{page}": _bgm(f"이야기 그림 {page}. PlayMusic(clip, 음량, loop: false, 0.3). 넘기면 다음 홀의 곡이 0.6 초에 갈아탄다", preload=True)
       for page in ("Start", "AfterLiving", "AfterBackyard", "AfterAlley")},
    "BGM_Ending_Low": _bgm("엔딩이 열릴 때 PlayLayeredMusic(Low, Top, 음량, 1.5), 층은 0. 공을 칠 때까지 이것만으로 기다린다"),
    "BGM_Ending_Top": _bgm("층. 플레이어가 공을 친 프레임에 SetMusicLayer(1, 0.5)", "BGM_Ending_Low"),
    "BGM_Credits": _bgm("크레딧의 첫 장이 펴질 때 PlayMusic(clip, 음량, loop: true, 1.2). 타이틀로 가면 거실의 곡이 0.6 초에 갈아탄다"),
}
