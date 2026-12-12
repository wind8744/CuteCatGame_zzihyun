# CatVillage M10b 그림의 방향

허브 문서는 [`Docs/CatVillage.md`](../../CatVillage.md) 다. `§9 N번` 은 [결정 목록](../decisions.md), 구조 규칙은 [구조 메모](../structure-notes.md) 에 있다.

### 8.15 M10b "그림의 방향"의 가정

화풍 (사용자 결정, 2026-12-11). 시안 일곱 갈래(실사 애니, 둥근 장난감, 납작 셀)를 거쳐 **"단순한 큰 눈"** 으로 정했다: 납작한 색, 명암 없음, 굵은 검은 선, 둥근 몸, 크고 둥근 눈. 90년대 TV 애니의 단순한 그림체를 느낌으로만 따르고, 특정 작품·캐릭터는 프롬프트에도 그림에도 쓰지 않는다. 주인공(플레이어 고양이)의 얼굴은 시안의 2번(흰 털, 분홍 눈테의 큰 검은 눈)이고, 몸은 캐릭터마다 날씬하거나 통통하게 다르게 한다.

만드는 길 (S0 에서 재 보고 정했다). 기준 그림 한 장 → 자세 초안(프롬프트) → 초안의 외곽선 → IP-Adapter(가중치 0.5) + ControlNet union(스크리블, 강도 0.75, 0~60%) 로 자세와 얼굴을 함께 맞춘다 → 표정은 기준 그림의 얼굴만 다시 그린다(마스크 인페인트, denoise 0.85). 프롬프트만으로는 자세마다 얼굴이 흔들렸고, IP-Adapter 만으로는 자세가 기준 그림으로 끌려갔다. 배경은 단색으로 뽑고 가장자리에서 번지는 색 채우기로 오려 낸다 (납작한 그림이라 256 px 에서도 가장자리가 깨끗해 배경 제거 모델을 받지 않았다). 1024² 한 장이 26걸음에 약 2.6분이고, IP-Adapter 와 ControlNet 을 함께 쓰면 한 걸음 약 9초다. 16 GB 에서는 시뮬레이터나 Unity 를 띄운 채 돌리면 스왑으로 한 걸음이 170초까지 늘어나 생성 전에 둘을 끄고 ComfyUI 를 새로 띄운다.

털 색 고르기 (사용자 결정, 2026-12-11). 주인공은 한 가지 털로 정하지 않고 플레이어가 새 게임을 시작할 때 고른다. 후보는 치즈 태비(기본), 턱시도, 회색 태비 셋이다. 흰색은 모찌, 크림은 흰색과 너무 가까워 뺐다. 얼굴과 몸은 같고 털만 다르므로, 털 색마다 같은 자세·표정 그림을 같은 길로 만든다 (털 색을 바꿀 때는 IP-Adapter 가중치를 0.35, 짙은 털은 0.2 로 낮춘다. 높으면 기준 그림의 흰 털로 끌려간다 — S0 실측). 고른 털 색은 게임 저장에 남고, 털 색이 없는 옛 저장은 치즈 태비로 읽는다. 고르는 것은 새 게임에서만이다 (설정 창에서 바꾸기는 하지 않았다 — 원하면 뒤에 더한다). 나누기: 기준 그림 셋은 S1, 자세 그림과 저장·적용은 S3, 고르는 화면은 S5.

받은 것 (전부 로컬 ComfyUI 의 `models/` 아래. 게임에는 생성한 그림만 들어간다).

| 이름 | 크기 | 라이선스 | 출처 |
|---|---|---|---|
| Animagine XL 4.0 opt (`animagine-xl-4.0-opt.safetensors`) | 6.94 GB | CreativeML Open RAIL++-M (생성물의 상업 이용 가능) | Hugging Face `cagliostrolab/animagine-xl-4.0` |
| ControlNet union SDXL promax | 2.51 GB | Apache-2.0 | Hugging Face `xinsir/controlnet-union-sdxl-1.0` |
| IP-Adapter plus SDXL ViT-H (`ip-adapter-plus_sdxl_vit-h.safetensors`) | 0.85 GB | Apache-2.0 | Hugging Face `h94/IP-Adapter` |
| IP-Adapter 이미지 인코더 ViT-H (`models/image_encoder/model.safetensors`) | 2.53 GB | Apache-2.0 | Hugging Face `h94/IP-Adapter` |
| 노드 팩 comfyui_ipadapter_plus 2.0.0 | 0.3 MB | GPL-3.0 (도구로만 쓴다. 게임에 들어가지 않는다) | ComfyUI 레지스트리 (`cubiq/ComfyUI_IPAdapter_plus`) |

자리 그림의 픽셀을 보는 테스트는 셋이다: `ResidentAssetTests` 의 Kkami 노란 픽셀·Mochi 노란 픽셀 없음, `SeasonArtAssetTests` 의 계절별 평균 색과 날씨 아이콘의 색. 나머지 그림 테스트는 파일이 있고 읽히고 불투명한 픽셀이 있는지만 본다. S2 는 화면의 그림을 바꾸지 않아 이 셋을 고치지 않았다.

그리는 토대 (S2, 2026-12-12). 새 그림은 `Assets/_Project/Art/Painted/` 에 두고, 임시 그림(`Art/Sprites`, Point 16 px)과 함께 쓰인다.
- **목록과 빌더.** `Art/Painted/PaintedArt.json` 이 그림마다 파일·종류(Character, TallProp, Tile, Icon)·아틀라스를 적는다. `CatGames/Setup/Build Painted Art` (`PaintedArtBuilder`)가 목록대로 들여오고 아틀라스와 `TILE_` 에셋을 다시 만든다. 두 번 돌려도 같은 에셋이다. 캔버스(256² / 타일 100² / 아이콘 128²)와 발바닥 줄(아래 4 px, `spec.json` 의 `post.margin`)이 어긋난 PNG 는 아무것도 만들기 전에 멈춘다. 시안은 `Painted/Trial/` (S3 이후 지운다).
- **들여오기.** `PaintedArtRules` 한 곳이 정한다: Sprite, PPU 100, Bilinear, 밉맵 없음, Clamp, 알파는 투명도, 원본은 압축 안 함(아틀라스가 한 번만 누른다). 피벗은 캐릭터·키 큰 소품이 발바닥 가운데 (0.5, 4/256), 타일·아이콘은 가운데. 폴더 기준 AssetPostprocessor 는 버렸다: 목록에 없는 파일에도 조용히 걸리고, 규칙이 폴더 이름에 묶인다.
- **아틀라스.** 캐릭터·소품·아이콘은 종류별 Sprite Atlas V2 (`ATL_Characters`, `ATL_Props`, `ATL_Icons`): 최대 2048, 여백 8 (ASTC 6×6 블록이 두 그림에 걸치지 않게), 회전·외곽 맞춤 없음, 알파 늘리기 켬. **타일은 Sprite Atlas 에 넣지 않는다**: 여백이 투명(알파 0)이라 Bilinear 가 칸 가장자리에서 바탕을 섞어 이음매가 생겼다 (실측, `PaintedSeamTests` 가 잡았다). 빌더가 타일마다 가장자리를 4 px 늘린 108² 칸에 붙인 한 장(`ATL_Tiles.png`)을 만들고 100² 씩 잘라 쓴다. 이 뒤로 68·100·117 px/유닛과 어긋난 카메라에서, 에디터 압축과 iOS ASTC 6×6 모두 이음매가 없다.
- **압축 (iOS).** 캐릭터·아이콘은 ASTC 4×4, 키 큰 소품·타일은 6×6. 확대 비교(117 px/유닛)에서 6×6 은 고양이의 수염이 끊기고 귀 선이 계단지며 순무 잎 가장자리에 얼룩이 생겼다. 4×4 는 원본과 구별되지 않았다. 선 픽셀의 평균 오차(0..255) 고양이 4×4 1.6 / 6×6 5.3 (최대 29 / 170), 아이콘 3.3 / 8.3. 나무·집은 6×6 에서도 선이 굵어 눈에 띄지 않았다 (평균 4–6). 256² 한 장이 4×4 128 KB, 6×6 58 KB 다. Android 는 아직 정하지 않았다.
- **앞뒤 정렬.** 2D 렌더러(`Settings/Renderer2D.asset`)의 Transparency Sort Mode 를 Custom Axis (0,1,0) 로 둔다. 같은 정렬 순서 안에서 발바닥의 y 가 작은 것이 앞이다. 그러려면 키 큰 것끼리 정렬 순서를 같게 하고, SpriteRenderer 는 Sort Point 를 Pivot 으로(가운데로 두면 키 큰 나무의 가운데가 높아 바로 위의 고양이가 앞으로 나온다), 키 큰 타일의 타일맵은 Individual 모드로 둔다. 고양이와 타일 모두 발바닥을 칸 가운데에 딛는다. 버린 것: 매 프레임 y 로 sortingOrder 를 쓰는 컴포넌트(갱신 비용, 타일맵과 섞이지 않음), Sorting Group. `PaintedSortTests` 가 실제로 그려 겹친 곳의 색으로 앞뒤를 단언한다. **지금 씬은 바꾸지 않았다**: 임시 그림은 모두 한 칸이라 겹치지 않고, 주민·애완동물·동물(9)과 플레이어(10), 장애물 층(1, Chunk)의 정렬 순서는 그대로다. 키 큰 새 그림을 넣는 단계(S3 고양이, S4 나무·집)가 그 오브젝트들을 한 순서(9)·Pivot 으로, 장애물 층을 Individual 로 바꾼다.
- **기준선** (마을, 1일째 12:00, 1334×750, 임시 그림, 에디터 렌더 통계): 드로우콜 18 (HUD 포함 29), SetPass 20 (24), 삼각형 901 (987). 장면이 쓰는 텍스처는 월드 18장 51 KB, UI 이미지 9장 24 KB, 글꼴 아틀라스 1장 2048 KB (LiberationSans SDF 1024², 영어). 정렬 축을 바꾼 뒤에도 같다. `RenderBaselineTests` 를 `CATVILLAGE_CAPTURE_DIR` 과 함께 돌려 다시 잰다.

고양이 그림과 움직임 (S3, 2026-12-12). 고양이 넷(주인공 털 셋 + 모찌·나비·까미)의 다섯 자세 그림 30장을 `Art/Painted/Cats/<Cat>/` 에 두고 목록(`PaintedArt.json`, Character, `ATL_Characters`)으로 들여온다. 시안 목록에서 `TrialHero` 만 뺐다 (PNG 는 남아 있다. 나머지 시안과 함께 S4 에서 지운다).
- **움직임은 자세 그림 + 코드 트윈.** `com.catgames.cats` 0.3.0 의 `CatAnimator` 가 열 상태(Idle·Walk·Run·Jump·Fall·Land·Happy·Sad·Sleep·Hurt)를 자세 다섯(`CatPoseSet`) 중 하나와 트윈(`CatMotion`: 통통 뛰기·눌림·숨쉬기·기울기·떨림·한 번만 도는 길이)으로 그린다. 트윈 수치는 SO `SO_CatMotion_Standard` 이고 진실은 패키지의 `CatMotionBuilder` 표다. 트윈은 자식(`Sprite`) 트랜스폼에만 쓰고 뿌리(이동·정렬)는 건드리지 않는다. `Update` 할당 0 (테스트). 버린 것: Mecanim AnimatorController (자세가 한 장씩이라 클립·상태 기계가 하는 일이 없고, 게임마다 컨트롤러를 맞춰야 한다).
- **게임 연결.** `CatStateDriver` 가 걷는 중 Walk, 멈추면 Idle, 잠(`DayCycle` 의 잠·외출 흐름) Sleep 을 정한다. 주민은 말을 걸면 Happy 를 한 번 한다. 패키지는 게임을 모른다. 좌우는 지금처럼 `CatMover` 가 자식 렌더러의 flipX 로 한다.
- **정렬.** 고양이·주민·애완동물·목장 동물은 한 정렬 순서 9, Sort Point Pivot. 고양이 뿌리에는 Sorting Group(순서 9)을 둔다: 트윈이 자식을 띄우면 자식의 피벗이 올라가 나무 뒤로 숨기 때문이다. S2 에서 버린 Sorting Group 을 고양이에만 쓴 것이고, 그룹은 뿌리(발바닥)의 y 로 다른 것과 정렬된다 (`PaintedSortTests` 가 뛰어오른 고양이가 위 칸 나무 앞에 남는지 단언). 그룹은 드로우콜을 늘리지 않았다 (실측: 끈 것과 같다).
- **장애물 층은 아직 Chunk 다 (S2 계획에서 바꿈).** Individual 로 두면 마을 드로우콜이 19 → 76 (HUD 포함 30 → 87) 이 됐다 (실측). 임시 타일이 칸마다 따로인 16 px 텍스처라 칸마다 그리기가 끊긴다. 장애물의 정렬 순서는 물(낚시 찌 4 가 그 위에 뜬다)이 같은 층에 있어 1 이므로 고양이(9)와 섞이지 않아 지금 Individual 로 얻는 것도 없다. S4 에서 나무·집을 한 아틀라스로 넣고 키 큰 것을 물과 다른 층(순서 9)으로 나눌 때 Individual 로 바꾸고 다시 잰다.
- **드로우콜** (S2 와 같은 방법): 19 (HUD 포함 30), SetPass 20 (24), 삼각형 920 (1006). 기준선보다 1 많은 것은 캐릭터 아틀라스 한 장이다. 월드 텍스처는 `ATL_Characters` 2048×1024 가 더해져 15장 4136 KB (에디터 DXT5 기준. 털 셋의 그림이 모두 한 아틀라스에 있다 — iOS 메모리는 S6 에서 잰다).
- **털 색 저장.** 게임 저장의 새 섹션 `fur` 버전 1 (`{"_furId":"CheeseTabby"}`). 섹션이 없는 옛 저장과 새 게임은 치즈 태비, 모르는 털 이름은 치즈 태비로 읽고 경고를 남긴다. `PlayerFurController.SetFur` 가 그 자리에서 그림을 바꾸고, Debug 메뉴 `CatGames/Debug/Player Fur/*` 가 플레이 중에 부른다. 고르는 화면은 S5. 버린 것: 기존 `world` 섹션에 털을 더하기 (그 섹션의 버전을 올리고 옛 저장 변환이 늘어난다).
- **자세 모음은 게임이 만든다.** `SO_CatPoseSet_Hero<Fur>`·`SO_CatPoseSet_<Id>` 와 `SO_PlayerFurSettings_Main` 은 CatVillage 의 `PaintedCats` (월드 빌더가 부른다)가 `Data/Cats/` 에 만든다. 그림 파일이 게임 안에 있어서다. 패키지에는 표준 움직임만 있다. `SO_Cat_Hero` 는 만들지 않는다 (성격이 없다, `cat-roster.md`).
- **그림 픽셀 테스트.** 위의 자리 그림 테스트(Kkami 노란 픽셀·Mochi 노란 픽셀 없음)를 지우고, 새 그림이 규격(캔버스·발바닥·불투명)을 지키는지와 로스터 색에서 멀지 않은지(불투명 픽셀 밝기의 중앙값이 털 색 밝기 ±0.3 안, 채도 있는 무늬 색이 색상 ±15° 안에 2 % 이상)만 본다. 다시 그려도 같은 고양이면 통과한다.
- **남은 임시 그림.** 플레이어 자리 그림 `SPR_Cat_Player` 는 게임이 더 쓰지 않는다 (빌더는 아직 만든다). 주민 자리 그림 `SPR_<Id>_Idle` 은 도감의 얼굴로 아직 쓴다. 지우지 않았다.
- **캡처에서 본 것.** 주인공의 그림이 캔버스를 주민보다 작게 채워 마을에서 주인공이 주민보다 작다. 자세 사이에서도 크기가 다르다 (주인공 Sad 가 Stand 보다 크다). 그림을 다시 뽑을 때 맞출 것.
- **테스트 격리 메모.** 배치 테스트가 끝날 때 Unity 테스트 러너가 `~/Library/Application Support/CatGames/Cat Village/TestResults.xml` 을 쓰고, 에디터 통계 파일도 그 아래에 생겨 `run-tests` 의 저장 폴더 검사가 "바뀌었다"고 한다. 게임 저장(`Save/`)은 그대로다 (수정 시각 12-08). `-testResults` 를 주는데도 쓴다.
