# 냥막자의 소리

게임의 모든 소리를 이 폴더의 코드가 합성한다 (`Docs/CatMakja.md` §13). 받은 녹음도, 흉내 낸 선율도 없다. `numpy` 만 쓴다 (검사 그림만 Pillow).

```bash
cd Art/Pipeline/makja/sound
python3 make_sounds.py                                  # Games/CatMakja/Assets/_Project/Audio/{SFX,BGM} 에 전부 (30초쯤)
python3 make_sounds.py --only Hit_                      # 일부만
python3 check_sounds.py --repeat --sheet <그림 폴더>      # 검사, 다시 합성해 바이트 비교, 스펙트로그램
python3 make_sounds.py --alt --out <폴더>                # 둘째 안 (리코더·멜로디언 학예회). 게임 폴더에는 넣지 않는다
python3 make_demo.py --alt <폴더> --out <폴더>            # 들어 보는 파일 셋
```

| 파일 | 하는 일 |
|---|---|
| `dsp.py` | 거르개, 배음 더하기, 크기 재기(BS.1770 의 귀 무게), 리미터, WAV |
| `instruments.py` | 악기: 나팔·튜바·사각파·글로켄슈필·북, 둘째 안의 리코더·멜로디언 |
| `sfx.py` | 효과음. `@sound(이름, 묶음, 목표 크기, 변형 수)` 하나가 소리 하나 |
| `cats.py` | 고양이 넷의 목소리 (높이, 입 크기, 빠르기 표는 `CATS`) |
| `music.py` | 악보와 편곡 |

난수의 씨앗은 파일 이름이라, 같은 컴퓨터에서 다시 만들면 같은 바이트가 나온다. CPU 나 numpy 판이 다르면 마지막 자리(16비트의 1)가 달라질 수 있다. 소리는 같으니 그때는 커밋하지 않는다.

## 게임에서 쓰는 법

- **크기는 파일에 이미 맞춰 두었다.** 전부 음량 1 로 틀고, 음악 줄만 −4 dB 로 시작한다 (시연 파일이 그 비율이다).
- **변형**(`_01`, `_02` …)은 바로 앞의 것을 빼고 뽑고, 높이를 ±4 % 흔든다.
- **맞음**(`Hit_*`, `Wall_Slam`)은 맞은 틱에 바로 튼다. 꼬리가 히트스톱 길이만큼 늦게 나오도록 파일 안에 들어 있다 (밀치기 0.055초, 모아 치기 0.1초).
- `Charge_Build` 는 0.9초다. 누른 순간부터 틀고, 떼면 20 ms 로 줄여 끊는다. 0.4초에 `Charge_Ready`, 0.9초가 넘으면 `Charge_Hold` 를 고리로 잇는다.
- **고리**: `Charge_Hold`, `Cat_Roll`, `Vacuum_Loop`, `*_Purr`, 그리고 `BGM_Win`·`BGM_Lose` 를 뺀 음악 전부. `Vacuum_Start` 의 끝은 `Vacuum_Loop` 와 같은 높이다.
- `Cat_Roll` 은 구르는 속도로 음량과 높이(0.8–1.2)를 준다.
- **막판 10초**는 둘 중 하나를 쓴다. 추천은 `BGM_Match_Rush` 로 갈아타기다 (168 BPM, 11.4초라 한 바퀴면 끝난다). 겹치는 층을 쓰려면 `BGM_Match_LastLayer` 를 얹는다: 144 BPM 네 마디, 음높이가 없어 경기 음악 둘 다에 맞고, 마디(73,500 표본)의 첫머리에 맞춰 `PlayScheduled` 로 시작한다.
- `Match_Win`·`Match_Lose` 는 턴의 결과, `BGM_Win`·`BGM_Lose` 는 경기의 결과다.
- 까미는 드물게 운다. `Kkami_Meow` 의 쿨다운을 다른 고양이의 두 배로 둔다.

## Unity 들여오기 (추천)

| 묶음 | Load Type | 압축 | 그 밖 |
|---|---|---|---|
| `SFX_*` (아래 둘을 뺀 전부) | Decompress On Load | ADPCM | Force To Mono, Preload |
| `SFX_<고양이>_*`, `SFX_Cat_Fall`, `SFX_Wind_Blow` | Decompress On Load | Vorbis 70 | Force To Mono, Preload. 맑은 음이라 ADPCM 의 지글거림이 들린다 |
| `BGM_*` | Streaming | Vorbis 55 | 스테레오 유지, Preload 끔, Load In Background |
| `BGM_Match_LastLayer`, `BGM_Win`, `BGM_Lose` | Compressed In Memory | Vorbis 55 | 정해진 때에 바로 나와야 한다 |

크기 (ffmpeg 로 어림): WAV 는 저장소에 36 MB (LFS), 앱에는 음악이 Vorbis 로 3.3 MB 안팎, 효과음이 ADPCM 으로 2 MB 안팎. 효과음까지 전부 Vorbis 로 하면 1.3 MB 다.

- Sample Rate 는 Preserve (44.1 kHz). Normalize (Force To Mono 아래) 는 **끈다**. 켜면 맞춰 둔 크기가 풀린다.
- `AudioImporter` 설정은 에디터 스크립트의 `AssetPostprocessor` 나 빌더가 이름 접두어로 건다.

## 검사가 보는 것

`check_sounds.py` 첫머리에 있다. 시작 페이드는 5 ms 가 아니라 2 ms 다: 5 ms 로 깎으면 찰싹의 첫머리가 죽는다. 첫 표본이 0 에서 출발하므로 딱 소리는 없다.
