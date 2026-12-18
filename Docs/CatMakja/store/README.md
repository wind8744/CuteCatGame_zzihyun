# 뚫냥막냥을 App Store 에 내는 순서

저장소 주인이 하는 일만 순서대로 적었다. 게임, 문구, 답안, 그림은 준비돼 있다. 개발을 해 본 적이 없어도 따라 할 수 있게 썼다. 애플이 화면의 말을 바꿀 수 있으니 뜻이 같은 칸을 찾는다.

| 문서 | 쓰는 곳 |
|---|---|
| `metadata.ko.md`, `metadata.en.md` | 이름, 부제, 홍보 문구, 설명, 키워드 |
| `answers.md` | 설문의 답과 근거 |
| `privacy-policy.ko.md`, `privacy-policy.en.md` | 개인정보 처리방침 |
| `review-notes.md` | 심사하는 사람에게 남기는 글 |

## 먼저 정하거나 채울 것

- [x] 영어 이름: None Shall Paws (2026-12-17 확정). 바꾸는 법은 맨 아래에 있다
- [ ] 번들 ID. 지금은 `com.catgames.catmakja` 이고 **한 번 올리면 바꿀 수 없다**
- [ ] 스토어에 보일 판매자 이름, 저작권 줄
- [ ] 문의를 받을 주소 (처리방침 두 파일과 심사 연락처)
- [ ] 처리방침을 올릴 주소와 지원 주소 (URL 둘)
- [ ] 연령 등급의 만화 폭력 답 (`answers.md`. 추천은 "잦음")

## 1. Apple Developer Program 가입

1. developer.apple.com 에서 Enroll 을 누른다. 해마다 내는 돈이 있다.
2. 개인(Individual)과 단체(Organization) 가운데 고른다. 개인이면 본인 이름이 판매자로 보인다. 단체는 회사 서류가 더 든다.
3. 승인 메일을 기다린다.

## 2. 빌드를 만들어 올리기

맥에 Unity (버전은 저장소의 `UNITY_VERSION`, iOS 모듈 포함) 와 Xcode 가 있어야 한다.

1. Unity 로 `Games/CatMakja` 를 열고 메뉴 **CatGames > Build iOS (Device)** 를 누른다. `Games/CatMakja/Builds/iOS-Device` 가 생긴다.
2. 그 폴더의 `Unity-iPhone.xcodeproj` 를 연다 (`.xcworkspace` 가 있으면 그것을 연다).
3. 왼쪽 맨 위의 Unity-iPhone 을 누르고 **Signing & Capabilities** 에서 Automatically manage signing 을 켜고 Team 을 고른다. 번들 ID 와 인증서는 Xcode 가 만든다.
4. 위쪽의 기기 고르는 곳을 **Any iOS Device** 로 바꾸고 메뉴 **Product > Archive** 를 누른다.
5. 끝나면 열리는 창에서 **Distribute App > App Store Connect** 를 고르고 Upload 까지 간다. 앱 레코드(3단계)를 먼저 만들어 두면 막히지 않는다.

다시 올릴 때는 `Scripts/Editor/ProjectSetup.cs` 의 `BuildNumber` 를 1 늘리고, Unity 메뉴 **CatGames > Setup > Apply Project Setup** 을 누른 뒤 1번부터 한다. 같은 번호는 올라가지 않는다. 팀 ID 나 인증서를 저장소에 커밋하지 않는다.

## 3. 앱 레코드 만들기

appstoreconnect.apple.com > Apps > **+** > New App.

| 칸 | 넣을 값 |
|---|---|
| Platforms | iOS |
| Name | 기본 언어의 이름 (`metadata` 의 이름 상자) |
| Primary Language | Korean 을 추천한다. English (U.S.) 는 뒤에 더한다 |
| Bundle ID | 2단계에서 만들어진 것 |
| SKU | `catmakja` (밖에 보이지 않는다) |
| User Access | Full Access |

이름이 이미 있다고 나오면 이름을 바꿔야 한다. 우리는 스토어 검색으로만 찾아봤고, 올라오지 않은 채 잡아 둔 이름과 상표는 보지 못했다.

만든 뒤에 채울 곳이다.

1. **App Information**: 부제, 카테고리, 콘텐츠 권리, 연령 등급 (`answers.md`). 오른쪽 위의 언어에서 English 를 더해 영어 이름과 부제도 넣는다.
2. **Pricing and Availability**: 무료. 나라를 고른다. 중국 본토처럼 게임에 따로 번호나 서류를 묻는 곳은 준비가 없으면 뺀다.

## 4. 설문 넣기

`answers.md` 를 위에서부터 따라 넣는다. 앱 개인정보는 마지막에 **Publish** 를 눌러야 저장된다.

## 5. 나라마다 묻는 판매자 정보

- 유럽 연합에 낼 때 거래자(trader)인지 묻는다. 거래자라고 답하면 주소와 전화번호가 스토어에 보인다. 본인의 사정에 맞게 직접 답한다.
- 한국 스토어가 사업자 정보나 이메일을 물으면 App Store Connect 의 안내를 따른다.

## 6. 처리방침과 지원 주소

1. `privacy-policy.ko.md` 와 `privacy-policy.en.md` 의 "[주인이 채움]" 을 채워 누구나 볼 수 있는 곳에 올린다. 이 저장소의 GitHub 페이지면 된다.
2. 그 주소를 App Privacy 의 Privacy Policy URL 에 넣는다. 언어마다 따로 넣을 수 있다.
3. 지원 주소(Support URL)에는 문의할 길이 있는 페이지를 넣는다. 저장소의 이슈 페이지도 된다.

## 7. TestFlight 로 아이폰에서 확인

올린 빌드가 TestFlight 탭에 보이면 내부 테스터에 자신을 넣고 아이폰의 TestFlight 앱으로 받는다. 우리는 실제 아이폰으로 본 적이 없어 이 단계가 꼭 필요하다.

- [ ] 홈 화면에서 이름이 잘리지 않는다. 한국어 "뚫냥막냥", 영어 "None Shall Paws" (잘리면 맨 아래의 짧은 이름)
- [ ] 켤 때 크림색 바탕에 고양이 얼굴이 나오고 타이틀로 이어진다
- [ ] **비행기 모드**에서 처음 켜도 끝까지 된다
- [ ] 설정 앱 > 셀룰러에 이 앱이 데이터를 쓴 기록이 없다
- [ ] 진동이 세기마다 다르고, 설정에서 꺼진다
- [ ] 무음 스위치, 전화가 올 때, 다른 앱에 갔다 올 때
- [ ] 노치와 다이내믹 아일랜드에 시계나 단추가 가리지 않는다
- [ ] 10분 플레이에서 끊김, 발열, 배터리
- [ ] iPad 에서도 같은 것을 본다

## 8. 스크린샷과 제출

버전 페이지(1.0 Prepare for Submission)에서 언어마다 넣는다.

1. 스크린샷: `ko` 폴더는 한국어, `en` 폴더는 영어에. 아래의 크기에 맞는 칸에 파일 이름의 번호 순서로 올린다.
   - iPhone 6.9형: `1320x2868`, iPhone 6.3형: `1206x2622`, iPad 13형: `2064x2752`
2. 홍보 문구, 설명, 키워드, 지원 URL, 저작권, 버전 `1.0.0`.
3. Build 에서 2단계에 올린 빌드를 고른다.
4. App Review Information: 로그인 필요를 끄고, 연락처를 채우고, `review-notes.md` 의 상자를 Notes 에 넣는다.
5. Version Release 는 "Manually release" 를 추천한다. 통과한 뒤 직접 내보낼 수 있다.
6. **Add for Review > Submit**. 질문이 오면 App Store Connect 의 메시지로 답한다.

애플은 2027년 4월부터 iPhone Duo 크기(1398×2034, 2007×2853)의 스크린샷도 요구한다고 적어 두었다. 그 뒤에 내면 크기를 더한다.

## 스크린샷 다시 만들기

그림은 저장소에 없다. 저장소 루트에서 (Unity 에디터를 닫고):

```bash
DIR=저장소 밖의 빈 폴더
CATMAKJA_STORE_DIR=$DIR/raw CATGAME=CatMakja .claude/skills/run-tests/run.sh PlayMode "CatGames.CatMakja.Tests.PlayMode.StoreCaptureTests"
python3 Art/Pipeline/makja/store_shots.py $DIR/raw $DIR/out
```

`$DIR/out/ko`, `$DIR/out/en` 에 크기마다 다섯 장, `$DIR/out/review.png` 에 나란히 붙인 한 장이 생긴다 (파이썬에 Pillow, numpy, scipy 가 있어야 한다). 크기를 더할 때는 `StoreCaptureTests.Sizes` 와 `store_shots.py` 의 `SIZES` 를 함께 고친다.

- 화면은 손이 실제로 둔 경기의 그 순간을 찍은 것이다 (고양이를 옮겨 놓지 않는다). 코드는 그 화면에서 행동이 있는 곳을 잘라 키우고 (1.75 배까지) 위쪽 띠와 액자를 더한다. 자르는 자리는 캡처 테스트가 그림 곁에 남기는 `.json` (그 장면에서 꼭 보여야 하는 고양이, 오이, 글자 딱지의 상자) 을 따른다. 카드와 스티커북은 화면을 통째로 보인다.
- 다섯 장: ① 길목 앞의 깃발 고양이 하나와 막아선 둘 (게임의 전제), ② 오이에 놀란 깃발 고양이와 그 오이, ③ 근성이 터지는 순간, ④ 소품 고르기, ⑤ 스티커북.
- 경기의 값을 바꾸면 그 씨앗의 그 순간이 다른 장면이 될 수 있다. 그러면 테스트가 "새 순간을 고른다" 로 실패한다 (첫 장은 깃발 고양이 앞 4.5 u 안에 막는 둘과 길목이 있는지, 나머지는 그 사건이 났는지를 본다). `StoreCaptureTests` 의 씨앗과 시각을 고친다.

## 영어 이름 바꾸기

1. `Games/CatMakja/Assets/_Project/Scripts/Editor/GameName.cs` 의 `English` 를 고친다. 홈 화면에서만 짧게 쓰려면 `EnglishHome` 만 고친다 (그때는 여기서 끝이고 다시 빌드한다).
2. `python3 Art/Pipeline/makja/art_build.py Logo` 로 로고를 다시 그린다.
3. Unity 메뉴 **CatGames > Makja > Rebuild World** 를 누른다.
4. `python3 Docs/CatMakja/store/check_store.py --fix` 로 문구 안의 이름을 바꾸고 글자 수를 센다.
