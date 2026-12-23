"""소리마다의 들여오기 값과 트는 법. make_sounds.py 가 재어 본 길이·크기와 함께 sounds.json 에 적는다.

compression  맑은 음은 ADPCM 으로 누르면 빈 대역에 지글거림이 남아 (냥막자에서 잰 것) Vorbis 70 으로 한다. 잡음 같은 소리만 ADPCM
volume       음량의 시작값. 파일의 크기는 이미 맞춰 두었으므로 효과음은 모두 같고 고리는 게임이 빠르기로 곱한다
pitchJitter  높이가 있는 소리는 0 (곡의 음계에서 벗어나지 않게)
"""
SFX_VOLUME, BGM_VOLUME = 0.58, 0.42
NOISY = ("Tap_Soft", "Tap_Mid", "Tap_Hard", "Roll_Wood", "Roll_Foil", "Books_Bounce", "Pounce_Purr", "Pounce_Leap", "Pounce_Hit", "Pounce_Catch", "Belly_In")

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
}


def sfx_import(name, group, seconds):
    key = next(k for k in PLAY if name == f"SFX_{k}" or (name.startswith(f"SFX_{k}_") and name[-2:].isdigit()))
    jitter, voices, gap, priority, use = PLAY[key]
    noisy = key in NOISY
    return {"group": group, "cue": key, "forceToMono": True, "loadType": "DecompressOnLoad" if seconds <= 0.4 else "CompressedInMemory",
            "compression": "ADPCM" if noisy else "Vorbis", "quality": None if noisy else 0.7, "preload": True, "loadInBackground": False,
            "volume": SFX_VOLUME, "pitchJitter": jitter, "maxVoices": voices, "minInterval": gap, "priority": priority, "use": use}


def _bgm(use, layer_of=None):
    return {"group": "BGM", "cue": None, "forceToMono": False, "loadType": "CompressedInMemory", "compression": "Vorbis", "quality": 0.55,
            "preload": False, "loadInBackground": True, "volume": BGM_VOLUME, "layerOf": layer_of, "use": use}


BGM_IMPORT = {
    "BGM_LivingRoom_Low": _bgm("PlayLayeredMusic(Low, Top, 음량, fade) 의 바탕. 덮치는 동안 이것만 남는다"),
    "BGM_LivingRoom_Top": _bgm("층. 바로 이어 SetMusicLayer(1, fade). 느려지면 SetMusicLayer(0, 0.12), 끝나면 SetMusicLayer(1, 0.4)", "BGM_LivingRoom_Low"),
}
