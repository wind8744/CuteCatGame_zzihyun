# 이 게임을 App Store 에 내는 순서

저장소 주인이 하는 일만 순서대로 적었다. 게임, 문구, 답안, 스크린샷은 준비돼 있다. 개발을 해 본 적이 없어도 따라 할 수 있게 썼다. 애플이 화면의 말을 바꿀 수 있으니 뜻이 같은 칸을 찾는다. `<...>` 는 주인이 채우는 자리다. 공개 저장소이므로 채운 값(이름, 이메일, 전화, 팀 ID)은 커밋하지 않는다.

| 문서 | 쓰는 곳 |
|---|---|
| `metadata.ko.md`, `metadata.en.md` | 이름, 부제, 홍보 문구, 설명, 키워드 |
| `answers.md` | 설문의 답과 근거 |
| `privacy-policy.ko.md`, `privacy-policy.en.md` | 개인정보 처리방침 |
| `review-notes.md` | 심사하는 사람에게 남기는 글 |
| `screenshots/ko`, `screenshots/en` | iPhone 6.9형 스크린샷 여섯 장씩 (Git LFS) |
| `check_store.py` | 글자 수, 이름, 문구 속 숫자, 스크린샷의 꼴을 보는 스크립트 |

## 먼저 정하거나 채울 것

- [x] 이름. 포cat볼, 영어 Pocat Ball (허브 §19). 바꾸는 법과 고칠 곳은 맨 아래에 있다
- [ ] **상표.** 아무도 찾아보지 않았다
- [ ] 번들 ID. 지금은 `com.catgames.catpool` 이고 **빌드를 한 번 올리면 바꿀 수 없다**
- [ ] 스토어에 보일 판매자 이름 `<판매자 이름>`, 저작권 줄 `<해와 판매자 이름>`
- [ ] 문의를 받을 주소 `<문의 주소>` (처리방침 두 파일과 심사 연락처)
- [ ] 처리방침을 올릴 주소 `<처리방침 주소>` 와 지원 주소 `<지원 주소>`
- [ ] **앱 안의 처리방침 링크.** 심사 지침 5.1.1(i) 가 요구하는데 지금 앱에는 없다. 주소가 정해져야 넣을 수 있다 (6단계)
- [ ] Unity Personal 을 써도 되는지. 매출과 투자의 한도는 Unity 의 안내에서 본다

## 1. Apple Developer Program 가입

1. developer.apple.com 에서 Enroll 을 누른다. 해마다 내는 돈이 있다.
2. 개인(Individual)과 단체(Organization) 가운데 고른다. 개인이면 본인 이름이 판매자로 보인다. 단체는 회사 서류가 더 든다.
3. 승인 메일을 기다린다.

## 2. 빌드를 만들어 올리기

맥에 Unity (버전은 저장소의 `UNITY_VERSION`, iOS 모듈 포함) 와 Xcode 26 이상이 있어야 한다 (우리는 Xcode 27.3 으로 컴파일해 봤다). 디스크 여유는 10 GB 이상을 권한다.

1. Unity 로 `Games/CatPool` 을 열고 메뉴 **CatGames > Build iOS (Device)** 를 누른다. `Games/CatPool/Builds/iOS-Device` 가 생긴다.
2. 그 폴더의 `Unity-iPhone.xcodeproj` 를 연다 (`.xcworkspace` 가 있으면 그것을 연다).
3. 왼쪽 맨 위의 Unity-iPhone 을 누르고 **Signing & Capabilities** 에서 Automatically manage signing 을 켜고 Team `<내 팀>` 을 고른다. 번들 ID 와 인증서는 Xcode 가 만든다.
4. 위쪽의 기기 고르는 곳을 **Any iOS Device** 로 바꾸고 메뉴 **Product > Archive** 를 누른다.
5. 끝나면 열리는 창에서 **Distribute App > App Store Connect** 를 고르고 Upload 까지 간다. 앱 레코드(3단계)를 먼저 만들어 두면 막히지 않는다.

다시 올릴 때는 `Games/CatPool/Assets/_Project/Scripts/Editor/ProjectSetup.cs` 의 `BuildNumber` 를 1 늘리고, Unity 메뉴 **CatGames > Setup > Apply Project Setup** 을 누른 뒤 1번부터 한다. 같은 번호는 올라가지 않는다. 팀 ID 나 인증서를 저장소에 커밋하지 않는다.

### iOS 빌드로 확인한 것

2027-01-01 에 Xcode 27.3 (iOS 27.3 SDK) 으로 기기용(arm64, Release)을 **서명 없이** 끝까지 컴파일하고 링크했다. 2027-01-02 에 옆 당구대를 더하고 다시 했다. 올리기와 서명은 해 보지 않았다.

- [x] 오류 0. iOS 네이티브 플러그인 넷(시간대, 진동, 다른 앱의 소리, 화면 배율)이 경고 없이 들어갔다
- [x] 경고는 Unity 의 헤더와 엔진 코드에서만 났다. 가장 많은 것(520번)은 새 SDK 의 C++ 헤더가 최소 대상 iOS 15.0 이 오래됐다고 알리는 말이다. 빌드는 막지 않는다
- [x] 이름 (그때는 Cat Pool, 한국어 고양이 당구), 버전 1.0.0 (1), 최소 iOS 15.0, 세로, iPhone 과 iPad, `ITSAppUsesNonExemptEncryption` = NO
- [x] `PrivacyInfo.xcprivacy` 가 앱과 두 프레임워크 안에 있다. 추적 없음, 수집 없음
- [x] 아이콘 1024×1024 가 들어 있고 불투명하다
- [x] 시험용 말 창구(Proto, Talk)의 이름이 실행 파일과 메타데이터에 없다
- 크기 (2027-01-02, 옆 당구대까지 든 것): `.app` 138 MB. 심볼을 떼면 100 MB, 압축하면 약 32 MB. 스토어에 보이는 크기는 애플이 정하므로 올린 뒤에 본다

## 3. 앱 레코드 만들기

appstoreconnect.apple.com > Apps > **+** > New App.

| 칸 | 넣을 값 |
|---|---|
| Platforms | iOS |
| Name | 기본 언어의 이름 (`metadata` 의 이름 상자) |
| Primary Language | Korean 을 추천한다. English (U.S.) 는 뒤에 더한다 |
| Bundle ID | 2단계에서 만들어진 것 (`com.catgames.catpool`) |
| SKU | `catpool` (밖에 보이지 않는다. 만든 뒤에는 바꿀 수 없다) |
| User Access | Full Access |

이름이 이미 있다고 나오면 이름을 바꿔야 한다. App Store 검색과 웹 검색만 했고 (2027-01-01, 같은 이름 없음), 올라오지 않은 채 잡아 둔 이름과 상표는 보지 못했다.

만든 뒤에 채울 곳이다.

1. **App Information**: 부제, 카테고리, 콘텐츠 권리, 연령 등급 (`answers.md`). 오른쪽 위의 언어에서 English 를 더해 영어 이름과 부제도 넣는다.
2. **Pricing and Availability**: 무료. 나라를 고른다. 중국 본토와 베트남처럼 게임에 따로 번호나 허가를 묻는 곳은 준비가 없으면 뺀다.

## 4. 설문 넣기

`answers.md` 를 위에서부터 따라 넣는다. 앱 개인정보에서 "아니요" 를 고르고 저장한 뒤 **Publish** 단추가 보이면 그것도 누른다 ("아니요" 일 때도 눌러야 하는지는 애플의 문서에 적혀 있지 않다).

## 5. 나라마다 묻는 판매자 정보

- 거래자(trader)인지 묻는다. 거래자가 아니어도 답은 해야 한다. 거래자라고 답하면 주소, 전화번호, 이메일이 유럽 연합의 스토어에 보인다. 본인의 사정에 맞게 직접 답한다.
- 한국 스토어가 사업자 정보나 이메일을 물으면 App Store Connect 의 안내를 따른다.

## 6. 처리방침과 지원 주소

1. `privacy-policy.ko.md` 와 `privacy-policy.en.md` 의 `<날짜>` 와 `<문의 주소>` 를 채워 누구나 볼 수 있는 곳에 올린다. GitHub 페이지면 된다.
2. 그 주소를 App Privacy 의 Privacy Policy URL 에 넣는다. 언어마다 따로 넣을 수 있다.
3. 지원 주소(Support URL)에는 문의할 길이 있는 페이지를 넣는다. 저장소의 이슈 페이지도 된다.
4. **앱 안에도 링크를 넣는다.** 주소를 알려 주면 설정의 "크레딧과 라이선스" 곁에 넣는다. 그때 `OfflineTests` 가 막는 `OpenURL` 을 그 한 곳만 풀어야 한다.

## 7. TestFlight 로 아이폰에서 확인

올린 빌드가 TestFlight 탭에 보이면 내부 테스터에 자신을 넣고 아이폰의 TestFlight 앱으로 받는다. 우리는 실제 아이폰으로 본 적이 없어 이 단계가 꼭 필요하다.

- [ ] 켤 때 타이틀 앞에 **연한 바탕색**이 보인다. 까만 화면이 오래 보이면 실행 화면이 안 뜬 것이다 (서명 없는 시뮬레이터 빌드에서는 iOS 가 실행 화면을 거절해 확인하지 못했다)
- [ ] 띠와 칠판이 화면 폭에 맞는 크기로 보인다 (작게 보이면 `ScreenPoints` 를 본다)
- [ ] 홈 화면에서 두 언어의 이름이 잘리지 않는다 (잘리면 맨 아래의 짧은 이름)
- [ ] **한 손으로 쥐고** 엄지가 띠의 끝까지 닿는다. 띠를 당길 때 홈으로 나가지 않는다
- [ ] 선이 손가락대로 곱게 돈다. 떼는 순간 조준이 밀리지 않는다
- [ ] **진동**이 툭과 맞고, 설정에서 꺼진다
- [ ] 60 fps 로 매끄럽다. 특히 첫 샷에 공이 흩어질 때
- [ ] 폰 스피커와 이어폰으로 소리를 듣는다. 정적 다음의 툭이 놀라게 하지 않는다
- [ ] **무음 스위치**, 전화가 올 때, 다른 앱에 갔다 올 때, 다른 앱의 음악이 나올 때
- [ ] 치는 중에 앱을 밀어 끄고 다시 켜면 그 판이 이어진다
- [ ] **비행기 모드**에서 처음 켜도 끝까지 된다. 설정 앱 > 셀룰러에 이 앱이 데이터를 쓴 기록이 없다
- [ ] 10분 플레이에서 끊김, 발열, 배터리
- [ ] iPad 에서도 같은 것을 본다

## 8. 스크린샷과 제출

버전 페이지(1.0 Prepare for Submission)에서 언어마다 넣는다.

1. 스크린샷: `ko` 는 한국어, `en` 은 영어에, 파일 이름의 번호 순서로 올린다.

   | 칸 | 크기 | 어디에 있나 |
   |---|---|---|
   | iPhone 6.9형 (Dynamic Island, large) | 1320×2868 | 저장소의 `screenshots/` |
   | iPhone 6.3형 (Dynamic Island, medium). **필수** | 1206×2622 | 아래 명령으로 만든다 |
   | iPad 13형. iPad 를 지원하므로 **필수** | 2064×2752 | 아래 명령으로 만든다 |

2. 홍보 문구, 설명, 키워드, 지원 URL, 저작권, 버전 `1.0.0`.
3. Build 에서 2단계에 올린 빌드를 고른다.
4. App Review Information: 로그인 필요를 끄고, 연락처 `<이름, 전화, 이메일>` 를 채우고, `review-notes.md` 의 상자를 Notes 에 넣는다.
5. Version Release 는 "Manually release" 를 추천한다. 통과한 뒤 직접 내보낼 수 있다.
6. **Add for Review > Submit**. 질문이 오면 App Store Connect 의 메시지로 답한다.

애플은 2027년 4월부터 iOS 27.1 SDK 이상으로 만든 앱에 iPhone Duo 크기(1398×2034, 2007×2853)의 스크린샷도 요구한다고 적어 두었다. 그 뒤에 내면 크기를 더한다.

## 스크린샷 다시 만들기

저장소 루트에서 (Unity 에디터를 닫고, 저장소 밖의 빈 폴더를 `DIR` 로):

```bash
CATPOOL_STORE_DIR=$DIR/raw CATGAME=CatPool .claude/skills/run-tests/run.sh PlayMode StoreCaptureTests
python3 Art/Pipeline/pool/store_shots.py $DIR/raw $DIR/out
python3 Docs/CatPool/store/check_store.py
```

`$DIR/out/ko`, `$DIR/out/en` 에 크기마다 여섯 장, `$DIR/out/review.png` 에 나란히 붙인 한 장이 생기고, 6.9형 열두 장은 `screenshots/` 에 바로 놓인다 (파이썬에 Pillow, numpy, scipy 가 있어야 한다). 크기를 더할 때는 `PhoneScreen` 의 `StoreSizes` 와 `Of`, `store_shots.py` 의 `SIZES` 를 함께 고친다. PNG 는 `.gitattributes` 가 Git LFS 로 보낸다.

- 화면은 진짜 씬 (`Game`, 여섯째는 `Carom`) 에서 판이나 문제를 정말로 친 그 순간이다. 코드는 화면 안을 고치지 않고 둘레의 액자와 위의 칠판 글만 더한다. 첫 장만 같은 화면에서 내 고양이의 둘레를 크게 보인다 (목록에서 손톱만 해져도 고양이가 읽히게). 둘레의 색은 장마다 다르다.
- 여섯 장: ① 내 앞발이 공을 떨어뜨리기 직전 (10시, 크게) ② 자리를 고르는 순간의 앞발 호 (11시) ③ 까미가 막은 구멍으로 공을 겨눈 순간: 선이 까미에 닿아 가위표가 선다 (12시) ④ 한 수의 배치 (31번, 둘을 한 번에) ⑤ 벽시계 ⑥ 옆 당구대의 사구: 까미가 공 하나를 잡고 있고, 당점을 옮겨 휜 선이 그 공부터 둘을 잇는다.
- 수치나 규칙이나 봇을 바꾸면 같은 씨앗에서 다른 장면이 나온다. 시험은 조건에 맞는 첫 순간을 스스로 찾고, 없으면 실패한다. 다시 만든 뒤에는 `review.png` 를 눈으로 본다.

## 이름 바꾸기

이름의 원천은 `Games/CatPool/Assets/_Project/Scripts/Editor/GameName.cs` 한 곳이다. 고칠 곳은 순서대로 이렇다.

1. `GameName.cs` 의 `Korean` 과 `English`. 홈 화면에서만 짧게 쓰려면 `EnglishHome` 만 고친다 (그때는 다시 빌드하면 끝이다).
2. 로고: `python3 Art/Pipeline/pool/pool_build.py` 가 새 이름으로 로고를 다시 굽는다.
3. Unity 를 `-executeMethod CatGames.CatPool.Editor.PoolWorldBuilder.Build` 로 한 번 돌리고, 메뉴 **CatGames > Setup > Apply Project Setup** 을 누른다 (앞의 것은 메뉴 **CatGames > Pool > Rebuild World** 와 같다). 화면, 문구 표, 제품 이름이 바뀐다.
4. 이 폴더의 글: `python3 Docs/CatPool/store/check_store.py --fix` 가 문구, 처리방침, 심사 메모 안의 이름을 바꾸고 글자 수를 센다. 두 `metadata` 의 부제와 키워드가 새 이름과 겹치지 않는지도 여기서 걸린다.
5. 스크린샷에는 이름이 나오지 않는다. 다시 만들지 않아도 된다.
6. 사람이 고칠 글: 이 README 의 "먼저 정하거나 채울 것", 허브 `Docs/CatPool.md` 의 머리말과 §19, M1 의 상태, 저장소의 `README.md`.

바꾸면 **맥에서 해 보던 앱의 저장 폴더가 달라진다** (제품 이름이 폴더 이름이다). 아이폰의 저장은 번들 ID 를 따르므로 그대로다. 번들 ID `com.catgames.catpool` 은 이름과 따로이고 스토어 화면에 보이지 않는다.

## 확인한 공식 문서

모두 2027-01-01 에 봤다 (Unity 의 두 가지는 아래에 따로 적었다).

| 무엇 | 알게 된 것 | 주소 |
|---|---|---|
| 스크린샷 크기 | PNG/JPEG, 알파 없음, 크기마다 1–10장. 6.3형은 필수, 큰 폰은 6.9형(없으면 6.5형), iPad 앱은 13형 필수. iPhone Duo 는 2027년 4월부터 | https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/ |
| 앱 정보 | 이름 2–30자, 부제 30자, 처리방침 URL 필수, 번들 ID 와 SKU 를 못 바꾸는 때, 게임의 하위 카테고리 하나나 둘 | https://developer.apple.com/help/app-store-connect/reference/app-information/app-information/ |
| 버전 정보 | 홍보 문구 170자, 설명 4000자, 키워드 100바이트(낱말마다 세 글자부터), 심사 메모 4000바이트, 지원 URL, 저작권의 꼴 | https://developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information/ |
| 다가오는 요건 | 2026-04-28 부터 Xcode 26 과 iOS 26 SDK 이상, 2026-09-09 부터 최소 대상 iOS 13 이상 (이 앱은 15), 2024-05-01 부터 이유가 필요한 API 를 매니페스트에. 그 밖에 앞으로 올 날짜는 없었다 | https://developer.apple.com/news/upcoming-requirements/ |
| 연령 등급 | 항목, 도박 흉내의 뜻, 등급마다의 답, 한국의 값 (전체, 12+, 15+, 19+) | https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions/ |
| 연령 설문 넣기 | 순서, Override, Made for Kids | https://developer.apple.com/help/app-store-connect/manage-app-information/set-an-app-age-rating/ |
| 앱 개인정보 | 수집하지 않을 때의 답, 처리방침 URL 은 모든 앱에 필수 | https://developer.apple.com/help/app-store-connect/manage-app-information/manage-app-privacy/ |
| 이유가 필요한 API | 코드 넷의 뜻 | https://developer.apple.com/documentation/bundleresources/app-privacy-configuration/nsprivacyaccessedapitypes/nsprivacyaccessedapitypereasons |
| 수출 규정 | NO 의 뜻, 키가 없으면 버전마다 묻는다 | https://developer.apple.com/documentation/bundleresources/information-property-list/itsappusesnonexemptencryption |
| 앱 아이콘 | 1024×1024 한 장으로 나머지를 만든다. 어두운 모드와 색 입힌 모드의 그림은 더할 수 있다 | https://developer.apple.com/documentation/xcode/configuring-your-app-icon |
| 유럽 연합의 거래자 | 거래자가 아니어도 답해야 하고, 거래자의 연락처가 보인다 | https://developer.apple.com/help/app-store-connect/manage-compliance-information/manage-european-union-digital-services-act-trader-requirements/ |
| 심사 지침 | 스크린샷은 실제 화면 (2.3.3), 문구에 다른 앱의 이름과 가격을 쓰지 않는다 (2.3.7), 처리방침의 링크는 앱 안에도 (5.1.1(i)) | https://developer.apple.com/app-store/review/guidelines/ |

**확인하지 못한 것.** 아이콘에 알파가 없어야 한다는 공식 문장 (안전하게 없앴다). 연령 설문에서 고르는 낱말. "수집하지 않음" 일 때 Publish 가 필요한지. Unity Personal 의 매출 한도와 Unity 로고를 꺼도 되는지는 이번에 다시 보지 않았다 (형제 게임의 `Docs/CatGolf/store/README.md` 에 2026-12-24 에 본 것이 있다). 이름의 상표.
