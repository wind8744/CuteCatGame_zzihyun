# 설문 답안과 근거

App Store Connect 가 묻는 순서대로 적었다. 답을 바꿔야 하는 일(광고, 분석, 온라인, 결제를 넣을 때)이 생기면 이 문서와 시험 `NetworkFenceTests`, `IosSubmissionTests` 를 함께 고친다. 애플의 문항은 2026년 12월에 공식 도움말에서 확인했다.

## 앱 개인정보 (App Privacy)

| 물음 | 답 | 근거 |
|---|---|---|
| 이 앱에서 데이터를 수집하는가 | **아니요** (Data Not Collected) | 앱이 내보내는 것이 없다: 웹 요청, 기기 식별자, 광고·분석·결제 SDK, Unity 의 분석·진단이 없다. M2 (온라인, 만드는 중) 부터 전송 패키지 Unity Transport 가 프로젝트에 있지만 경기·화면·저장의 어셈블리는 그것을 참조하지 않고 오프라인 경기는 전송을 열지 않는다. 시험 `NetworkFenceTests`, `NetworkFencePlayTests` 가 지킨다. 온라인을 켜는 때 (M2 S8) 이 답을 다시 쓴다 |
| 추적(Tracking) | 묻지 않는다 (수집이 없으면 나오지 않는다). 묻는다면 **아니요** | 앱 안의 `PrivacyInfo.xcprivacy` 도 추적 없음, 수집 없음으로 적혀 있다 |
| 개인정보 처리방침 URL | [주인이 채움] | `privacy-policy.ko.md`, `privacy-policy.en.md` 를 올린 주소. 필수 칸이다 |

Unity 엔진의 바이너리에는 분석 서버의 주소가 글자로 남아 있지만, 분석·광고·진단·원격 설정을 모두 껐고 분석 모듈도 뺐다. 실제 통신량은 아직 재지 못했다. `README.md` 7단계에서 기기로 한 번 확인한다.

## 이유가 필요한 API (빌드가 저절로 넣는다)

| 갈래 | 이유 코드 | 어디에 쓰나 |
|---|---|---|
| 파일 시각 | C617.1 | 앱의 저장 폴더 안의 파일 |
| 부팅 뒤의 시간 | 35F9.1 | 앱 안에서 지난 시간 재기 |
| 남은 디스크 | E174.1 | 저장하기 전에 자리가 있는지 |
| UserDefaults | CA92.1 | 이 앱만 읽는 값 |

## 연령 등급 (App Information > Age Ratings)

| 묶음 | 항목 | 답 |
|---|---|---|
| In-App Controls | Parental Controls, Age Assurance | 없음 |
| Capabilities | Unrestricted Web Access, User-Generated Content, Social Media, Social Media Disabled for Under 13, Messaging and Chat, Shared Location, Advertising | 전부 없음 |
| Mature Themes | Profanity or Crude Humor, Horror/Fear Themes, Alcohol/Tobacco/Drug, Dating and Relationships | 전부 없음 |
| Medical or Wellness | 두 항목 | 없음 |
| Sexuality or Nudity | 세 항목 | 없음 |
| **Violence** | **Cartoon or Fantasy Violence** | **Frequent (잦음)** |
| Violence | Realistic Violence, Prolonged Graphic or Sadistic Violence, Guns or Other Weapons | 전부 없음 |
| Chance-Based Activities | Gambling, Simulated Gambling, Contests, Loot Boxes | 전부 없음 |
| 마지막 | Override (등급을 직접 올리기) | Not Applicable |
| 어린이 카테고리 | Made for Kids | 넣지 않는다 |

- **만화 폭력을 "잦음" 으로 두는 까닭.** 애플의 설명은 만화풍의 레슬링도 만화 폭력에 넣는다. 이 게임은 밀치기가 주된 동작이라 경기 내내 나온다. 피, 상처, 죽음은 없지만 그것은 "드묾" 의 근거가 아니다.
- **등급에 미치는 것.** 잦음이면 13+ (한국 12+), 드묾이면 9+ 다. 낮은 등급이 필요하면 주인이 판단해 바꿀 수 있지만, 심사에서 답이 틀렸다고 하면 되돌아온다.
- **Contests 가 "없음" 인 까닭.** 대회의 상대는 전부 컴퓨터가 움직이는 고양이이고, 사람끼리 겨루거나 상품을 받는 일이 없다.

## 수출 규정 (Export Compliance)

| 물음 | 답 | 근거 |
|---|---|---|
| 암호화를 쓰는가 | **아니요.** 빌드에 `ITSAppUsesNonExemptEncryption` = NO 가 들어 있어 보통 다시 묻지 않는다 | 통신이 없고 암호화 코드를 넣지 않았다 |

## 콘텐츠 권리 (Content Rights)

| 물음 | 답 | 근거 |
|---|---|---|
| 제삼자의 콘텐츠가 들어 있는가 | **예, 필요한 권리가 있다** | 글꼴이 제삼자의 것이다 (Jua, Fredoka One, Liberation Sans, 모두 SIL OFL 1.1 로 앱에 넣는 것이 허락된다). 고양이 그림은 상업 이용이 되는 모델로 이 저장소가 만들었고, 나머지 그림과 소리는 저장소의 코드가 만든다. 표는 `Docs/CatMakja.md` §16 |

## 그 밖

| 칸 | 답 | 근거 |
|---|---|---|
| 카테고리 | 첫째 Games (하위 Action, Casual), 둘째는 비운다 | 실시간 몸싸움이고 한 판이 짧다 |
| 가격 | 무료, 앱 안의 구입 없음 | 결제 코드가 없다 |
| 로그인 필요 (Sign-in required) | 끔 | 계정이 없다 |
| 심사 메모 | `review-notes.md` 의 상자 | – |
| 저작권 | [주인이 채움] (예: `2026 이름`) | 판매자 이름과 맞춘다 |
| 지원 URL | [주인이 채움] | 필수 칸이다 |
