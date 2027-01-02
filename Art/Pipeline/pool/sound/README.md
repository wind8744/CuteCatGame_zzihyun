# 고양이 당구의 소리

효과음 73개와 곡 둘을 이 폴더의 코드가 합성한다 (`Docs/CatPool.md` §13, §15). 받은 녹음도, 생성 모델도, 알려진 곡의 가락도 쓰지 않았다. `numpy` 만 쓴다 (스펙트로그램은 Pillow, 들어 볼 m4a 는 macOS 의 afconvert). 거르개, 악기, 악보, 검사 함수는 공통 파이프라인 `Art/Pipeline/sound/` 의 것이다.

```bash
cd Art/Pipeline/pool/sound
python3 make_sounds.py                          # Games/CatPool/Assets/_Project/Audio/{SFX,BGM} 과 sounds.json
python3 make_sounds.py --only Ball_             # 일부만 (sounds.json 은 고치지 않는다)
python3 make_sounds.py --out <폴더>              # 파일과 표를 다른 곳에
python3 check_sounds.py --repeat                # 검사, 다시 만들어 바이트 비교
python3 check_sounds.py --dir <폴더> --sheet <폴더>
python3 make_listen.py --out <폴더>              # 귀로 확인할 릴과 곡 (저장소에 넣지 않는다)
```

같은 바이트가 나오는 것은 numpy 판이 같을 때다 (공통 README 의 판). 판이 다르면 다시 만든 파일을 커밋하지 않는다.

| 파일 | 하는 일 |
|---|---|
| `table_sounds.py` | 당구대: 공, 쿠션, 앞발, 구멍, 툭, 초크. 옆 당구대의 셈, 종, 끌기, 당점 |
| `room_sounds.py` | 방: 벽시계, 칠판, 열쇠, 전등, 단추, 짧은 가락, 비. 모든 효과음의 표 `SFX` |
| `bass.py`, `songs.py` | 콘트라베이스, 밤의 곡과 엔딩 곡 |
| `catalog.py` | 소리마다의 목표 크기, 들여오기 값, 쓰는 때 |
| `sounds.json` | 위의 표에 잰 길이와 크기를 더한 것. 만들어지는 파일이다 |

## 새 소리를 넣는 차례

1. `PoolSoundId` 의 **끝에** 새 이름을 더한다 (cue 에서 밑줄을 뺀 것). 단추의 소리 둘은 거기에 없고 `SoundCueAsset` 이 된다.
2. `catalog.py` 의 `LEVEL`, `CUES` 와 `make_listen.py` 의 `TITLES` 에 줄을 더하고 `make_sounds.py`, `check_sounds.py --repeat` 를 돌린다.
3. 게임의 빌더(`PoolWorldBuilder`)를 돌린다. 표에 없는 소리나 소리가 없는 이름이 있으면 멈춘다.

## 공 부딪는 소리

층 셋(살살, 보통, 세게)이고 층마다 벌이 여럿이다. 어느 층을 얼마나 크게, 얼마나 높게 틀지는 게임의 `HitMix` 가 빠르기로 정하고, 층이 바뀌는 데에서 크기가 튀지 않는다. 한 프레임에 여섯까지만 틀고, 겹친 꼭대기의 합에 한도가 있다: 첫 샷에 공 아홉이 흩어져도 찌그러지지 않는다. 진짜 당구공처럼 짧고 (20 dB 가 20 ms 안에 준다) 6 kHz 위를 눕혀 끝이 둥글다.

## 정적

이 게임에서 가장 중요한 소리는 정적 다음의 툭이다. 그래서 크기의 자가 툭에서 시작한다: 툭 −17, 짧은 가락 −18, 공 −21 아래, 겨누는 동안의 것 −30 아래. 곡은 마지막 공이 멎는 때에 꼭 0 이 되고(`TableMusic`), 벽시계의 똑만 남는다. 밤의 곡은 쉼표가 많아 어디서 끊어도 빈 데가 들리지 않는다.

옆 당구대의 곡은 내 공이 둘째 공에 가장 가까워지는 때에 0 이 된다(`CaromMusic`). 닿아도 안 닿아도 똑같다: 곡은 결과를 먼저 말하지 않고, 종이 말한다. 쿠션을 세는 음은 레, 파, 라로 오르고 종은 그 위의 레다.

## 높이

밤의 곡은 라단조, 엔딩은 같은 가락의 바장조다. 음이 있는 소리(점수를 먹은 두 음, 짧은 가락 셋, 쿠션을 세는 셋과 종)는 두 조에 함께 있는 음만 쓰고 `pitchJitter` 가 0 이다.
