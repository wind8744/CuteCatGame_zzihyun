# 그림 만드는 길 (Art/Pipeline)

로컬 ComfyUI 로 고양이와 소품 그림을 만들고, 게임에 넣을 256² 스프라이트로 다듬는다. 화풍과 결정 근거는 `Docs/art-style-guide.md`, `Docs/CatVillage.md` §8.15 에 있다. 이 폴더는 그 결정을 **같은 입력이면 같은 결과**로 되풀이하는 스크립트와 설정이다.

## 필요한 것
- ComfyUI 0.48 이상 (기본 `http://127.0.0.1:8188`), 노드 팩 `comfyui_ipadapter_plus`.
- 모델 (`models/` 아래): `checkpoints/animagine-xl-4.0-opt.safetensors`, `controlnet/xinsir-controlnet-union-sdxl-promax.safetensors`, `ipadapter/ip-adapter-plus_sdxl_vit-h.safetensors`, `clip_vision/CLIP-ViT-H-14-laion2B-s32B-b79K.safetensors`. 출처와 라이선스는 CatVillage 문서 §8.15.
- Python 3.10 이상 + `numpy`, `scipy`, `pillow` (Pillow 10.1 이상). 예: ComfyUI 의 venv.
- 환경변수 (모두 선택): `COMFY_URL` (기본 `http://127.0.0.1:8188`), `COMFY_DIR` (ComfyUI 폴더. 주면 모델 파일이 있는지 미리 본다).
- 메모리 16 GB 에서는 Unity 와 iOS 시뮬레이터를 끄고, ComfyUI 를 새로 띄운 뒤 돌린다 (켜 두면 스왑으로 한 걸음이 170초까지 느려진다).

## 파일
| 파일 | 하는 일 |
|---|---|
| `spec.json` | 무엇을 만들지 정하는 유일한 곳 (프롬프트 조각, 시드, 가중치, 자세, 표정, 털 색, 후처리 값) |
| `comfy_graphs.py` | spec → ComfyUI API 그래프 (기준 그림 / 자세 / 표정). 모든 노드에 `_meta.title` |
| `comfy_client.py` | 업로드, 제출, 10초 간격 대기, 결과 받기, 사전 점검 |
| `generate.py` | 위를 묶은 명령줄. 이미 있는 결과는 건너뛴다 (`--force` 로 덮어씀) |
| `postprocess.py` | 배경 오리기 → (소품) 외곽선 → 자르기 → 256² 맞춤 → 결정적 PNG |
| `make_sprites.py` | 고양이 자세 원본 전부 → 스프라이트. 고양이마다 배율 하나 (아래) |
| `contact_sheet.py` | 여러 PNG 를 이름표 붙여 한 장에 모으는 검토용 |
| `make_village.py` | 마을 원본 → 땅 타일·가장자리·밭의 테두리·소품·울타리 PNG, 검수 시트 (아래 "마을") |
| `make_icons.py` | 아이콘 128² PNG 쉰세 장 (아이템 서른일곱, 동전, 톱니, 날씨 셋, 가구 아홉, 집 넓히기, 도감의 가구 보상), 땅에 놓이는 작은 그림 여덟, 말풍선에 담기는 먹이 열둘. 전부 코드로 그린다 (아래 "아이콘") |
| `make_creatures.py` | 목장 동물 둘과 펫 셋의 스프라이트 (선 그림·기쁨·시무룩), 펫의 UI 그림, 머리 위 표시·떠오르는 하트·말풍선 (아래 "동물과 펫") |
| `make_atelier.py` | 공방의 그림 (M11b S9, S16): 설비 셋과 오두막 1·2단계를 코드로 그린다 (표지판과 같은 문법). `--out` 을 꼭 준다. 게임 폴더는 `Painted/Village` (`PaintedArt.json`) |
| `make_crops.py` | 밭의 작물 (M10f): 여섯 × 네 단계 = 스물네 장을 코드로 그린다 (아이콘과 같은 문법과 색, 1 칸 = 100 px). `--out` 을 꼭 준다. 게임 폴더는 `Painted/Village` (`PaintedArt.json`) |
| `make_home.py` | 내 집의 그림 (M10g): 농장의 집, 닫힌 길의 문, 집 안의 시설 넷과 침대, 침대의 덮개, 방의 타일 열일곱 = 스물다섯 장을 코드로 그린다 (오두막과 같은 문법). `--out` 을 꼭 준다. 게임 폴더는 `Painted/Village` (`PaintedArt.json`). 아래 "내 집" |
| `make_furniture.py` | 집에 놓는 가구 (M10h): 여덟 가지와 집들이 깔개 = 타일 아홉 장을 코드로 그린다 (시설과 같은 문법, 1 칸 = 100 px). 같은 걸음을 `make_icons.py` 가 아이콘으로 다시 굽는다. `--out` 을 꼭 준다. 게임 폴더는 `Painted/Village` (`PaintedArt.json`). 아래 "가구" |
| `compose_room.py` | 방의 시안 합성 (M10i): 집 안을 게임과 같은 차례·빛·늘리기로 쌓아 화면 크기마다 실제로 보일 픽셀을 낸다. 다른 겉선·밀도로 굽기, 선과 번짐 재기, 실제 캡처와 견주기. 게임의 그림을 만들지 않고 저장소 안에는 쓰지 않는다. 아래 "방의 시안 합성" |

## 단계와 명령
모든 명령은 이 폴더에서 돌린다. 원본은 `--out` (기본 `Art/Cats`) 아래 `<고양이>/` 에 쌓인다.

```bash
python generate.py ref  Hero                                  # 기준 그림 한 장 → Hero/ref.png
python generate.py pose Hero --fur cheese_tabby --pose walk   # 자세 → Hero/cheese_tabby_walk.png
python generate.py pose Hero --fur all --pose all             # 전부 (오래 걸린다)
python generate.py face Hero --fur white --expr happy         # 표정 → Hero/white_face_happy.png
python generate.py prop tree                                  # 소품 → props/tree.png
python generate.py creature all                               # 동물·펫의 몸 → Art/Creatures/<이름>.png (코드로 그리는 종은 건너뛴다)

python postprocess.py Hero/cheese_tabby_walk.png --out ../../Games/CatVillage/…   # 스프라이트
python postprocess.py props/tree.png --prop tree --out DIR     # 소품 (spec 의 외곽선 설정 사용)
python contact_sheet.py sheet.png Hero/*.png --cols 4          # 검토용 한 장
```

각 단계:
1. **기준 그림 (`ref`)** 프롬프트만으로 1024² 한 장. 이 그림의 얼굴(`ref_crop` 으로 잘라 IP-Adapter 에 넣음)이 그 고양이의 얼굴이 된다.
2. **자세 (`pose`)** 자세 초안(프롬프트만)을 한 장 그려 외곽선을 따거나(`silhouette: draft`), 기준 그림의 외곽선을 쓴다(`reference`). 그 외곽선을 ControlNet 에, 기준 그림의 얼굴·털을 IP-Adapter 에 넣고 다시 그린다.
3. **표정 (`face`)** 기준 그림(또는 `--base` 로 준 그림)의 얼굴 타원만 마스크 인페인트로 다시 그리고 나머지는 원본을 붙인다. 털 색 변형에는 그 털의 자세 그림을 `--base` 로 준다.
4. **후처리 (`postprocess.py`)** 아래.

## 고양이 스프라이트 (`make_sprites.py`)
```bash
python make_sprites.py Hero Mochi Nabi Kkami   # → Shared/com.catgames.cats/Runtime/Art/<이름>/SPR_Cat<이름>[_<털>]_<자세>.png
```
- 고양이 그림은 두 게임이 함께 쓰는 공통 패키지(`com.catgames.cats`)에 있다. 쓴 뒤에는 Unity 에서 `CatGames/Cats/Rebuild Pose Sets` (들여오기와 자세 모음)를 돌리고, 게임마다 아틀라스를 다시 묶는다 (CatVillage 는 `CatGames/Setup/Build Painted Art`). 머리의 자리와 그림이 보는 쪽의 표는 `CatPoseSetBuilder` 에 있다.
- **고양이마다 배율 하나.** 배율 = `post.stand_height`(160 px) ÷ (`cats.<이름>.sprite.scale_fur` 털의 stand 를 오려 자른 키). 그 고양이의 모든 털·자세에 같은 배율을 쓴다 (주인공은 털 셋 공통, 기준은 cheese_tabby stand). 자세마다 맞춤 배율을 쓰면 걷기와 앉기의 크기가 달라진다. 캔버스에 넘치면 줄이고 `**` 경고를 찍는다.
- **자세별 보정 `scale_adjust` (S3c).** 배율 하나만 쓰면 자세마다 그림 속 머리:몸 비율이 달라 머리 크기가 어긋난다 (모찌 기쁨은 머리가 서기의 1.3배, 나비 걷기는 0.75배). 게임에서 같은 고양이로 읽히는 데는 몸 키보다 머리 크기가 더 크게 작용하므로, 한 고양이 안에서 머리 너비(양 볼 끝, 수염 뺌)를 서기의 ±10% 안에 두도록 어긋난 장에만 보정 배율을 곱한다. 값은 256² 스프라이트에서 손으로 잰 머리 너비의 비율에서 왔다. 그림을 다시 뽑으면 다시 잰다.
- `poses.<자세>.flip: true` 는 원본을 좌우로 뒤집는다 (walk 는 오른쪽 보기로 통일. 게임이 flipX 로 뒤집는다).
- `sprite.use_fur_name` 이 true(주인공)면 이름에 털이 들어간다 (`SPR_CatHero_CheeseTabby_Walk`).
- 바닥 그림자와 배경 조각은 부정어(`shadow`, `ground shadow`, `floor` ...)로 막는다. 그래도 남으면 시드만 바꿔 다시 뽑는다.
- 결정적: 같은 원본이면 같은 바이트.

### 같은 고양이로 읽히게 (S3d)
독립 아트 리뷰: 다섯 자세가 같은 고양이로 읽히지 않았다 (턱시도가 자세마다 회색·검정·갈색, 까미 걷기가 서기의 두 배 덩어리, 모찌 걷기·기쁨이 귀 없는 공, 선 굵기·눈 구조가 자세마다 다름). 생성만으로는 맞추지 못하는 것은 코드로 고정하고, 생성은 서기에 묶는다.
- **외곽선을 코드로 (`post.cat_outline`).** 오린 마스크에서 몸 가장자리 안쪽 `inner` + 바깥 `outer` 게임 px 띠를 `outline_color` 로 칠한다 (원본 px = 게임 px ÷ 그 장의 배율이라 자세·배율이 달라도 같은 굵기). 안쪽 띠가 생성된 가는 회갈색 선을 덮는다. 열기 연산으로 `thin` 보다 가는 것(수염)은 몸에서 빼서 원래대로 둔다.
- **눈을 코드로 (`sprite.eye`, 까미·나비·모찌).** 눈 색(색상 범위) 덩어리마다 모멘트로 타원을 맞춰 한 가지 눈 색으로 칠하고 가운데에 검은 눈동자(`pupil` 배)를 그린다. 그라데이션·반짝이는 점이 사라지고 뜬 눈은 모두 "검은 원 + 색 테" 한 구조다. 둥글지 않은 덩어리(`min_fill`)와 감은 눈은 건드리지 않는다. 주인공의 눈(검은 원 + 분홍 테)은 생성 그대로다.
- **주인공 털은 치즈 태비를 다시 칠한다 (`furs.<털>.recolor`).** 턱시도·회색 태비 스프라이트는 치즈 태비 원본에서 주황·붉은 털만 바꿔 칠한다 (채도로 나눈 두 무리 중 많은 쪽 `base`, 적은 쪽 `stripe`). 흰 주둥이·가슴·발, 분홍, 선, 눈은 그대로라 세 털의 얼굴·몸·자세가 같다 ("얼굴과 몸은 같고 털만 다르다", S3 결정). 그 털로 생성한 `tuxedo_*`·`grey_tabby_*` 원본은 스프라이트에 쓰지 않는다 (spec 에 기록만 남긴다).
- **생성은 서기에 묶는다 (`generate.py`).**
  - `cats.<이름>.ip_ref: "stand"` 면 stand 가 아닌 자세의 IP-Adapter 그림이 흰 기준 그림 대신 그 털의 stand 그림(`stand_crop`, 없으면 `ref_crop`)이다. 털 색과 기준 그림이 싸우지 않아 가중치를 0.6 으로 올릴 수 있다 (자세의 `ip_weight`).
  - 자세의 `base: "stand"` 는 생성 없이 stand 그림을 바탕으로 `inpaint` 의 타원(얼굴)만 다시 그린다. 앉은 자세 그대로인 슬픔, 그리고 뛰는 초안이 몸 비율을 망치던 기쁨(까미·나비·모찌)에 쓴다. 뛰기는 `CatMotion` 트윈이 한다.
  - 자세의 `silhouette: "file"` + `silhouette_file` 은 다른 고양이의 잘 된 자세 초안(out 기준 경로)을 ControlNet 외곽선으로 빌린다. 공 모양 초안(모찌 걷기)·두 배 덩어리 초안(까미 걷기)을 버리고 귀와 다리가 있는 초안을 쓴다.
- 버린 시드와 시도는 spec 의 각 자세 `tried` 와 `_note` 에 있다.

## 마을 (M10b S4a)
```bash
python generate.py village all                      # spec 의 village.items 전부 → Art/Village/<이름>.png (있으면 건너뜀)
python generate.py village tree,house --force       # 몇 개만 다시
python make_village.py --sheets <검수 폴더>           # 게임용 PNG → Painted/Village/ (+ Edges/), 검수 시트 4장
```
- **땅 무늬는 생성하지 않는다.** animagine 은 텍스처를 그리지 못했다 (7장 시험: 빈 단색 면, 한 덩어리 그림). `village.tiles.*.scatter` 가 무늬(풀 포기, 점, 자갈, 잔물결)를 감싸는 평면(torus)에 흩뿌려 그린다. 무늬는 칸 가장자리에서 `margin` px 안쪽에만 두어 **변형(_B, _C)끼리 아무렇게나 붙여도 이음매가 없다**. 4배로 그려 줄인다. 색은 `palette` (첫 색이 바탕), 풀은 `seasons` 의 팔레트를 같은 무늬에 칠해 계절 넷이 형태가 같다. `src` 를 주면 생성 원본을 잘라 색을 줄이고 반 칸 밀어 섞는 길(`texture_labels`)도 남아 있다.
- **가장자리 (blob 47).** `village.edges.<땅>` 마다 이웃 8칸 중 같은 땅인 칸의 마스크로 고르는 47장 (`Edges/SPR_Tile_<땅>Edge_<마스크 3자리>.png`). 비트: N 1, NE 2, E 4, SE 8, S 16, SW 32, W 64, NW 128. 대각선 비트는 양옆 직교 이웃이 둘 다 같을 때만 센다 (그 밖에는 0 으로 지운 값이 파일 이름). 열린 변은 `inset` px 들어가고 흔들린다(`wobble`, 칸 끝 `inset+corner_radius` 안은 곧다), 바깥 모서리는 둥글고, 안쪽 모서리는 반지름 `inset` 으로 파낸다. 투명한 테두리로 **아래 층의 풀이 보이므로** 길·물 아래에는 풀 타일이 깔려야 한다 (계절이 바뀌어도 가장자리를 다시 만들 필요가 없다).
- **소품.** `village.props.<이름>.size` 는 게임 px (100 = 한 칸) 의 높이나 너비, `canvas` 기본 256². 발 피벗 (캔버스 아래 4 px 줄의 가운데). 나무 계절은 `seasons.<계절>.leaf` (밝음→어두움) 로 잎 색만 옮기고 겨울은 `snow` 로 윗부분을 덮는다. 닫힌 부스처럼 한 그림의 일부만 바꾸는 것은 `items.<이름>.inpaint` (`base`, `rects`, `denoise`). 소품마다 `outline_px` (게임 px 외곽선, 기본 `village.outline_px`) 와 `margin` (그림 아래 빈 줄, 기본 `post.margin`) 을 바꿀 수 있다: 들꽃은 100² 칸 한 장의 땅 장식이라 가는 선 1.2 와 여백 21 로 칸 가운데에 둔다. 계절의 `hidden` 은 그 계절에 빈 그림을 만든다 (겨울 들꽃).
- **울타리.** 칸 경계에서 픽셀이 정확히 맞아야 해 생성하지 않고 `village.fence` 값으로 그린다. 16장 `SPR_Fence_<연결>` (N E S W 순, 없으면 `Post`). 가로대는 양옆 칸 가운데까지 넓게 그린 뒤 잘라 끝막음 선이 없다. 북쪽 연결은 위 칸 기둥의 발까지 세로 판자를 이 조각이 그린다 (남쪽 조각이 앞이므로).
- **잠긴 밭의 잡초 덮개와 넓히기 표지판 (M11 S8).** 둘 다 `make_village.py` 가 그린다 (생성 모델을 쓰지 않는다).
  - 덮개: `village.tiles.weeds` 는 `season_base: "grass"` 로 그 계절 풀의 팔레트를 바탕에 쓴다 (풀밭과 이음매가 없다). 그 위에 `season_colors.<계절>` 의 일곱 색으로 거친 땅의 무늬를 놓는다: 풀 덤불(`clump`), 납작한 방석 잎(`rosette`), 땅 얼룩(`patch`), 잔가지(`twig`), 돌(`stone`). 변형은 다섯 장(`SPR_Tile_Weeds_<계절>` 과 `_B`–`_E`, 20장)이고 **무늬의 자리를 변형마다 손으로 정한다** (`at`). 큰 덤불은 세 장에만 있고 자리도 다 다르다. 칸마다 같은 자리에 큰 덤불을 두면 줄 맞춰 심은 작물로 보인다 (S3 의 임시 그림과 S8 의 첫 시안이 그랬다). 게임은 칸마다 `(x + 2y) % 5` 로 변형을 골라 여덟 이웃이 모두 다른 그림이다.
  - 표지판: `village.sign` 값으로 기둥 하나에 살짝 기운 나무판, 나뭇결과 못, 오른쪽 위의 초록 더하기 딱지를 그린다 (발 피벗, 글자 없음). `signs` 의 줄마다 판 위의 그림이 다르다: `SPR_ExpansionSign_Farm` 은 새싹, `SPR_ExpansionSign_Ranch` 는 병아리, `SPR_ExpansionSign_Atelier` 는 치즈 조각이다 (M11b S9. 게임에 들이는 것은 S11) (빈 판 `Default` 는 쓰는 곳이 없어 M11 R2 에서 지웠다). 새 넓히기가 생기면 `_sign_icon` 에 그림을 하나 더하고 `signs` 에 줄을 더한다.
  - 풀만 그림 (M11 R1): 덮개마다 바탕(풀 타일)을 뺀 무늬만의 그림을 함께 낸다 (`weeds.lift`, `SPR_Tile_WeedTufts_<계절>` 과 `_B`–`_E`, 20장, 바탕 투명). 걷힐 때 떠오르는 것은 이 그림뿐이고 바탕 든 네모는 제자리에서 사라진다. 같은 무늬 목록을 같은 자리에 다시 그리므로 덮개와 한 픽셀도 어긋나지 않는다.
  - 딱지 (M11 R1): 더하기 딱지는 판과 따로 낸다 (`sign.badge.pieces`, `SPR_ExpansionBadge_On` 초록과 `_Off` 회색, 모양은 같다). 게임이 살 수 있을 때만 초록으로 바꿔 통통 뛰게 한다. `signs` 의 줄에 `"badge": false` 를 주면 판에 딱지를 그리지 않는다 (Farm, Ranch). 빈 판 `Default` 는 딱지를 그린 채로 남아 있다.
  - 버린 길: ComfyUI(animagine-xl-4.0-opt) 로 표지판을 세 장 뽑아 봤다 (시드 4101–4103). 게시판처럼 세로로 길거나 기둥이 없거나 선이 가늘어 마을 소품 옆에서 따로 놀았고, 판 위의 그림을 밭·축사로 바꿔 끼울 수도 없어 쓰지 않았다.
- **밭의 테두리 (M10g).** 열린 밭의 바깥 줄은 풀 쪽 변이 반듯한 네모라 화면에서 가장 큰 갈색 덩어리가 임시 그림처럼 보였다. `village.soil_rim` 이 그 변을 둥글게 덮는 조각을 낸다 (`Edges/SPR_Tile_SoilRim<계절>_<마스크>.png`, 계절 넷 × 여덟 = 32장).
  - 조각은 **풀색의 덮개**다: 길·물의 가장자리 (`edge_alpha`) 를 뒤집은 것이라 흙의 바깥쪽 `inset` px 과 모서리의 `corner_radius` 바깥이 그 계절 풀의 바탕색으로 덮이고 나머지는 투명하다. 흙 타일과 갈린 흙·젖은 흙의 덧그림 위, 잡초 덮개와 작물 아래의 층에 놓으면 갈린·젖은 칸도 같은 둥근 변으로 잘린다 (덧그림을 마스크마다 따로 굽지 않아도 된다).
  - 마스크는 네모의 바깥 줄에 나오는 여덟뿐이다 (변 넷 124·241·199·031, 모서리 넷 028·112·193·007. 비트는 길·물과 같다: 이어진 쪽이 흙). 밭이 네모가 아니게 되면 `masks` 에 더한다.
  - `lip`·`lip_color`·`lip_alpha`: 풀과 흙 사이의 반투명한 어두운 줄 (3 px). 흙이 살짝 파인 밭으로 읽히고 젖은 흙 위에서도 변이 보인다. 0 이면 없다.
  - 풀 타일의 무늬 (풀포기) 는 조각에 없다: 바탕색만이라 `inset` 을 크게 잡으면 풀 없는 띠가 보인다 (지금 7 px).
- 검수 시트: `all.png` (전부), `seams_3x3.png` (타일마다 3×3) + `seams_3x3_mix_*.png` (풀 변형 섞기), `seasons4.png`, `village_composite.png` (지도를 실제 크기로 흉내 낸 합성, 고양이 몇 마리), `village_night_approx.png` (곱하기로 흉내 낸 밤. 실제 조명은 Unity).

## 아이콘 (M10b S5b, M11b S16, M11c S19b, M11c 병합 뒤)
```bash
python make_icons.py --out DIR --ground-out DIR2   # → SPR_Icon_<이름>.png (128²) 쉰세 장, SPR_Produce_<이름>.png 여덟, SPR_Food_<이름>.png 열둘
python make_icons.py                               # 게임 폴더에 바로: Painted/Icons, Painted/Village
```
- **전부 코드로 그린다** (`make_atelier.Painter`: 납작한 색, 도형마다 3.6 px 겉선, 가는 안쪽 선. 피벗은 가운데). 한 판에 화풍이 섞이지 않게 하려는 것이다 (decisions §9 187).
  - `FOODS` 열셋 (M11b S16): 달걀·우유, 가공품 셋, 요리 여덟.
  - `BASICS` 열다섯 (M11c S19b): 씨앗 봉투 넷, 무, 당근, 캣닢, 낚싯대, 동전, 톱니, 피라미, 송어, 버섯, 클로버, 양배추. 앞의 열은 생성 그림 (톱니·무·낚싯대는 옛 코드 그림), 뒤의 다섯은 16 px 임시 그림이었다.
  - `GATHERED` 열하나 (M11c 병합 뒤): 양배추·토마토 씨앗 봉투, 호박, 토마토, 빙어, 잉어, 메기, 민들레, 산딸기, 도토리, 솔방울. 마지막 16 px 임시 그림이었다. 같은 대상의 `BITES` 와 실루엣·색 상수를 함께 쓴다. 남은 16 px 아이콘은 가구 여덟 (철마다의 것. 기본 여덟은 M10h 에서 그렸다) 과 트로피 여덟이다.
- **112² 상자에 맞춘다** (M11b S18, `icon()`): 겉선까지의 범위를 먼저 재서 넘치는 것만 줄이고 가운데에 놓는다. 겉선은 놓은 뒤에 둘러 굵기가 그대로다 (`Painter` 의 `view`). 줄이지 않는 그림은 정수 px 만 옮긴다. 작은 것 (피라미) 은 키우지 않는다.
- **서로 갈리게** (48 px, 회색으로 바꿔도 모양으로):
  - 물고기 다섯: 피라미는 가늘고 비스듬한 은빛에 옆줄 하나 (생선 꼬치의 그 생선), 송어는 통통한 초록 등에 점·분홍 띠·지느러미 둘, 잉어는 높은 주황 몸에 비늘·부채꼬리, 메기는 넓적한 회색 머리에 긴 수염·둥근 꼬리, 빙어는 살짝 휜 아주 옅은 가는 몸에 파란 옆줄.
  - 붉은 둘과 노랑·갈색: 토마토는 둥근 빨강에 별 꼭지, 산딸기는 알 셋에 잎 둘, 호박은 골 진 넓은 주황 덩이, 민들레는 톱니 꽃과 톱니 잎, 도토리는 비늘 모자, 솔방울은 비늘 여섯 줄.
  - 초록 셋: 클로버는 청록 하트 잎 셋, 캣닢은 줄기에 마주난 잎과 연보라 꽃이삭, 양배추는 옅은 둥근 통에 겉잎.
  - 씨앗 봉투 (`seed_packet`): 윗단 띠의 색 (분홍·주황·초록·노랑·연두·빨강) 과 가운데 작물 그림. 새 씨앗은 띠 색과 그림만 주면 된다.
- **요리 속의 같은 재료와 색을 맞춘다**: 당근 `CARROT`·`LEAF` (당근 케이크), 양배추 `LEAF_LIGHT` 에 `LEAF` 잎맥 (달걀 샐러드), 피라미 `FISH` (생선 꼬치). 색 상수를 함께 쓴다.
- **날씨 셋도 HUD 에 늘 떠 있다** (M10g, `WEATHER` → `SPR_Icon_Weather{Clear,Rain,Snow}.png`): 판 위에서 30–40 px 로 보이므로 큰 덩어리 둘로만 가른다. 맑음은 노란 원과 짧은 살 여덟, 비는 잿빛 구름과 기운 물방울 셋, 눈은 옅은 하늘빛 구름 (218, 232, 250) 과 여섯 갈래의 큰 눈송이 둘. 눈송이는 수를 줄여 키웠다 (셋이던 때는 30 px 에서 서로 붙어 뭉개졌다). 눈의 구름은 크림 판보다 푸르고 비의 구름 (176, 192, 214) 보다 밝아, 판 위에서 떠 보이면서 비와도 갈린다. 얼굴은 없다. 이름은 임시 그림 (`PlaceholderSeasons`) 의 것과 같다. 아이템이 아니라 `PaintedIcons` 의 아이템 목록에는 들지 않는다 (동전·톱니와 같다).
- **가구 아홉의 아이콘은 타일과 같은 걸음이다** (M10h, `furniture_icon()` → `SPR_Icon_<가구 id>.png`): `make_furniture.steps_of()` 의 걸음을 112² 상자에 차게 키워 아이콘의 겉선 (3.6 px) 으로 다시 굽는다. 타일을 늘린 것이 아니라 다시 그린 것이라 선이 뭉개지지 않고, 방의 그림과 창의 그림이 어긋날 수 없다. 그림자는 넣지 않는다.
- **집 넓히기** (M10h, `EXTRAS` → `SPR_Icon_HomeExpansion.png`): 노점의 창에서 가구들 사이에 선다. 크림 벽과 둥근 문, 농장의 집과 같은 지붕색 (`village.home.roof`), 오른쪽 아래의 초록 더하기 딱지. 가구와 달리 집 한 채의 실루엣이라 갈린다.
- **동전과 톱니는 HUD 에 늘 떠 있다**: 옛 그림과 같은 크기다 (동전 112², 톱니 106²). 광택은 없앴다 (화풍 가이드).
- **낚싯줄만 겉선이 없다** (`Painter.shape(..., outline=False)`): 그 자체가 선이라 겉선 굵기의 줄 하나로 그린다.
- **땅에 놓이는 달걀·우유와 채집물 여섯** (M11b S18, M11c S22b·병합 뒤, `GROUND` → `Painted/Village/SPR_Produce_<이름>.png`): 같은 아이콘 그림을 작은 캔버스 (보이는 키 달걀 22, 우유 36, 클로버 39, 버섯 38, 민들레 40, 산딸기 34, 도토리 35, 솔방울 38 px. 채집물은 0.42 칸 아래) 에 2 px 겉선으로 다시 그린다. 128² 아이콘을 0.2 배로 줄이면 겉선이 0.7 px 가 되어 끊긴다. 키 큰 소품의 규격 (발 피벗, 맨 아래 4 px) 이고 게임이 1 배로 놓는다. `PaintedArt.json` 에는 TallProp, `ATL_Props` 로 넣는다.
- **말풍선에 담기는 먹이** (M11c S22b, `BITES` → `Painted/Village/SPR_Food_<이름>.png`): 펫이 먹는 열두 가지를 그 크기 (긴 변 24–28 px) 로 따로 그린다. 겉선은 2 px 이고 안쪽 선은 거의 없다: 128² 아이콘을 0.22 칸으로 줄이면 선이 0.7 px 가 되어 무엇인지 읽히지 않았다. 윤곽 하나와 색 두셋으로 구분되게 과장한다 (메기는 넓은 머리와 수염, 빙어는 가는 몸, 송어는 점과 큰 꼬리). 발 피벗이지만 위아래 여백이 같아 (`bite()`) 게임이 그림의 가운데를 말풍선의 가운데에 놓는다.
- 이름은 아이템의 id 다. 게임은 `PaintedIcons` 의 이름 목록에 있는 것만 새 그림으로 바꾼다. 아이콘을 더하면 `PaintedArt.json` (Icon, `ATL_Icons`)과 그 목록에 함께 넣는다.
- 결정적: 같은 코드면 같은 바이트.
- 버린 길 (생성): 첫날 아이콘 열은 `generate.py village icon_*` 로 만든 원본 (`Art/Icons/`, spec 의 `village.items.icon_*`) 을 오려 썼고 톱니·괭이·무·낚싯대는 세 번씩 다른 물건으로 나와 코드로 그렸다. 먹을 것도 셋을 생성해 견줬다 (animagine-xl-4.0-opt, 한 장 2분 반):
  절임 달걀 (시드 6601) 은 달걀이 없는 초록 물병, 치즈 오믈렛 (6611) 은 붉은 소스가 흘러내리는 돔, 숙성 치즈 (6621) 는 껍질 없는 노란 조각이었다.
  선이 가늘고 그림마다 크기가 달라 44 px 에서 뭉개지고, 짝을 지어 갈라야 하는 것을 맞출 수 없다. `make_icons.py` 는 이제 그 원본을 읽지 않는다.

## 내 집 (M10g, `make_home.py`)
```bash
python make_home.py --out DIR                          # spec 의 village.home 이 고른 색으로 스물다섯 장
python make_home.py --out DIR --interior mint --roof coral   # 시안: 다른 색으로 (spec 은 그대로)
python make_home.py --out ../../Games/CatVillage/Assets/_Project/Art/Painted/Village
```
- **전부 코드로 그린다.** 키 큰 그림 여덟은 `make_atelier.Painter` (도형마다 굵은 겉선, 발 피벗, 맨 아래 줄 = 발바닥 줄 4 px), 방의 타일 열일곱은 겉선 없는 납작한 색 (`Tile`: 4 배로 그려 줄인다).
- **농장의 집** `SPR_House_Home` (312 × 288, 마루까지 259 px): 오두막의 벽·지붕·창·꽃 상자·굴뚝을 그대로 쓰고 (`make_atelier._wall`·`_roof`·`_ridge` 가 색을 받는다. 주지 않으면 오두막의 색이라 오두막 PNG 는 바이트가 같다), 가운데에 어두운 따뜻한 색의 열린 문과 문 위의 발바닥 무늬 판을 더했다 (크림색 둥근 네모에 분홍 발바닥. 얼굴은 그리지 않는다: 처음의 흰 고양이 얼굴은 모찌로 읽혔다). 지도의 집 카드도 이 그림을 찍는다 (`PlaceholderMap`). 지붕의 색은 `village.home.roof` (`roofs` 의 이름).
- **닫힌 길** `SPR_Gate_Closed` (100 × 104): 울타리와 같은 색·겉선 (3 px) 의 뾰족 살 넷, 가로대 둘, 기둥 둘, 빗장과 자물쇠.
- **시설 넷** `SPR_HomeStation_{CraftTable,Bookshelf,WorkBoard,Stove}` (캔버스 100 × 80): 북쪽 벽 줄에 서고 보이는 키가 75 px 을 넘지 않는다 (작업대는 49 px. 꺾쇠가 위 HUD 에 닿지 않게 하는 한도이고 `pieces()` 가 넘으면 멈춘다). 작은 화면에서 실루엣으로 갈리게: 낮은 상과 연장, 위에 화분과 책을 얹은 책장, 다리 둘의 쪽지 판, 냄비와 연통이 솟은 화덕.
  - **화덕의 불은 아궁이 문 위쪽의 작은 둥근 창 하나다** (`FIRE_ROWS`, 불꽃의 모양이 없다). 무엇인지는 위쪽의 두 귀 냄비, 김 두 가닥 (겉선 없는 가는 줄), 연통이 말한다. 앞 칸에 선 고양이는 화덕의 발에서 귀 끝이 20 px, 두 귀 사이가 12 px 까지 올라온다: 가운데에 크게 뚫린 불구멍과 솟은 불꽃은 두 귀 사이로 이어져 머리에 불이 붙은 것처럼 보였다. 시설의 앞면 가운데 아래 (발에서 20 px) 에는 고양이의 머리와 이어져 읽힐 것을 두지 않는다.
- **침대** `SPR_HomeBed_Default` (100 × 120): 고양이 귀 머리판, 베개, 발바닥 무늬의 분홍 이불.
- **침대의 덮개** `SPR_HomeBed_Cover` (M10h, 같은 캔버스와 발 자리): 침대에서 자는 고양이 앞에 겹치는 그림이다. 게임은 침대 → 자는 그림 → 덮개의 차례로 그린다.
  - `village.home.sleep` 이 `tucked` (이불 속) 면 볼록한 이불과 발치 판, `on_top` (이불 위) 이면 발치 판만이다. 발치 판은 침대와 같은 도형 (`_footboard`) 이라 겹친 자리의 픽셀이 같다 (`check_sleep` 이 본다).
  - 덮는 이불은 침대의 이불 (62 px) 보다 넓다 (`QUILT_SPAN` 73 px): 주인공의 자는 그림은 보이는 폭이 79 px 이라 침대의 이불로는 양옆으로 몸이 비어져 나온다. 윗변은 몸의 둥근 등을 따라 볼록하다.
  - 자는 그림의 자리는 `SLEEP_TUCKED` (가로 가운데 46, 발 줄 100), `SLEEP_ON_TOP` (46, 108) 이고 게임의 자는 자리가 같은 값을 쓴다. `pieces()` 가 세 털색의 자는 그림 (`Shared/com.catgames.cats/Runtime/Art/Hero/SPR_CatHero_*_Sleep.png`) 으로 본다: 침대의 폭을 넘지 않는다, 덮개를 겹친 뒤에도 머리가 600 px 넘게 남는다 (잰 값 1432), 이불 속이면 이불 아래로 몸이 나오지 않는다.
- **방의 타일** (100², `village.home.interior` 가 고른 `interiors` 의 색):
  - `SPR_Tile_HomeFloor`, `_B`, `_C`: 한 칸에 널 석 줄. 색은 기본 털 (치즈 태비 254, 223, 185) 과 갈리는 짙은 꿀색 (228, 186, 126) 이다: 실내의 빛을 곱한 화면값으로 ΔE (CIE76) 17 (처음의 (240, 206, 152) 는 10 이라 고양이가 바닥에 묻혔다). `pieces()` 가 고른 색의 색차가 `FLOOR_FUR_MIN` 아래면 멈춘다. 걸레받이·허리 몰딩 (`rail`) 과 문턱 (`sill`) 은 마루보다 한 단계 짙다 (같은 밝기면 벽의 끝이 사라진다). 줄 사이의 금은 세 장이 같은 높이 (16.7, 50, 83.3 px) 라 아무렇게나 섞어도 이어지고, 널의 이음과 나뭇결만 다르다.
  - `SPR_Tile_HomeWall`, `_B`: 북쪽 벽면의 아랫장 (벽지의 무늬, 허리 몰딩, 징두리 널, 걸레받이). `SPR_Tile_HomeWallTop`: 그 윗장. 아래 20 px 이 벽면의 끝, 그 위 30 px 이 벽의 윗면 띠, 위 50 px 은 투명하다 (격자 밖의 줄 y 7 에 놓는다).
  - `SPR_Tile_HomeEdge_{W,E,S,SW,SE,NW,NE}`: 옆벽과 앞벽은 벽의 윗면 띠 0.3 칸만 보인다 (얼굴이 있는 벽은 북쪽 하나). 나머지는 투명해 방 밖의 어둠이 보인다. `SPR_Tile_HomeEdge_Door`: 앞벽의 띠가 문설주 둘로 끊기고 발바닥 무늬의 깔개가 방 밖으로 나와 있다.
  - `SPR_Tile_HomeDecor_{Window,Frame,Plant}`: 시설이 없는 벽 칸에 얹는 꾸밈 (투명 바탕, 겉선 없음). 커튼 친 창 (창밖은 그리지 않는다: 실내의 빛에는 낮밤이 없다), 물고기 액자, 벽 선반의 화분.
- **실내의 빛을 곱한 뒤의 색으로 고른다. 곱은 선형에서 한다** (`make_home.screen()`). 집 안은 빛 (1, 0.94, 0.84) 이 곱해지는데, 프로젝트가 Linear 색 공간이라 (`ProjectSettings` 의 `m_ActiveColorSpace: 1`) 곱은 선형 값에서 일어난다: 화면값 = sRGB(선형(색) × 빛). sRGB 값으로 보면 G 에 0.975, B 에 0.93 쯤이 곱해지는 셈이다 (0.94 와 0.84 의 1/2.4 제곱).
  - 값: 흰색 (255, 255, 255) → (255, 248, 236), 벽지 (255, 246, 228) → (255, 239, 211), 마루 (228, 186, 126) → (228, 181, 116), 냄비·액자의 파랑 (142, 196, 232) → (142, 191, 215), 시안의 민트 벽 (212, 238, 224) → (212, 232, 207).
  - 파랑과 민트는 조금 따뜻해질 뿐 제 색으로 남는다 (색상 200°·108° 그대로, 원래 색과의 ΔE 6–7). 실제 캡처의 값과 맞는다.
  - 처음에는 빛을 sRGB 값에 그대로 곱해 (같은 색이 (142, 184, 195), (212, 224, 188). ΔE 13–15 로 두 배) "파랑·민트가 잿빛·올리브로 죽는다" 고 적었다. 그 셈이 틀렸다. 시안을 합성할 때도 선형에서 곱한다.
  - 벽의 윗면 띠가 마루와 다른 밝은 회반죽색인 것은 빛과 무관하다 (마루와 같은 갈색이면 방이 쟁반처럼 보였다). 커튼과 깔개의 분홍·산호는 고른 색이지 빛 때문에 남은 색이 아니다.
- 색을 바꾸려면 `village.home` 의 `interior`·`roof` 이름만 바꾸고 다시 돌린다 (시안의 세 가지가 `interiors`·`roofs` 에 있다).
- 결정적: 같은 코드와 spec 이면 같은 바이트.

## 가구 (M10h, `make_furniture.py`)
```bash
python make_furniture.py --out DIR                                   # spec 의 village.furniture 가 고른 재질과 깔개로 타일 아홉 장
python make_furniture.py --out DIR --material walnut --welcome yarn --rug frame  # 시안: 다른 재질과 깔개로 (spec 은 그대로, 규칙을 보지 않는다)
python make_furniture.py --check                                     # 파일을 쓰지 않고 규칙과 표만
python make_furniture.py --out ../../Games/CatVillage/Assets/_Project/Art/Painted/Village
```
- **한 번 쓴 걸음을 두 곳에서 굽는다.** 가구마다 그리는 걸음 (`steps_of()`) 이 하나이고, 칸의 타일 `SPR_Tile_Furniture<Id>.png` (100², Tile, `ATL_Tiles`) 과 아이콘 `SPR_Icon_<Id>.png` (`make_icons.py`) 이 같은 걸음에서 나온다. 가구를 고치면 둘 다 다시 돌린다.
- **그림은 제 칸을 넘지 않는다** (가구는 타일맵의 가구 층이라 늘 고양이 아래다. 칸을 넘으면 뒤에 선 고양이의 발을 덮는다). `check()` 가 고른 재질과 깔개에서 보고, 어기면 멈춘다:
  - 선 가구의 보이는 그림 (겉선까지) 은 x 14–86, y 4–88 안. 발밑의 옅은 그림자 (마루보다 어두운 갈색, 알파 0.30) 만 y 94 까지 내려간다.
  - 위쪽 두 모서리 (가로 22 px) 는 y 14 위로 올라가지 않는다: 윗칸을 감싼 꺾쇠의 팔이 들어오는 자리다. 깔개 둘은 x 10–90.
  - 큰 색 (면의 10% 이상) 과 마루의 색차가 ΔE 15 이상 (방의 빛을 곱한 화면값, `make_home.screen()`). 깔개는 바탕색과 주인공 세 털의 큰 색의 색차가 15 이상: 고양이가 그 위에 선다.
  - 실루엣이 서로와, 붙박이 시설 넷·침대와 겹치는 몫 (발을 맞춘 IoU) 이 0.85 이하. 수는 M10g 가 받아들인 시설끼리의 값 (책장–화덕 0.88, 책장–일꾼 게시판 0.82) 에서 잡았고, 거친 그물이라 검게 칠한 판으로도 본다.
  - 집들이 깔개의 아이콘이 가방의 물고기 아이콘 다섯과 갈린다 (`check_against_fish()`, M10h 리뷰). 물고기 모양과 하늘색은 고른 것이라 실루엣과 색으로는 벌어지지 않는다 (송어와 IoU 0.66, 피라미와 큰 색의 ΔE 7.5. 피라미와 빙어끼리가 0.69 다). 그래서 속의 표시 둘을 잰다: 물고기의 눈 같은 어두운 점이 없고 (넓이 8 px 이하. 물고기 다섯은 32–45), 가장자리의 고리를 여덟 조각으로 나눠 어느 조각에나 크림색 (단과 땀) 이 12% 이상 (물고기 다섯은 0). 실루엣과 색의 값은 표로만 낸다.
- **여덟과 깔개의 모양** (이름 없이도 읽히게 한 가지씩만 말한다):
  - 의자: 둥근 등받이에 구멍 하나, 하늘색 방석. 탁자: 물결 단의 민트 식탁보를 씌운 둥근 상과 찻잔 (잔은 재질과 무관하게 크림색). 화분: 테라코타 화분의 큰 잎 다섯.
  - 캣닙 쿠션: 네 귀가 당겨진 라벤더 쿠션에 캣닙 잎. 어항: 둥근 유리 그릇과 주황 물고기, 받침 (광택은 그리지 않는다: 화풍 가이드). 호박 등불: 세모 눈과 웃는 입에 불빛, 꼭지와 잎.
  - 소나무: 세 단의 가지와 별, 화분.
  - 깔개 (`village.furniture.rug`): 네모에 가까운 민트 바탕 (80 × 61), 가운데의 마름모, 양 끝의 가는 술. `border` 짙은 민트의 넓은 테두리에 크림 구슬 (고른 것. 고양이가 가운데를 덮어도 아래와 옆의 테두리가 남는다), `frame` 크림 띠 하나, `zigzag` 긴 두 변의 톱니, `band` 처음 것 (77 × 47 의 띠 같은 비례와 양 끝의 둥근 가닥이 사탕 포장으로 읽혔다). 그 앞의 타원은 접시로 읽혀 버렸다.
  - 술은 서로 닿게 촘촘한 가는 가닥이다 (`_fringe()`: 겉선 색의 굵은 선 위에 실을 얹는다). 틈을 둔 가닥 아홉이나 열은 100 px 에서 칩의 다리나 스프링 제본으로 읽혔다.
  - 집들이 깔개 (`village.furniture.welcome`): 하늘색 물고기 모양의 천. `fish_hem` 크림색 단을 두르고 그 위로 하늘색 땀, 눈은 단추, 꼬리는 몸과 같은 천 (고른 것), `fish_stitch` 단 없이 크림 땀, `fish_fringe` 부채꼴 꼬리에 술, `fish` 처음 것 (점 눈과 짙은 꼬리가 가방의 진짜 물고기와 같았다). `yarn` 라벤더 털실 뭉치, `flower` 버터색 꽃도 남아 있다. 노점의 깔개와 실루엣으로 갈린다.
- **재질** (`village.furniture.material`): `paint` 크림 칠 (고른 것) 과 `walnut` 호두색 나무. 의자, 탁자의 다리, 어항의 받침, 소나무의 화분이 따른다. 크림 칠의 큰 면은 (246, 234, 210) 이다: 처음의 (255, 250, 238) 은 가게와 도감 창의 칸 (255, 251, 240) 과 같은 색 (ΔE 0.7) 이라 아이콘의 속이 뚫려 보였고, 방에서는 벽지와 2.4, 흰 털과 6.2 였다. 한 톤 내린 지금은 창의 칸과 9.3, 벽지와 10.3, 흰 털과 13.9 다 (화면값). 깔개의 무늬와 찻잔의 크림 (`colors.cream`) 은 그대로다.
- **도감의 보상** (`TROPHY_ICONS` → `SPR_Icon_TrophyFurniture.png`, `make_icons.py` 가 굽는다): 의자의 걸음에 금색 칠 (255, 208, 88) 과 호두색 두 단 받침대. 타일은 없다 (놓인 그림은 16 px 임시 그림으로 남는다).
- 잰 값 (고른 것. 보이는 폭 × 키 px, 큰 색과 마루의 가장 작은 ΔE): 의자 53 × 72, 26.6 / 탁자 72 × 56, 38.7 / 깔개 80 × 61, 34.5 (바탕과 털 18.2) / 화분 64 × 81, 26.3 / 캣닙 쿠션 61 × 45, 59.0 / 어항 61 × 74, 59.8 / 호박 등불 69 × 63, 21.5 / 소나무 65 × 84, 52.4 / 집들이 깔개 79 × 47, 34.5 (바탕과 털 22.6). 깔개와 책장의 실루엣이 0.84 로 한도 (0.85) 에 가깝다: 둘 다 칸을 채운 네모다. 깔개를 더 넓히거나 키우면 넘는다.
- 결정적: 같은 코드와 spec 이면 같은 바이트.
- **축제 가구와 트로피의 초안** (M10i S1, `DRAFTS`): 조개 풍경 `ShellChime`, 물고기 깃발 `FishFlag`, 꽃 아치 `FlowerArch`, 트로피 `TrophyFish`·`TrophyPets`·`TrophyFurniture` 의 걸음이 있다. `IDS` 에 없어 타일도 아이콘도 굽지 않는다 (`steps_of()` 와 `tile()` 은 이름으로 부를 수 있고, 시안의 합성이 그렇게 쓴다). M10i S2 가 열여섯을 채워 `IDS` 에 넣는다.
  - 위가 넓은 것은 위쪽 모서리의 규칙 때문에 보이는 키가 74 px 까지다 (깃발의 꼭지, 풍경의 걸이, 아치의 어깨). 가운데 28 px 안에 드는 것만 y 4 까지 오른다 (아치의 꼭대기 꽃: 79 px).
  - 트로피의 걸음은 금의자 아이콘과 같은 좌표다 (받침 x 13–87). 타일은 `TROPHY_ZOOM` 0.83 으로 줄여 놓는다 (`tile_view()`. 겉선은 줄지 않는다): 70 × 70–79 px. 틀 셋 (`TROPHY_FRAMES`: `plaque` 금빛 문양과 분류색 명판, `plain` 금빛뿐, `color` 제 색의 문양과 금빛 윗단) 가운데 `TROPHY_FRAME` 이 고른 것이다.
  - 발이 갈리거나 한쪽으로 뻗은 것은 그림자의 자리를 따로 적는다 (`shadows_of()`: 아치는 두 발밑, 풍경과 깃발은 받침 밑).

## 방의 시안 합성 (M10i, `compose_room.py`)
```bash
python compose_room.py --out DIR                            # 지금 그림으로 처음 집을 화면 넷에 (DIR 은 저장소 밖이어야 한다)
python compose_room.py --out DIR --outline 2.5 --density 2  # 집 안의 서 있는 것을 다른 겉선·밀도로 구워서
python compose_room.py --out DIR --screen wide --verify CAPTURE.png   # 실제 캡처 (FurnitureCaptureTests 의 room) 와 같은 자리를 견준다
python compose_room.py --selftest                           # 이 도구가 굽는 그림이 게임 폴더의 PNG 와 같은지
```
- **엔진과 같게 쌓는다.** 늘리기와 줄이기는 쌍선형이고 밉맵이 없다, sRGB 텍스처를 선형에서 섞는다, 투명한 텍셀은 이웃의 색을 갖는다, 집 안의 빛을 선형에서 곱한다, 층의 차례는 `PaintedRegions.DressIndoor` 와 같다. 칸의 화면 px 는 화면의 세로 / 7.5 다. 늘릴 때 LANCZOS 를 쓰면 엔진보다 또렷하게 나와 큰 화면의 흐림을 놓친다 (M10h 의 시안이 그랬다).
- **검증** (M10i S1): M10h 의 실제 캡처 셋 (1334 × 750, 2532 × 1170, 2048 × 1536) 과 HUD 가 덮지 않는 다섯 자리를 견줘 평균 차가 0.4–2.0 (0–255), 가장 다른 채널의 99 % 가 4–24 다. 카메라가 방을 화면의 가운데에 두므로 칸의 원점은 소수 px 이고, `--verify` 가 캡처에서 찾는다.
- **판은 저장소 밖에서 짠다.** 무엇을 어디에 놓고 어떻게 나란히 붙일지는 마일스톤마다 다르다. 이 파일을 import 해서 쓴다: `Stage`·`Room` (쌓기), `bake_many()` (겉선·밀도를 바꿔 나눠 굽기. 걸음은 파이프라인의 것 그대로이고 `"모듈:함수"` 로 제 그림도 굽는다), `line_width()`·`edge_width()`·`on_floor()` (재기).
- 굽기는 도형의 둘레에서만 겉선을 부풀려 빠르다 (값은 같다: `--selftest` 가 열네 장을 게임 폴더의 그림과 견준다). 가구 열다섯, 시설 넷, 침대를 네 값 (두 겉선 × 1배·2배) 으로 굽는 데 8 초쯤이다.

## 동물과 펫 (M11c S20, S21, S22b)
```bash
python generate.py creature all            # 몸 한 장씩 → Art/Creatures/<이름>.png (ComfyUI, 한 장 2분 반)
python make_creatures.py                   # → 게임 폴더: Painted/Creatures (스프라이트·UI 그림), Painted/Village (표시)
python make_creatures.py Cow --out DIR --marks-out DIR2
```
- **몸은 한 장, 나머지는 코드다.** 종마다 몸을 한 장만 만들고 (`creatures.items.<이름>`), 고양이와 한 세트로 보이게 하는 것은 `make_creatures.py` 가 한다:
  - 겉선: 오린 마스크에서 고양이와 같은 값 (`post.cat_outline`, 안 2 + 밖 1.5 px) 으로 새로 그린다. 생성된 가는 선을 덮는다.
  - 눈: 원본의 눈을 둘레의 색으로 메우고 납작한 검은 타원으로 다시 그린다 (반짝임이 없다). 기쁨은 같은 자리에 위로 굽은 굵은 호, 시무룩은 눈꼬리가 처진 반달과 눈꺼풀 선이다. 눈이 작은 종은 눈꺼풀 선이 째려보는 눈으로 읽힌다: 닭은 선을 빼고 (`eye.sad_lid` 0) 눈 위에 떨어진 걱정 눈썹을 긋는다 (`eye.sad_brow` = [눈에서 뜬 거리, 반 길이, 기울기], 눈 반지름의 배수. 바깥쪽 끝이 내려간다). 세 장의 몸과 윤곽은 한 픽셀도 다르지 않다 (게임의 테스트가 본다).
  - 크기: `height` 는 256 캔버스에서 겉선까지의 키다. 게임이 고양이와 같은 배율 (0.4375) 로 놓으므로 겉선 굵기와 텍셀 밀도가 고양이와 같다. 닭 114 (0.5 칸), 소 217 (0.95 칸), 펫 96 (0.42 칸. decisions §9 181).
  - 보는 쪽: 다듬은 그림은 모두 오른쪽을 본다 (`faces` 가 `left` 인 원본은 뒤집는다). 게임의 자세 모음도 전부 오른쪽이다.
- **소는 몸도 코드로 그린다** (`"procedural": "cow"` → `draw_cow`): 흰 몸에 검은 무늬, 넓은 분홍 주둥이, 뿔 둘, 목의 방울. 1024² 로 그려 같은 겉선·눈의 길을 탄다. 생성은 네 번 다 얼굴이 쓸 만하지 않았다 (`tried`: 돼지코, 입마개, 검은 무늬에 묻힌 눈, 돌아간 얼굴).
- **펫의 UI 그림** (`"portrait": true` → `SPR_Pet<이름>_Portrait.png`): 선 그림을 아이콘의 규격 (128², 가운데 112² 안, 가운데 피벗) 으로 맞춘 것이다. 월드의 그림은 256² 캔버스에 작게 놓여 있어 도감의 칸에 넣으면 점이 된다.
- **놓는 자리**: 스프라이트는 보이는 몸의 가로 가운데가 캔버스의 가운데다 (`sprite()` 가 `pivot` 을 `center` 로 바꿔 부른다. S22b: 발의 중심에 맞췄던 닭은 돌아볼 때 0.1 칸 옆으로 튀었다). 게임은 캔버스의 가운데에서 뒤집는다. 머리는 가운데에서 벗어날 수 있다 (닭 0.11, 소 0.14, 다람쥐 0.1 칸). 그림이 바뀌어 머리가 옮겨지면 `PlaceholderRanch`·`PlaceholderPets` 의 `HeadOffset` 을 고친다 (눈 둘레의 가운데와 견주는 시험이 있다).
- **머리 위 표시** (`MARKS` → `Painted/Village/SPR_Mark_{Heart,HeartPop,Sulk,Bubble}.png`): 아이콘과 같은 `Painter` 로 그리고 땅에 놓이는 달걀·우유와 같은 규격이다 (발 피벗, 2 px 겉선, 게임이 1 배로 놓는다). 작은 하트 (22×21 px. 오늘 돌본 동물, 오늘 먹은 펫), 떠오르는 하트 (30×27 px), 파란 빈 밥그릇 (24×19 px. 삐친 펫. 동작 버튼의 딱지 `SPR_Action_Bowl` 과 같은 그릇이다), 말풍선 (크림색 둥근 네모에 아래로 꼬리. 꼬리 끝이 축이고 속은 비어 있다. 몸통의 가운데가 꼬리 끝에서 28 px 위이고 게임이 거기에 `SPR_Food_*` 를 얹는다).
- 눈의 자리는 `eyes` 에 적어 둔다 (`[cx, cy, rx, ry]`, 원본 1024²). 비우면 어둡고 둥근 덩어리를 찾는데 소의 콧구멍, 참새의 턱받이, 수달의 코가 함께 걸린다. `eye.grow` 는 눈을 키우는 배수다 (닭 1.5: 0.5 칸에서 점으로 보이지 않게).
- `post` 는 종마다 덮어쓰는 오리기 값이다 (닭·다람쥐 `enclosed_min_area` 200: 다리 사이, 턱 밑에 갇힌 작은 배경 조각).
- 오린 뒤의 손질 (S21 다람쥐, S22b 수달. 좌표는 원본 1024²):
  - `drop_shadows` `[[x0, y0, x1, y1, keep]]`: 네모 안에서 몸의 채움 (불투명하고 밝은 곳을 한 번 열어 가는 선을 뺀 것) 에서 keep px 보다 먼 픽셀을 지운다. 발밑에 함께 그려진 바닥 그림자가 겉선에 붙어 남는 것을 뗀다.
  - `fur` `[[r, g, b], [r, g, b]]`: 몸의 납작한 털 색을 앞의 것에서 뒤의 것으로 옮긴다 (S22b 수달: 어두운 밤색이 겉선과 붙어 얼굴이 뭉개졌다). 둘레의 번진 픽셀도 같은 만큼 옮긴다.
  - `ears`·`nose`: 없거나 작게 나온 귀를 겉선 있는 둥근 덩어리로 더하고 (`ear_line` 은 안쪽 선의 굵기), 코를 그 자리의 타원으로 다시 그린다 (수달).
  - `fill_gaps` `[[x0, y0, x1, y1, [r, g, b]]]`: 네모 안의 투명한 픽셀을 그 색으로 메운다. 갇힌 배경을 뺀 자리가 구멍으로 남을 때 둘레의 털 색으로 막는다.
- `PaintedArt.json`: 스프라이트는 Character·`ATL_Creatures` (`ATL_Characters` 는 패키지의 고양이만 묶는다), UI 그림은 Icon·`ATL_Icons`, 표시는 TallProp·`ATL_Props`.
- 결정적: 같은 원본과 spec 이면 같은 바이트다.
- 쓴 것: animagine-xl-4.0-opt, `common` 의 걸음·cfg (26, 5, euler_ancestral), 1024², IP-Adapter·ControlNet 없음. 시드는 닭 6102, 참새 6301 (M11b S9 의 시안과 같은 그림), 수달 6501 (첫 장), 다람쥐 6404.
- **다람쥐는 S21 에서 다시 뽑았다.** 6401 은 정면이라 꼬리가 몸의 양쪽으로 둘처럼 보이고 0.42 칸에서 갈색 덩어리였다. 문구를 옆모습·큰 머리·등 뒤로 말린 줄무늬 꼬리 하나로 바꿔 세 장을 견줬다: 6403 은 귀가 토끼, 6402 는 꼬리가 조개껍데기 같고 귀가 쥐, 6404 를 골랐다 (왼쪽을 봐서 뒤집는다, `faces: left`). 키의 반이 머리라 게임 크기에서 눈과 귀가 읽힌다.

## spec.json 의 뜻
- `common.style / quality / negative` 프롬프트 공통 조각. 최종 프롬프트는 `태그, style, quality`.
- `common.steps / cfg / sampler / scheduler` 26걸음, cfg 5, euler_ancestral, normal. `size` 1024.
- `common.ip_adapter.weight` 기준 그림 얼굴을 얼마나 따를지 (기본 0.5). 털 색 변형은 `furs.<털>.ip_weight` 로 낮춘다 (0.35, 짙은 털 0.2: 높으면 기준 그림의 흰 털로 끌려간다). `embeds_scaling: V only`.
- `common.controlnet` union 의 `scribble` 형, `strength` 0.75, 시작 0 ~ 끝 0.6 (진행의 앞 60% 만 자세를 잡는다).
- `common.silhouette` `color_distance` 는 "배경색"으로 보는 색 거리(RGB 차이 합), `erode_iterations` 는 외곽선 두께(깎는 횟수).
- `common.face_inpaint` `denoise` 0.85, 얼굴 타원 `mask_ellipse` (x0,y0,x1,y1) 와 번짐 `mask_blur`.
- `cats.<이름>` `reference`(태그, 시드), `ref_crop`(IP-Adapter 에 넣을 얼굴 영역), `pose_template`/`face_template`(`{coat}`, `{pose}`, `{face}` 자리), `furs`, `poses`, `expressions`. `status: placeholder` 는 값을 채워야 하는 자리표시자.
- `cats.<이름>.poses.<자세>.silhouette` `draft`(초안 외곽선, `draft_seed`) 또는 `reference`. 시드가 같으면 같은 그림이 나온다.
- 자세별 덮어쓰기 (S3c, 모두 선택. 주인공은 `fur_overrides.<털>` 에서 `seed`·`scale_adjust`·`flip` 만):
  - `drop_tags` `pose_template` 에서 뺄 조각 (잠 자세에서 `big round eyes` 같은 눈 태그. 남기면 감은 눈과 싸운다).
  - `negative_extra` 그 자세에만 더하는 부정어 (잠: `open eyes, pupils ...`, 주인공 기쁨: `closed eyes, ^_^ ...`).
  - `ip_end_at` IP-Adapter 를 진행의 앞부분에만 건다. 기준 그림의 뜬 눈이 잠 자세의 감은 눈을 덮어쓰던 것을 막는다 (잠 0.5).
  - `draft_tags` 초안에만 쓰는 자세 태그 (없으면 `tags`).
  - `silhouette_min_component_ratio` 초안 외곽선에서 가장 큰 덩어리의 이 비율보다 작은 조각(뛰는 초안의 바닥 그림자)을 뺀다.
  - `inpaint` 자세 그림을 만든 뒤 일부만 다시 그린다: `ellipses`(1024 기준 타원 목록), `tags`(`face_template` 의 `{face}`), `seed`, 선택 `denoise`·`negative_extra`. 이때 자세 그림은 `<털>_<자세>_base.png` 이고 결과가 `<털>_<자세>.png` 다.
  - `scale_adjust` 스프라이트 배율 보정 (아래 "고양이 스프라이트").
- `props.items.<이름>` 소품. `outline` 이 true 면 검은 외곽선을 `outline_width`(1024 기준 px) 로 두른다. `keep_enclosed` 는 아래 틈 지우기를 끈다.
- `village.home` 내 집의 색 (위 "내 집"): `interior`·`roof` 가 고른 이름, `interiors.<이름>` 은 방의 색 열일곱 (마루, 벽지, 징두리, 몰딩, 벽의 윗면, 깔개, 커튼), `roofs.<이름>` 은 지붕과 기와 줄의 색. `village.soil_rim` 은 밭의 테두리 (위 "마을").
- `creatures` 목장 동물과 펫 (위 "동물과 펫"). `items.<이름>`: `seed`·`tags`·`negative_extra` (생성), `sprite` (파일 이름의 앞), `height`, `faces`, `eyes`, `eye`, `post`, `portrait`, `procedural`, `tried` (버린 시도의 기록).
- `post` 후처리 값: 아래.

## 후처리
- **오리기** 가장자리 색의 중앙값을 배경으로 보고, 색 거리 `color_distance` 안쪽 영역 중 가장자리와 이어진 것을 지운다. 가장자리와 안 이어져도 넓이가 `enclosed_min_area`(2500 px, 1024² 기준) 이상이면 지운다. 꼬리와 몸 사이에 갇힌 배경이 남던 결함을 고친 것이다. 눈의 흰 점 같은 작은 영역은 남는다. 배경과 비슷한 큰 칠이 있는 소품(흰 벽의 집)은 `keep_enclosed` 로 옛 방식(구멍 메우기)을 쓴다.
- `edge_shrink` 가장자리 번진 색을 걷어내려 마스크를 깎는 px. `alpha_blur` 알파 가장자리 가우시안.
- **외곽선(소품)** 마스크를 원형으로 부풀려 `outline_color` 로 칠한다.
- **자르기와 맞춤** 투명 여백을 자르고, `canvas`(256) 에서 `margin`(4) 을 뺀 상자에 비율을 지켜 맞춘다 (`--scale` 로 배율 지정 가능, 넘치면 줄임). Lanczos, 알파를 미리 곱해 색 번짐이 없다.
- **피벗** `feet`: 아래 `feet_rows`(8%) 줄의 중심을 캔버스 가로 가운데로, 바닥은 캔버스 아래 `margin` 에. `center`: 상자 가운데.
- **결정적 PNG** 시각·텍스트 청크 없이 고정 압축으로 쓴다. 같은 입력을 두 번 돌리면 `cmp` 가 같다.

## 16 GB 에서 띄우는 법 (실측, M10b S3a)
- 기본 설정(fp16 unet)으로 IP-Adapter + ControlNet 을 돌리면 ComfyUI 가 약 15 GB 를 잡아 스왑 지옥에 빠진다 (한 걸음 100초 이상, 점점 느려짐). `--cache-none` 과 `--disable-mmap` 은 소용이 없었다.
- **`--fp8_e4m3fn-unet --fp8_e4m3fn-text-enc`** 로 띄우면 한 걸음 5–8초다. 자세 그림 30장 중 Hero 의 stand 셋(S0, fp16)을 뺀 나머지는 이 설정으로 만들었다.
```bash
cd <ComfyUI> && python main.py --listen 127.0.0.1 --port 8188 --fp8_e4m3fn-unet --fp8_e4m3fn-text-enc
```
- 다시 뽑기: `poses.<자세>.seed`(와 `draft_seed`)를 바꾸고 결과 PNG 를 지운 뒤 `generate.py` 를 다시 돈다. 주인공은 털마다 `poses.<자세>.fur_overrides.<털>.seed` 로 그 털만 바꾼다 (자세 초안은 털끼리 공유). 초안 파일 이름에 시드가 들어가 있어 시드를 바꾸면 초안도 새로 그린다.
- 후처리 값 `enclosed_color_distance`(흰 털 안쪽이 구멍으로 지워지는 것을 막음)와 `sprite_min_component_ratio`(바닥 그림자·떠다니는 조각을 지움, 스프라이트에만 쓴다)가 추가됐다.

## 시간 (M1 계열 16 GB 실측)
- 1024² 26걸음, 프롬프트만: 약 2.6분.
- IP-Adapter + ControlNet 함께: 한 걸음 약 9초, 한 장 약 4분.
- 자세 그림은 초안(2.6분)이 먼저 필요해 한 장당 약 7분. 기준 그림 → 자세 4장 + 표정 4장이면 약 40분.
- 시뮬레이터나 Unity 를 켠 채 돌리면 한 걸음이 170초까지 늘어난다. 끄고 ComfyUI 를 새로 띄운다.
- 후처리 한 장은 1초 안팎.

## 알려진 한계
- 표정 `angry`, `love` 는 아직 spec 에 없다 (S0 에서 4개만 만들어 봤다).
- 같은 그래프라도 ComfyUI/PyTorch 버전이나 기기가 바뀌면 그림이 미세하게 달라질 수 있다. 결정적인 것은 후처리까지다.
