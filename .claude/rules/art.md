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
