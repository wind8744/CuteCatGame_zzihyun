# 냥막자의 소리

게임의 모든 소리를 이 폴더의 코드가 합성한다 (`Docs/CatMakja.md` §13). 받은 녹음도, 흉내 낸 선율도 없다. `numpy` 만 쓴다 (검사 그림만 Pillow). 거르개·악기·악보·고양이 성대·검사 함수는 공통 파이프라인 `Art/Pipeline/sound/` 에 있고 (그곳 README), 이 폴더는 냥막자의 소리 표와 곡만 갖는다.

```bash
cd Art/Pipeline/makja/sound
python3 make_sounds.py                                  # Games/CatMakja/Assets/_Project/Audio/{SFX,BGM} 에 전부, 고양이 목소리만 공통 패키지에 (맥미니에서 46초)
python3 make_sounds.py --only Hit_                      # 일부만
python3 check_sounds.py --repeat --sheet <그림 폴더>      # 검사, 다시 합성해 바이트 비교, 스펙트로그램
python3 make_sounds.py --alt --out <폴더>                # 고르지 않은 안 (리코더·멜로디언 학예회). 게임 폴더에는 넣지 않는다
python3 make_demo.py --out <폴더>                        # 2분 안에 들어 보는 파일 하나와 목록 (게임 폴더와 패키지의 소리로)
```

고양이 목소리 (`SFX_{Hero,Mochi,Nabi,Kkami}_*`) 는 공통 패키지 `Shared/com.catgames.cats/Runtime/Voices/<Cat>/` 에 산다 (M10e S2). `make_sounds.py` 가 그곳에 쓰고 `make_demo.py` 가 그곳에서 읽는다. `--out` / `--dir` 로 다른 폴더를 주면 목소리도 그 폴더의 `SFX/` 에 있다.

| 파일 | 하는 일 |
|---|---|
| `_path.py` | 공통 파이프라인을 가져올 수 있게 한다. 모든 모듈이 맨 먼저 가져온다 |
| `sfx.py` | 효과음. `@sound(이름, 묶음, 목표 크기, 변형 수)` 하나가 소리 하나 (층은 공통 `layers.py`) |
| `cats.py` | 고양이 넷의 목소리를 종류와 크기로 표에 건다 (성대와 `CATS` 는 공통 `catvoice.py`) |
| `music.py` | 악보와 편곡. 냥막자의 편성 (쿵짝, 분산화음, 행진) 은 공통 `score.Song` 을 이은 `Song` 에 있다 |

난수의 씨앗은 파일 이름이라, 같은 컴퓨터에서 다시 만들면 같은 바이트가 나온다. CPU 나 numpy 판이 다르면 마지막 자리(16비트의 1)가 달라질 수 있다. 소리는 같으니 그때는 커밋하지 않는다. 공통 파이프라인으로 옮긴 뒤에도 219개 모두 같은 바이트다 (2026-12-22, numpy 2.6.0rc1).

## 게임에서 쓰는 법

어떤 사건에 무엇이 나는지는 코드가 표다: 경기 `MatchAudio`(이어지는 소리 `MatchLoops`, 목소리 `CatTalk`), 카드와 결과 `CardAudio`, 타이틀 `TitleScreen`. 수치는 `SO_AudioSet_Main`·`SO_CatVoice_*` 에 있다.

- **크기는 파일에 이미 맞춰 두었다.** 효과음은 전부 0.58 (겹칠 때의 여유), 음악은 그보다 4 dB 아래 0.37 이다.
- **변형**(`_01`, `_02` …)은 바로 앞의 것을 빼고 뽑고, 높이를 ±2–6 % 흔든다.
- **맞음**(`Hit_*`, `Wall_Slam`)은 맞은 틱에 바로 튼다. 꼬리가 히트스톱 길이만큼 늦게 나오도록 파일 안에 들어 있다 (밀치기 0.055초, 모아 치기 0.1초).
- `Charge_Build` 는 0.9초다. 누른 순간부터 틀고, 떼면 20 ms 로 줄여 끊는다. 0.4초에 `Charge_Ready`. 0.9초에는 저절로 나가므로 이을 고리가 없다.
- `Replay_Hit` 은 0.2초를 차오른 뒤 때린다: 다시 보는 순간보다 0.2초 먼저 튼다.
- **고리**: `Cat_Roll`, `Vacuum_Loop`, `GiantYarn_Roll`, `Replay_Loop`, `Race_Roll`, `*_Purr`, 그리고 승패의 짧은 곡을 뺀 음악 전부. `Vacuum_Start` 의 끝은 `Vacuum_Loop` 와 같은 높이다.
- `Cat_Roll` 은 구르는 속도로 음량과 높이(0.8–1.2)를 준다.
- **예고와 작동은 귀로 갈린다**: `check_sounds.py` 의 `PAIRS` 마다 대역의 겹침과 시간 모양의 닮음을 재서 둘 가운데 하나는 달라야 통과한다.

## 음악

맵마다 제 곡이 있다. 주제는 하나고 박자와 조, 맡는 악기가 다르다. 곡은 길이가 같은 네 구절이고, 전반·후반·다시 하기가 매번 다른 구절에서 시작한다 (같은 첫머리를 되풀이해 듣지 않게).

- `BGM_Match_{Alley,Rooftop,Market,Living}` 과 `BGM_Rush_{같은 이름}` 은 표본 수가 같다. 층은 처음부터 소리 없이 함께 돌다가 막판 10초에 올라오고, 그때 둘 다 반음 올라가며 그만큼 빨라진다. 그래서 곡이 끊기지 않는다. 층은 모노다.
- `BGM_Win_01·02`, `BGM_Lose_01·02` 는 결과 카드에서 두 기록이 다 달린 뒤에 나온다 (그 전에 나오면 승패를 미리 알려 준다). `Match_Win`·`Match_Lose` 는 턴이 끝날 때의 짧은 소리다.
- `BGM_Ending` 은 엔딩과 크레딧이 함께 쓴다.

## Unity 들여오기

`MakjaAudioBuilder` 가 이름과 길이로 건다. 고양이 목소리는 패키지의 `CatVoiceBuilder` 가 같은 규칙으로 건다.

| 묶음 | Load Type | 압축 | 그 밖 |
|---|---|---|---|
| 효과음 0.4초까지 | Decompress On Load | ADPCM | Force To Mono, Preload |
| 효과음 그보다 긴 것 | Compressed In Memory | ADPCM | 위와 같다 |
| 맑은 음 (`MakjaAudioBuilder.IsTone`) 과 목소리 (`CatVoiceBuilder`) | 길이는 위와 같다 | Vorbis 70 | ADPCM 으로 누르면 빈 대역에 지글거림이 남는다 (실측) |
| `BGM_Match_*`, `BGM_Rush_*` | Compressed In Memory | Vorbis 55 | 미리 읽지 않는다: 그 맵을 할 때 뒤에서 읽고 끝나면 내린다. 두 곡이 같은 표본에서 시작해야 해서 스트리밍하지 않는다 |
| `BGM_Win_*`, `BGM_Lose_*` | Compressed In Memory | Vorbis 55 | Preload: 정해진 때에 바로 나와야 한다 |
| `BGM_Title`, `BGM_Ending` | Streaming | Vorbis 55 | |

- Sample Rate 는 Preserve (44.1 kHz). Normalize (Force To Mono 아래) 는 **끈다**. 켜면 맞춰 둔 크기가 풀린다.

## 검사가 보는 것

`check_sounds.py` 첫머리에 있다. 시작 페이드는 5 ms 가 아니라 2 ms 다: 5 ms 로 깎으면 찰싹의 첫머리가 죽는다. 첫 표본이 0 에서 출발하므로 딱 소리는 없다.
