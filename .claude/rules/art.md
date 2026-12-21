---
paths:
  - "Art/**"
  - "Games/**/Art/**"
  - "Docs/art-style-guide.md"
  - "Docs/cat-roster.md"
---

# 그림과 소리 (CLAUDE.md §6 의 세부)

- 표준 애니메이션 상태: `Idle Walk Run Jump Fall Land Happy Sad Sleep Hurt`. 더할 수는 있어도 뺄 수는 없다.
- 표준 표정: `Neutral Happy Surprised Sleepy Angry Love`.
- 고양이마다 울음 소리 `Meow`·`Purr`·`Hiss` 를 둔다.
- 스프라이트: 1 유닛 = 100 px, 캐릭터 256×256, 아틀라스 최대 2048.
- 화풍과 근거는 `Docs/art-style-guide.md`, 만드는 길은 `Art/Pipeline/README.md` 다.
- 그림은 이 컴퓨터의 ComfyUI(comfy-mcp)로 만들고 `Art/` 에 원본을, 게임에는 규격대로 다듬은 것을 넣는다. 소리와 그림은 라이선스(CC0 우선)와 출처를 게임 문서에 적는다.
- 고양이의 이름, 성격, 표정을 새로 만들 때는 `Docs/cat-roster.md` 를 먼저 읽고 등록한다.
- 그림을 정할 때는 시안 2–3개를 실제로 만들어 나란히 붙인 한 장으로 보인다 (CLAUDE.md §10 "취향").

## 동물과 펫 (CatVillage M11c)

- 256×256 그림, 자세 셋 (선 그림, `Happy`, `Sad`), 오른쪽을 본다. 고양이와 같은 배율로 놓고 겉선 굵기를 맞춘다. 키는 닭 0.5, 소 0.95, 펫 0.42칸이다.
- 보이는 몸의 가로 가운데가 캔버스의 가운데다 (±1 px). 거기서 뒤집으므로, 발에 맞추면 돌아볼 때 옆으로 튄다.
- 눈과 털의 명암 차이를 크게 둔다. 짙은 털에 검은 눈은 게임 크기에서 표정이 안 보인다.
- 머리가 가운데에서 벗어난 만큼을 종의 `HeadOffset` (칸) 에 적는다. 그림이 바뀌면 이 값도 고친다 (시험이 본다).
- 머리 위 표시의 뜻은 하나씩이다: 하트 = 오늘은 됐다, 빈 밥그릇 = 먹이가 필요하다.
- 작게 놓는 것은 아이콘을 줄이지 않고 그 크기로 그린다: 펫의 새 먹이에는 말풍선용 `SPR_Food_<id>` (긴 변 24–28 px, 겉선 2 px), 땅에 놓는 것에는 `SPR_Produce_<id>`.
