"""소리마다의 목표 크기와 들여오기 값. make_sounds.py 가 잰 길이, 크기와 함께 sounds.json 에 적는다.

LEVEL   가장 큰 0.2 초의 크기 (LUFS 눈금). 정적 다음의 툭이 가장 또렷하고, 겨누는 동안의 것은 겨우 들린다
CUES    (높이 흔들림, 함께 나는 수, 틈 초, 우선순위, 쓰는 때). 음이 있는 소리는 흔들지 않는다
맑은 음은 Vorbis 70, 잡음 같은 소리만 ADPCM (형제 게임들에서 잰 대로다)
"""
SFX_VOLUME, BGM_VOLUME = 0.6, 0.5
BGM_LUFS = -20.0

LEVEL = {
    "Ball_Soft": -28.0, "Ball_Mid": -24.0, "Ball_Hard": -21.0, "Paw_Strike": -24.0, "Cushion": -21.0, "Belly": -22.0,
    "Rattle": -21.0, "Roll_Down": -22.0, "Tap": -17.0, "Brush": -27.0, "Hop_Off": -26.0, "Hop_On": -23.0, "Step": -30.0,
    "Aim_Tick": -33.0, "Chalk_Rub": -30.0, "Catch": -19.0,
    "Clock_Tick": -26.0, "Clock_Wind": -23.0, "Chalk_Mark": -27.0, "Chalk_Line": -27.0, "Chalk_Write": -25.0,
    "Key": -22.0, "Lamp_Cord": -22.0, "UI_Tap": -24.0, "UI_Back": -24.0,
    "Jingle_Won": -18.0, "Jingle_Lost": -19.0, "Jingle_Solved": -19.0, "Rain": -27.0,
    "Count_One": -23.0, "Count_Two": -22.5, "Count_Three": -22.0, "Bell": -19.0, "Paw_Drag": -25.0, "Tip_Centre": -30.0,
}

NOISY = ("Paw_Strike", "Belly", "Brush", "Hop_Off", "Step", "Chalk_Rub", "Chalk_Mark", "Chalk_Line", "Chalk_Write", "Paw_Drag")

CUES = {
    "Ball_Soft": (0.02, 6, 0.0, 3, "BallHit, Struck. 가장 센 샷의 몫 0.12 아래"),
    "Ball_Mid": (0.02, 6, 0.0, 4, "BallHit, Struck. 0.12–0.42"),
    "Ball_Hard": (0.02, 6, 0.0, 5, "BallHit, Struck. 0.42 위"),
    "Paw_Strike": (0.03, 2, 0.05, 6, "Struck. 공의 딱과 함께"),
    "Cushion": (0.04, 3, 0.0, 3, "CushionHit"),
    "Belly": (0.03, 2, 0.05, 6, "SoftHit"),
    "Rattle": (0.03, 3, 0.03, 7, "Pocketed, 그리고 Tapped 의 0.1 초 뒤"),
    "Roll_Down": (0.03, 2, 0.05, 6, "Pocketed 의 0.14 초 뒤"),
    "Tap": (0.02, 2, 0.05, 9, "Tapped"),
    "Brush": (0.03, 1, 0.05, 6, "안 닿은 앞발이 젓기 시작할 때"),
    "Hop_Off": (0.03, 2, 0.05, 5, "Seated (옮겼을 때), 장면의 뛰기"),
    "Hop_On": (0.03, 2, 0.05, 5, "Hop_Off 뒤, 솟아 앉을 때"),
    "Step": (0.05, 3, 0.05, 1, "첫 장면과 엔딩의 뛰는 발"),
    "Aim_Tick": (0.0, 2, 0.04, 1, "선이 공의 한가운데를 지날 때"),
    "Chalk_Rub": (0.04, 2, 0.03, 2, "세기가 한 칸 바뀔 때. 진동과 함께"),
    "Catch": (0.0, 1, 0.1, 8, "상대의 샷 끝에 내 앞발이 색 공을 먹은 0.32 초 뒤"),
    "Clock_Tick": (0.0, 2, 0.05, 9, "정적, 느린 끝 구름"),
    "Clock_Wind": (0.0, 1, 0.1, 7, "시계의 바늘이 돌기 시작할 때"),
    "Chalk_Mark": (0.03, 2, 0.05, 4, "점수가 칠판의 칸에 닿을 때"),
    "Chalk_Line": (0.03, 1, 0.1, 3, "칠판에 차례의 까닭이나 결과가 적힐 때"),
    "Chalk_Write": (0.0, 1, 0.1, 6, "엔딩에서 사장님이 한 줄을 쓰는 동안"),
    "Key": (0.0, 1, 0.1, 8, "엔딩의 첫 마디"),
    "Lamp_Cord": (0.0, 1, 0.1, 8, "엔딩에서 줄이 다 당겨진 때"),
    "UI_Tap": (0.0, 2, 0.04, 6, "단추"),
    "UI_Back": (0.0, 1, 0.04, 6, "돌아가기, 닫기"),
    "Jingle_Won": (0.0, 1, 0.3, 9, "Won, 내가 이김"),
    "Jingle_Lost": (0.0, 1, 0.3, 9, "Won, 내가 짐"),
    "Jingle_Solved": (0.0, 1, 0.3, 9, "Solved"),
    "Rain": (0.0, 1, 0.0, 0, "비 오는 두 판(2시, 3시)의 창밖. 환경음 자리에 깐다"),
    "Count_One": (0.0, 2, 0.0, 8, "옆 당구대의 CushionCounted. 첫째 쿠션"),
    "Count_Two": (0.0, 2, 0.0, 8, "둘째. 고양이 앞이면 앞의 것 0.07 초 뒤"),
    "Count_Three": (0.0, 2, 0.0, 8, "셋째부터"),
    "Bell": (0.0, 1, 0.1, 9, "옆 당구대의 Scored: 둘째 공에 닿은 그 프레임"),
    "Paw_Drag": (0.03, 2, 0.05, 6, "옆 당구대의 Pawed: 앞발이 공을 끌기 시작할 때"),
    "Tip_Centre": (0.0, 1, 0.04, 2, "당점이 한가운데에 붙을 때. 진동과 함께"),
}


def cue_of(name):
    """SFX_Ball_Soft_01 → Ball_Soft."""
    bare = name[len("SFX_"):]
    return bare if bare in CUES else bare[:-3]


def sfx_import(name, seconds, loop):
    cue = cue_of(name)
    jitter, voices, gap, priority, use = CUES[cue]
    noisy = cue in NOISY
    return {"cue": cue, "forceToMono": True, "loadType": "DecompressOnLoad" if seconds <= 0.4 else "CompressedInMemory",
            "compression": "ADPCM" if noisy else "Vorbis", "quality": None if noisy else 0.7, "preload": True, "loadInBackground": False,
            "volume": SFX_VOLUME, "pitchJitter": jitter, "maxVoices": voices, "minInterval": gap, "priority": priority, "loop": loop, "use": use}


def bgm_import(use):
    return {"cue": None, "forceToMono": False, "loadType": "CompressedInMemory", "compression": "Vorbis", "quality": 0.55,
            "preload": True, "loadInBackground": False, "volume": BGM_VOLUME, "loop": True, "use": use}
