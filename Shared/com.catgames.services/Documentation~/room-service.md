# 방 서비스의 계약 (`CatGames.Net.IRoomService`)

방 서비스는 **코드로 만나는 일**만 한다: 방을 만들면 코드가 나오고, 그 코드로 들어가면 채널 (`INetChannel`, [net-channel.md](net-channel.md)) 이 나온다.
방 안의 일 (자리, 준비, 시작) 은 게임 규약이 그 채널 위에서 한다 (본보기: CatMakja 의 `Room`). 구현은 셋이다: 시험용 가짜 `FakeRoomService`
(`Tests/Support`), 개발용 루프백 `LoopbackRoomService` (`CatGames.Net.Transport`, 이 컴퓨터 안), 그리고 아직 없는 릴레이 (UGS 세션, CatMakja M2 의 S8).
이 문서는 구현이 지킬 약속과, 릴레이가 이 계약을 바꾸지 않고 들어올 수 있는지 Unity 의 문서에 대 본 것을 적는다.

## 약속

1. **곧바로 돌려주고 답은 뒤에 온다.** `Create(request)` 와 `Join(code, request)` 는 던지지 않고 `IRoomEntry` 를 곧바로 돌려준다. 그 `State` 는
   `Entering` → `Open` 또는 `Closed` 로 한 번만 간다 (`Open` → `Closed` 는 있고, 되돌아가지 않는다). 스레드도 비동기 작업 객체도 내놓지 않는다:
   주인이 렌더 프레임마다 `Update(now)` 를 부르고 `State` 를 본다. `now` 는 그 기기의 단조 시계 (초) 다.
2. **기한은 청한 쪽의 시계로 잰다.** `RoomRequest.TimeoutSeconds` (0 이하면 구현의 기본) 안에 열리지 않으면 `Closed`, 까닭 `TimedOut` 이다.
   서비스가 답하지 않아도 화면이 서지 않는다.
3. **취소.** `Entering` 에서 `Close()` 하면 곧바로 `Closed`, 까닭 `Canceled` 다. 기다리지 않는다. 뒤늦게 만들어진 방이나 맺어진 연결은 구현이 스스로 치운다.
4. **까닭은 아홉 가지다** (`RoomFailure`). 화면은 까닭마다 한 줄을 보이고, 서비스의 오류 번호는 `Detail` 에 따로 둔다 (기록용, 화면에 보이지 않는다).

   | 까닭 | 뜻 |
   |---|---|
   | `None` | 실패하지 않았다 (들어가는 중, 열림, 열린 것을 스스로 닫음) |
   | `BadCode` | 코드의 모양이 틀렸거나 그런 방이 없다 (이미 닫힌 방 포함) |
   | `RoomFull` | 방이 찼다 |
   | `NoConnection` | 서비스나 방장에게 닿지 못했다, 이 기기에서 전송을 열지 못했다 |
   | `TimedOut` | 기한 안에 답이 없다 |
   | `Refused` | 서비스가 받지 않았다 (로그인, 한도, 금지, 이 빌드에서 쓸 수 없는 서비스, 그 밖의 서비스 오류) |
   | `Canceled` | 들어가는 중에 스스로 그만뒀다 |
   | `VersionMismatch` | 앱의 규약 번호 (`RoomRequest.Protocol`) 가 방장과 다르다 |
   | `Lost` | 열린 뒤에 방이 죽었다 (서비스가 닫았다, 이 기기를 뺐다, 방장이 닫았다) |

5. **코드.** `CodeShape` 가 길이와 글자의 종류를 알린다 (화면의 글쇠판과 "들어가기" 단추). `Join` 은 앞뒤 빈칸과 대소문자를 스스로 고치고,
   모양이 틀린 코드는 아무것도 열지 않고 곧바로 `Closed`/`BadCode` 를 돌려준다. `IRoomEntry.Code` 는 `Open` 일 때 서비스의 바른 모양이다.
   코드는 서비스가 주는 데이터라 화면이 번역하지 않는다.
   붙여 넣기: `RoomCodeShape.Find(글)` 이 복사해 온 글 (초대 문장 통째) 에서 코드를 찾는다. 글 전체가 코드거나, 영문자·숫자의 토막 가운데
   모양에 맞는 것이 꼭 하나일 때만 돌려준다 (영문자가 섞이는 코드는 소문자가 없는 토막만 본다: 문장 속의 여섯 글자 낱말을 코드로 읽지 않는다).
   없거나 여럿이면 null 이다: 짐작한 코드로 남의 방을 두드리지 않는다. 그래서 초대 문장에는 코드처럼 보이는 것 (숫자, 대문자뿐인 낱말) 을 넣지 않는다.
6. **채널의 주인은 하나.** `Entering` 인 동안은 입장이 채널을 돌린다. `Open` 이 되면 `Channel` 을 주인에게 넘긴다 (이미 열려 번호가 정해졌다):
   그 뒤로 `Pump`·`Poll`·`Send`·`Flush` 는 주인만 부르고, 입장의 `Update` 는 채널을 건드리지 않는다 (채널 계약의 2 번).
7. **열린 뒤에도 `Update` 를 부른다.** 방이 살아 있는지를 서비스 쪽에서 본다. 방이 죽으면 `Closed`/`Lost` 가 되고 채널도 닫힌다.
   앱이 뒤로 갔다 온 뒤의 첫 `Update` 가 그것을 알린다 (그 사이 서비스가 방을 닫았을 수 있다).
8. **`Close()`.** 열린 것을 닫으면 채널을 닫고 방에서 나간다. 만든 쪽이 닫으면 방이 닫힌다 (손님들의 입장은 `Lost` 가 된다). 여러 번 불러도 된다.
   채널을 주인이 직접 `Close` 하지 않는다: 서비스 쪽의 방이 남는다.
9. **`IsAvailable`.** 이 빌드와 기기에서 쓸 수 없는 서비스는 거짓이고, 그때의 `Create`·`Join` 은 `Closed`/`Refused` 를 돌려준다.
   화면은 이것으로 온라인의 입구를 감춘다.
10. **인원.** `RoomRequest.MaxPeers` 는 방장을 포함한 기기 수의 상한이다 (만드는 쪽의 값이 쓰인다). 방 규약의 자리 수가 아니라 전송의 연결 수다.

## 구현

- **가짜 `FakeRoomService`** (`CatGames.Net.TestSupport`). 방마다 `FakeNet` 하나. 재현하는 것: 느린 응답 (`CreateSeconds`·`JoinSeconds`),
  답하지 않는 서비스 (`IsSilent` → `TimedOut`), 끊긴 기기 (`IsOnline` 거짓 → `NoConnection`), 다음 청의 거절 (`NextFailure`), 쓸 수 없는 서비스,
  틀린 코드, 찬 방과 자리가 난 뒤, 규약이 다른 방, 들어가는 중의 취소, 방장이 닫은 방, **자리를 비운 사이 죽은 방** (`KillRoom`).
  코드는 헷갈리는 글자 (0·O, 1·I) 를 뺀 영문자와 숫자 6 글자다.
- **개발용 루프백 `LoopbackRoomService`** (`CatGames.Net.Transport`). 코드 = 포트 (숫자 5 자리), 127.0.0.1 만. 방장은 곧바로 열리고, 손님은 첫 인사의 답을
  받을 때까지 `Entering` 이다. 전송의 까닭을 옮긴다: 닿지 않음 → `BadCode` (그 포트에 방이 없다), 방이 참 → `RoomFull`, 규약이 다름 → `VersionMismatch`,
  이 기기의 문제 → `NoConnection`. `Detail` 은 `NetOpenFailure` 의 값이다.
  **배포 빌드에는 없다**: `IsAvailable` 이 거짓이고, 직접 UDP 로 가는 모든 줄 (`HostLoopback`·`JoinLoopback` 의 정의와 그것을 부르는 곳) 이
  `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 안에만 있다. `LoopbackRoomServiceTests` 가 소스에서 그것을 지킨다.
  `DEVELOPMENT_BUILD` 는 Unity 6.6 에서 사용 중단 경고 (UAC0009) 가 나고 6.8 에서 없어진다: 그때는 플레이어 빌드에서 이 방이 그냥 없어진다 (닫힌 쪽으로 틀린다).
  저장소 공통의 결정 (`Docs/CatVillage/decisions.md` §11) 과 함께 옮긴다.
- **릴레이** (없음). 아래의 대응표대로 들어온다.

## UGS 세션 + 릴레이에 대 본 것 (2026-12-25, `com.unity.services.multiplayer` 2.6 의 문서)

패키지는 넣지 않았다. 문서의 API 를 계약의 멤버 하나하나에 대 봤고, 계약을 바꿔야 하는 곳은 찾지 못했다.

| 계약 | UGS 에서 하는 일 |
|---|---|
| `Create(request)` | (첫 번째면) 서비스 초기화와 익명 로그인 → `MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = request.MaxPeers, IsPrivate = true }.WithRelayNetwork().WithNetworkHandler(handler))`. `MaxPlayers` 는 방장을 포함한다 (계약의 10 번과 같다) |
| `Join(code, request)` | 같은 초기화 → `JoinSessionByCodeAsync(code, new JoinSessionOptions().WithNetworkHandler(handler))` |
| `Entering` 의 `Update` | 그 비동기 작업의 끝을 본다. 작업은 메인 스레드에서 이어지므로 구현 안에서만 쓰고 밖으로 내놓지 않는다 |
| `Channel` | `INetworkHandler.StartAsync(NetworkConfiguration)` 이 릴레이의 차림 (`RelayServerData`/`RelayClientData`, `Role`) 을 준다. 그것으로 `TransportChannel` 의 릴레이 입구를 연다 (드라이버의 설정과 맺는 주소만 다르다). 문서: 그 작업이 끝나면 방장은 연결을 받고 있고 손님은 맺어져 있어야 한다 → 손님의 첫 인사까지 끝난 뒤에 작업을 끝낸다 |
| `Code` | `ISession.Code` |
| `CodeShape` | 세션 코드는 영문자와 숫자다 (길이는 S8 에서 실제 값으로 정한다) |
| 기한 | 우리 쪽에서 잰다. 토큰을 받는 `CreateSessionAsync(options, token)` 은 있으나, `JoinSessionByCodeAsync`·`ReconnectToSessionAsync` 의 토큰 판은 인터페이스의 기본 구현이 토큰을 버린다고 적혀 있다 → 기한과 취소는 "버렸다고 표시하고, 뒤늦게 끝난 세션은 곧바로 나간다" 로 한다 (약속 3 번 그대로) |
| `Close()` | 손님 `ISession.LeaveAsync()`, 방장 `IHostSession.DeleteAsync()`. 그 전에 채널을 닫는다 |
| `Lost` | 사건 `ISession.Deleted`, `RemovedFromSession`, 그리고 돌아온 뒤의 `RefreshAsync()` 가 `SessionError.SessionDeleted`/`SessionNotFound` 를 낼 때. 세션 사건의 연결이 끊긴 것 (`SessionEventsConnectionLost`) 은 `Update` 가 다시 묻는다 |

`SessionException.Error` (`SessionError`) 에서 까닭으로:

| `SessionError` | 까닭 |
|---|---|
| `SessionNotFound`, `InvalidSessionIdentifier` | `BadCode` |
| (로비의 오류가 메시지에 실려 오는) 세션이 참 | `RoomFull` |
| `NetworkSetupFailed`, `QoSMeasurementFailed`, 요청이 서비스에 닿지 못함 | `NoConnection` |
| `SessionDeleted` | 들어가는 중이면 `BadCode`, 열린 뒤면 `Lost` |
| `NotAuthorized`, `Forbidden`, `RateLimitExceeded`, `InvalidParameter`, `InvalidOperation`, `SessionConflict`, `Unknown`, 그 밖 | `Refused` (번호는 `Detail`) |

`VersionMismatch` 는 세션이 아니라 채널의 첫 인사가 낸다 (루프백과 같은 길). 세션에 들어간 뒤에 인사가 거절되면 구현이 세션에서 나가고 그 까닭으로 닫는다.

**계약에 없고 S8 이 정할 것.**
- **내보내기.** 채널에는 한 상대만 끊는 길이 없다. 방 규약이 받지 않은 기기 (버전이 다름, 경기 중, 오래 말이 없음) 는 거절의 말만 듣고 연결은 남는다.
  UGS 에는 `IHostSession.RemovePlayerAsync(playerId)` 가 있다: 채널의 번호와 세션의 플레이어를 잇는 표가 구현 안에 있어야 한다.
- **경기 중의 방.** `IHostSession.IsLocked` 로 세션을 잠그면 경기 중에 코드로 들어오는 기기가 서비스에서 막힌다 (지금은 방 규약이 거절한다).
- **다시 들어오기.** `ReconnectToSessionAsync(sessionId)` 와 `GetJoinedSessionIdsAsync()` 가 있다. 계약은 지금 "끊기면 코드로 새로 들어온다" 다.
- **방장 넘기기.** `SessionHostChanged` 는 쓰지 않는다 (방장이 진실을 쥔다. 방장이 나가면 방이 닫힌다).
- **세션의 수명.** 방장이 앱을 떠난 사이 서비스가 세션을 지우는 기한은 문서에서 숫자를 찾지 못했다. S8 에서 잰다 (가짜 서비스의 `KillRoom` 이 그 경우다).

출처 (2026-12-25 에 읽음): docs.unity.com/en-us/mps-sdk 의 create-session, join-session, manage-session-network-connection, lobby-error-messages,
docs.unity3d.com/Packages/com.unity.services.multiplayer@2.6/api 의 `IMultiplayerService`, `IHostSession`, `ISession`, `INetworkHandler`, `NetworkConfiguration`, `SessionError`.
