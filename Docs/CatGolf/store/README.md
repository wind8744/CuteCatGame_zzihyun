# 이 게임을 App Store 에 내는 순서

저장소 주인이 하는 일만 순서대로 적었다. 게임, 문구, 답안, 그림을 만드는 코드는 준비돼 있다. 개발을 해 본 적이 없어도 따라 할 수 있게 썼다. 애플이 화면의 말을 바꿀 수 있으니 뜻이 같은 칸을 찾는다. `<...>` 는 주인이 채우는 자리다. 공개 저장소이므로 채운 값(이름, 이메일, 전화, 팀 ID)은 커밋하지 않는다.

| 문서 | 쓰는 곳 |
|---|---|
| `metadata.ko.md`, `metadata.en.md` | 이름, 부제, 홍보 문구, 설명, 키워드 |
| `answers.md` | 설문의 답과 근거 |
| `privacy-policy.ko.md`, `privacy-policy.en.md` | 개인정보 처리방침 |
| `review-notes.md` | 심사하는 사람에게 남기는 글 |
| `check_store.py` | 글자 수, 이름, 문구 속 숫자를 보는 스크립트 |

## 먼저 정하거나 채울 것

- [ ] 이름. 지금은 추천 이름으로 채워 두었다 (`GameName.cs`). 바꾸는 법은 맨 아래에 있다
- [ ] 로고와 앱 아이콘. 지금은 로고 B 안과 아이콘 B 안이다
- [ ] 번들 ID. 지금은 `com.catgames.catgolf` 이고 **빌드를 한 번 올리면 바꿀 수 없다**
- [ ] 스토어에 보일 판매자 이름 `<판매자 이름>`, 저작권 줄 `<해와 판매자 이름>`
- [ ] 문의를 받을 주소 `<문의 주소>` (처리방침 두 파일과 심사 연락처)
- [ ] 처리방침을 올릴 주소 `<처리방침 주소>` 와 지원 주소 `<지원 주소>`
- [ ] Unity Personal 을 써도 되는지. 최근 12개월의 매출과 투자가 20만 달러보다 적어야 한다

## 1. Apple Developer Program 가입

1. developer.apple.com 에서 Enroll 을 누른다. 해마다 내는 돈이 있다.
2. 개인(Individual)과 단체(Organization) 가운데 고른다. 개인이면 본인 이름이 판매자로 보인다. 단체는 회사 서류가 더 든다.
3. 승인 메일을 기다린다.

## 2. 빌드를 만들어 올리기

맥에 Unity (버전은 저장소의 `UNITY_VERSION`, iOS 모듈 포함) 와 Xcode 26 이상이 있어야 한다. 디스크 여유는 10 GB 이상을 권한다.

1. Unity 로 `Games/CatGolf` 를 열고 메뉴 **CatGames > Build iOS (Device)** 를 누른다. `Games/CatGolf/Builds/iOS-Device` 가 생긴다.
2. 그 폴더의 `Unity-iPhone.xcodeproj` 를 연다 (`.xcworkspace` 가 있으면 그것을 연다).
3. 왼쪽 맨 위의 Unity-iPhone 을 누르고 **Signing & Capabilities** 에서 Automatically manage signing 을 켜고 Team `<내 팀>` 을 고른다. 번들 ID 와 인증서는 Xcode 가 만든다.
4. 위쪽의 기기 고르는 곳을 **Any iOS Device** 로 바꾸고 메뉴 **Product > Archive** 를 누른다.
5. 끝나면 열리는 창에서 **Distribute App > App Store Connect** 를 고르고 Upload 까지 간다. 앱 레코드(3단계)를 먼저 만들어 두면 막히지 않는다.

다시 올릴 때는 `Games/CatGolf/Assets/_Project/Scripts/Editor/ProjectSetup.cs` 의 `BuildNumber` 를 1 늘리고, Unity 메뉴 **CatGames > Setup > Apply Project Setup** 을 누른 뒤 1번부터 한다. 같은 번호는 올라가지 않는다. 팀 ID 나 인증서를 저장소에 커밋하지 않는다.

### iOS 빌드 때 볼 것

설정과 코드는 있지만 빌드 결과물로만 확인되는 것이다. 아직 하나도 빌드로 보지 않았다.

- [ ] 서명 없이 Xcode 가 끝까지 컴파일한다
- [ ] `Info.plist`: 버전 `1.0.0`, 빌드 번호 `1`, 최소 iOS `15.0`, 세로만, `ITSAppUsesNonExemptEncryption` = NO, 언어 `ko` 와 `en`
- [ ] 앱 안(`.app` 의 맨 위)에 `PrivacyInfo.xcprivacy` 가 들어 있다 (추적 없음, 수집 없음, 이유 넷)
- [ ] `ko.lproj`, `en.lproj` 의 `InfoPlist.strings` 에 언어마다의 이름이 있고, 폰의 언어를 바꾸면 홈 화면의 이름이 바뀐다
- [ ] 아이콘: Xcode 의 AppIcon 칸이 모두 찼고 1024 칸에 알파가 없다. 홈 화면의 어두운 모드와 색 입힌 모드에서도 알아볼 수 있다 (따로 만든 그림은 없고 iOS 가 바꿔 그린다)
- [ ] 실행 화면: 초록 바탕에 방울을 짚은 고양이가 글자 없이 나오고, Unity 로고 없이, 색이 튀지 않고 타이틀로 이어진다. iPhone 과 iPad 둘 다
- [ ] 앱의 크기, 첫 실행까지의 시간
- [ ] iPad 에서 화면이 가득 차고 세로로만 선다
- [ ] 화면의 맨 아래와 양옆에서 당기기 시작해도 홈으로 나가거나 시스템의 손짓에 걸리지 않는다. 아래쪽 시스템 손짓은 한 번 미루게 해 두었다 (`deferSystemGesturesMode`): 처음 쓸면 막대만 진해지고, 한 번 더 쓸어야 홈으로 나간다. 빌드한 앱에서 정말 그런지 본다

## 3. 앱 레코드 만들기

appstoreconnect.apple.com > Apps > **+** > New App.

| 칸 | 넣을 값 |
|---|---|
| Platforms | iOS |
| Name | 기본 언어의 이름 (`metadata` 의 이름 상자) |
| Primary Language | Korean 을 추천한다. English (U.S.) 는 뒤에 더한다 |
| Bundle ID | 2단계에서 만들어진 것 (`com.catgames.catgolf`) |
| SKU | `catgolf` (밖에 보이지 않는다. 만든 뒤에는 바꿀 수 없다) |
| User Access | Full Access |

이름이 이미 있다고 나오면 이름을 바꿔야 한다. 우리는 짧은 웹 검색만 했고, 올라오지 않은 채 잡아 둔 이름과 상표는 보지 못했다. 상표는 주인이 따로 본다.

만든 뒤에 채울 곳이다.

1. **App Information**: 부제, 카테고리, 콘텐츠 권리, 연령 등급 (`answers.md`). 오른쪽 위의 언어에서 English 를 더해 영어 이름과 부제도 넣는다.
2. **Pricing and Availability**: 무료. 나라를 고른다. 중국 본토처럼 게임에 따로 번호나 서류를 묻는 곳은 준비가 없으면 뺀다.

## 4. 설문 넣기

`answers.md` 를 위에서부터 따라 넣는다. 앱 개인정보에서 "아니요" 를 고르고 저장한 뒤 **Publish** 단추가 보이면 그것도 누른다 ("아니요" 일 때도 눌러야 하는지는 애플의 문서에 적혀 있지 않다).

## 5. 나라마다 묻는 판매자 정보

- 거래자(trader)인지는 유럽 연합에 내지 않아도 밝혀야 한다. 거래자라고 답하면 주소, 전화번호, 이메일이 유럽 연합의 스토어에 보인다. 본인의 사정에 맞게 직접 답한다.
- 한국 스토어가 사업자 정보나 이메일을 물으면 App Store Connect 의 안내를 따른다.

## 6. 처리방침과 지원 주소

1. `privacy-policy.ko.md` 와 `privacy-policy.en.md` 의 `<날짜>` 와 `<문의 주소>` 를 채워 누구나 볼 수 있는 곳에 올린다. GitHub 페이지면 된다.
2. 그 주소를 App Privacy 의 Privacy Policy URL 에 넣는다. 언어마다 따로 넣을 수 있다.
3. 지원 주소(Support URL)에는 문의할 길이 있는 페이지를 넣는다. 저장소의 이슈 페이지도 된다.

애플의 심사 지침 5.1.1(i) 는 처리방침의 링크를 **앱 안에서도** 쉽게 닿는 곳에 두라고 한다. 지금 앱에는 그 링크가 없다. 이 문서의 주소가 정해져야 넣을 수 있어, 1번을 마치면 주소를 알려 주고 설정이나 규칙서에 넣는 것을 추천한다.

## 7. TestFlight 로 아이폰에서 확인

올린 빌드가 TestFlight 탭에 보이면 내부 테스터에 자신을 넣고 아이폰의 TestFlight 앱으로 받는다. 우리는 실제 아이폰으로 본 적이 없어 이 단계가 꼭 필요하다.

- [ ] 홈 화면에서 두 언어의 이름이 잘리지 않는다 (잘리면 맨 아래의 짧은 이름)
- [ ] **당기는 거리**가 손에 맞는다. 한 손으로 쥐고 엄지로 끝까지 당길 수 있다
- [ ] **덮칠 때의 진동과 느린 화면**이 매끄럽다. 진동은 설정에서 꺼진다
- [ ] **가장 작은 기기**에서도 공과 분홍 고리가 읽힌다
- [ ] **밤 코스**(19–30번 홀)가 밝은 곳에서도 보인다
- [ ] **무음 스위치**를 켜면 소리가 나지 않는다. 전화가 올 때, 다른 앱에 갔다 올 때도 본다
- [ ] **비행기 모드**에서 처음 켜도 끝까지 된다
- [ ] 설정 앱 > 셀룰러에 이 앱이 데이터를 쓴 기록이 없다
- [ ] 노치와 다이내믹 아일랜드에 이름표나 단추가 가리지 않는다
- [ ] 10분 플레이에서 끊김, 발열, 배터리
- [ ] iPad 에서도 같은 것을 본다

## 8. 스크린샷과 제출

버전 페이지(1.0 Prepare for Submission)에서 언어마다 넣는다.

1. 스크린샷: `ko` 폴더는 한국어, `en` 폴더는 영어에. 아래의 크기에 맞는 칸에 파일 이름의 번호 순서로 올린다.
   - iPhone 6.9형: `1320x2868`, iPhone 6.3형: `1206x2622`, iPad 13형: `2064x2752`
2. 홍보 문구, 설명, 키워드, 지원 URL, 저작권, 버전 `1.0.0`.
3. Build 에서 2단계에 올린 빌드를 고른다.
4. App Review Information: 로그인 필요를 끄고, 연락처 `<이름, 전화, 이메일>` 를 채우고, `review-notes.md` 의 상자를 Notes 에 넣는다.
5. Version Release 는 "Manually release" 를 추천한다. 통과한 뒤 직접 내보낼 수 있다.
6. **Add for Review > Submit**. 질문이 오면 App Store Connect 의 메시지로 답한다.

애플은 2027년 4월부터 iOS 27.1 SDK 이상으로 만든 앱에 iPhone Duo 크기(1398×2034, 2007×2853)의 스크린샷도 요구한다고 적어 두었다. 그 뒤에 내면 크기를 더한다.

## 스크린샷 다시 만들기

그림은 저장소에 없다. 저장소 루트에서 (Unity 에디터를 닫고, 저장소 밖의 빈 폴더를 `DIR` 로):

```bash
CATGOLF_STORE_DIR=$DIR/raw CATGAME=CatGolf .claude/skills/run-tests/run.sh PlayMode "CatGames.CatGolf.Tests.PlayMode.StoreCaptureTests"
python3 Art/Pipeline/golf/store_shots.py $DIR/raw $DIR/out
```

`$DIR/out/ko`, `$DIR/out/en` 에 크기마다 다섯 장, `$DIR/out/review.png` 에 나란히 붙인 한 장이 생긴다 (파이썬에 Pillow, numpy, scipy 가 있어야 한다). 1분쯤 걸린다. 크기를 더할 때는 `PhoneScreen` 의 `StoreSizes` 와 `Of`, `store_shots.py` 의 `KEEP` 을 함께 고친다.

- 화면은 가상의 손가락이 실제로 친 홀의 그 순간을 찍은 것이다. 코드는 아래의 빈 자리를 자르고 띠와 액자를 더할 뿐이다.
- 다섯 장: ① 덮치는 순간 (7번 홀. 이쪽을 보는 고양이의 얼굴이 보인다) ② 개울을 넘는 공 (10번) ③ 볕에 누운 고양이와 구르는 공 (24번) ④ 규칙서 ⑤ 새벽의 골프장에 모인 네 마리 (35번).
- ②③⑤ 의 문구는 그 홀의 조문이다. `Rulebook.txt` 의 조문을 고치면 `store_shots.py` 의 `SHOTS` 도 본다.
- 홀의 배치나 수치를 바꿔 그 순간이 오지 않으면 시험이 "좋은 때가 오지 않았다" 나 "기다리다 시간이 넘었다" 로 실패한다. `StoreCaptureTests` 의 홀과 `HoleBot.RouteOf` 를 고친다.

## 이름 바꾸기

1. `Games/CatGolf/Assets/_Project/Scripts/Editor/GameName.cs` 의 `Korean` 과 `English` 를 고친다. 이름이 적힌 곳은 여기뿐이다. 홈 화면에서만 짧게 쓰려면 `EnglishHome` 만 고친다 (그때는 다시 빌드하면 끝이다).
2. `python3 Docs/CatGolf/store/check_store.py --fix` 로 문구, 처리방침, 심사 메모 안의 이름을 바꾸고 글자 수를 센다.
3. Unity 메뉴 **CatGames > Golf > Rebuild World** 를 누른다.
4. **로고는 저절로 바뀌지 않는다.** 글자의 생김새가 그림이라 `Art/Pipeline/golf/golf_logo.py` 에서 새로 그리고, 고른 것을 `Games/CatGolf/Assets/_Project/Art/UI/Logo/SPR_Logo_Ko.png` 와 `SPR_Logo_En.png` 에 넣는다. 추천 이름이 아닌 이름을 고르면 이 일이 가장 크다.
5. 이름의 말장난을 쓴 문구가 어색하지 않은지 두 `metadata` 를 한 번 읽는다.

아이콘을 바꾸려면 `Art/Pipeline/golf/golf_app.py` 의 `CHOSEN` 을 고치고 `python3 Art/Pipeline/golf/golf_build.py App` 을 돌린 뒤 Unity 메뉴 **CatGames > Setup > Apply Project Setup** 을 누른다.

## 확인한 공식 문서

모두 2026-12-24 에 봤다.

| 무엇 | 알게 된 것 | 주소 |
|---|---|---|
| 스크린샷 크기 | PNG/JPEG, 알파 없음, 크기마다 1–10장. 6.3형은 필수, 큰 폰은 6.9형(없으면 6.5형), iPad 앱은 13형 필수. iPhone Duo 는 2027년 4월부터 | https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/ |
| 앱 정보 | 이름 2–30자, 부제 30자, 처리방침 URL 필수, 번들 ID 와 SKU 를 못 바꾸는 때, 게임의 하위 카테고리 하나나 둘 | https://developer.apple.com/help/app-store-connect/reference/app-information/app-information/ |
| 버전 정보 | 홍보 문구 170자, 설명 4000자, 키워드 100바이트, 심사 메모 4000바이트, 지원 URL, 저작권의 꼴 | https://developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information/ |
| 다가오는 요건 | 2026-04-28 부터 Xcode 26 과 iOS 26 SDK 이상, 2026-09-09 부터 최소 대상 iOS 13 이상 (이 앱은 15), 새 연령 설문 | https://developer.apple.com/news/upcoming-requirements/ |
| 연령 등급 | 항목과 등급의 뜻 | https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions/ |
| 연령 설문 넣기 | 순서, Override, Made for Kids | https://developer.apple.com/help/app-store-connect/manage-app-information/set-an-app-age-rating/ |
| 앱 개인정보 | 수집하지 않을 때의 답 | https://developer.apple.com/help/app-store-connect/manage-app-information/manage-app-privacy/ |
| 이유가 필요한 API | 코드 넷의 뜻 | https://developer.apple.com/documentation/bundleresources/app-privacy-configuration/nsprivacyaccessedapitypes/nsprivacyaccessedapitypereasons |
| 수출 규정 | NO 의 뜻, 키가 없으면 버전마다 묻는다 | https://developer.apple.com/documentation/bundleresources/information-property-list/itsappusesnonexemptencryption |
| 앱 아이콘 | 1024×1024 한 장, 모서리를 깎지 않는다 | https://developer.apple.com/documentation/xcode/configuring-your-app-icon |
| 유럽 연합의 거래자 | 모두 밝혀야 하고, 거래자의 연락처가 보인다 | https://developer.apple.com/help/app-store-connect/manage-compliance-information/manage-european-union-digital-services-act-trader-requirements/ |
| 심사 지침 | 스크린샷은 실제 화면 (2.3.3), 문구에 다른 앱의 이름과 가격을 쓰지 않는다 (2.3.7), 처리방침의 링크는 앱 안에도 (5.1.1) | https://developer.apple.com/app-store/review/guidelines/ |
| Unity Personal | 매출과 투자 20만 달러 미만 | https://unity.com/products/pricing-updates |

**확인하지 못한 것.** 아이콘에 알파가 없어야 한다는 공식 문장 (안전하게 없앴고 시험이 지킨다). 연령 설문에서 고르는 낱말. "수집하지 않음" 일 때 Publish 가 필요한지. Unity Personal 에서 Unity 로고를 꺼도 되는지는 Unity 6 의 소개글을 찾은 검색 요약으로만 봤다 (https://unity.com/releases/editor/whats-new/6000.0.0f1). 이름의 상표.
