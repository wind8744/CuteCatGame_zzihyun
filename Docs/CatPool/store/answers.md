# 설문 답안과 근거

App Store Connect 가 묻는 순서대로 적었다. 답을 바꿔야 하는 일(광고, 분석, 온라인, 결제를 넣을 때)이 생기면 이 문서와 시험 `OfflineTests`, `IosSubmissionTests`, 공통 패키지의 `IosStoreFilesTests` 를 함께 고친다. 애플의 문항은 2027-01-01 에 공식 도움말에서 확인했다. 주소는 `README.md` 의 "확인한 공식 문서" 에 있다.

## 앱 개인정보 (App Privacy)

| 물음 | 답 | 근거 |
|---|---|---|
| 이 앱에서 데이터를 수집하는가 | **아니요** ("No, we do not collect data from this app") | 네트워크를 쓰는 코드와 온라인 SDK 가 없다. 시험 `OfflineTests` 가 지킨다 |
| 추적(Tracking) | 묻지 않는다 (수집이 없으면 나오지 않는다). 묻는다면 **아니요** | 앱 안의 `PrivacyInfo.xcprivacy` 도 추적 없음, 수집 없음이다 (기기용 빌드에서 열어 봤다) |
| 개인정보 처리방침 URL | `<처리방침 주소>` | `privacy-policy.ko.md`, `privacy-policy.en.md` 를 올린 주소. 필수 칸이다 |

실제 통신량은 아직 재지 못했다. `README.md` 7단계에서 기기로 한 번 확인한다.

## 이유가 필요한 API (빌드가 저절로 넣는다)

| 갈래 | 이유 코드 | 어디에 쓰나 |
|---|---|---|
| 파일 시각 | C617.1 | 앱의 저장 폴더 안의 파일 |
| 부팅 뒤의 시간 | 35F9.1 | 앱 안에서 지난 시간 재기 |
| 남은 디스크 | E174.1 | 저장하기 전에 자리가 있는지 |
| UserDefaults | CA92.1 | 이 앱만 읽는 값 |

Unity 의 프레임워크가 스스로 적은 매니페스트도 앱에 함께 들어간다. 엔진이 실제로 쓰는 것이 이 넷뿐인지는 빌드를 올린 뒤 애플이 보내는 메일로 확인한다 (빠진 것이 있으면 알려 준다).

## 연령 등급 (App Information > Age Ratings)

| 묶음 | 항목 | 답 |
|---|---|---|
| In-App Controls | Parental Controls, Age Assurance | 없음 |
| Capabilities | Unrestricted Web Access, User-Generated Content, Social Media, Social Media Disabled for Users Under 13, Messaging and Chat, Shared Location, Advertising | 전부 없음 |
| Mature Themes | Profanity or Crude Humor, Horror/Fear Themes, Dating and Relationships | 전부 없음 |
| **Mature Themes** | **Alcohol, Tobacco, or Drug Use or References** | **없음** (아래) |
| Medical or Wellness | Medical or Treatment Information, Health or Wellness Topics | 없음 |
| Sexuality or Nudity | 세 항목 | 없음 |
| Violence | Cartoon or Fantasy Violence, Realistic Violence, Prolonged Graphic or Sadistic Realistic Violence, Guns or Other Weapons | 전부 없음 |
| **Chance-Based Activities** | **Gambling, Simulated Gambling, Contests, Loot Boxes** | **전부 없음** (아래) |
| 마지막 | Override (등급을 직접 올리기) | Not Applicable |
| 어린이 카테고리 | Made for Kids | 넣지 않는다 (승인된 뒤에는 바꿀 수 없다) |

- **예상되는 등급은 4+ 다** (한국은 전체). 화면에 나온 등급이 다르면 답을 하나 잘못 고른 것이다.
- **도박과 도박 흉내가 "없음" 인 까닭.** 애플은 Simulated Gambling 을 "진짜 돈을 쓰지 않는 내기나 판돈" 으로 적는다. 이 게임에는 판돈, 내기, 상품, 게임 돈이 없다. 이기면 벽시계가 한 시간 가고, 얻는 것은 초크와 천의 색뿐이며 무엇으로 얻는지 화면에 적혀 있다. "드묾" 만 골라도 13+ (한국 12+) 가 된다.
- **술과 담배가 "없음" 인 까닭.** 당구장이지만 그림과 글 어디에도 나오지 않는다. 심사 메모에도 적었다.
- **Contests 가 "없음" 인 까닭.** 상대는 기기가 움직이는 고양이이고, 둘이서는 한 기기를 번갈아 잡을 뿐 순위나 상품이 없다.
- **만화 폭력이 "없음" 인 까닭.** 고양이가 치는 것은 공뿐이고 아무도 다치지 않는다.
- 화면에서 고르는 낱말(없음을 None 으로 적는지 No 로 적는지)은 문서에 없어 확인하지 못했다.

## 수출 규정 (Export Compliance)

| 물음 | 답 | 근거 |
|---|---|---|
| 암호화를 쓰는가 | **아니요.** 빌드에 `ITSAppUsesNonExemptEncryption` = NO 가 들어 있어 보통 다시 묻지 않는다 (기기용 빌드에서 확인) | 통신이 없고 암호화 코드를 넣지 않았다 |

## 콘텐츠 권리 (Content Rights)

| 물음 | 답 | 근거 |
|---|---|---|
| 제삼자의 콘텐츠가 들어 있는가 | **예, 필요한 권리가 있다** | 글꼴이 제삼자의 것이다 (Jua, Fredoka One, Liberation Sans, 모두 SIL OFL 1.1 로 앱에 넣는 것이 허락된다). 전문은 설정의 "크레딧과 라이선스" 에서 읽을 수 있다. 고양이의 자세는 상업 이용이 되는 모델로 그려 손보았고, 나머지 그림과 소리와 곡은 저장소의 코드가 만든다 (허브 §14, §15) |

당구장과 대회와 상표는 지어낸 것이거나 나오지 않는다.

## 그 밖

| 칸 | 답 | 근거 |
|---|---|---|
| 카테고리 | 첫째 Games (하위 Casual, Sports), 둘째는 비운다 | 허브 §19. 게임은 하위 카테고리를 하나나 둘 고른다. 한 수를 앞세우고 싶으면 Sports 대신 Puzzle 도 맞다 (주인이 고른다) |
| 가격 | 무료, 앱 안의 구입 없음 | 결제 코드가 없다 |
| 로그인 필요 (Sign-in required) | 끔 | 계정이 없다 |
| 심사 메모 | `review-notes.md` 의 상자 | – |
| 저작권 | `<해와 판매자 이름>` (꼴: `2014 Example, Inc.`. © 는 저절로 붙는다) | 판매자 이름과 맞춘다 |
| 지원 URL | `<지원 주소>` | 필수 칸이다. 실제로 연락할 길이 있는 페이지여야 한다 |
