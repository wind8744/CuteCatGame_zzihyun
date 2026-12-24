# 네트워크 채널의 계약 (`CatGames.Net.INetChannel`)

`INetChannel` 은 방 하나의 연결이다. 구현은 둘이다: 시험용 가짜 채널 `FakeNet` 과 Unity Transport 의 직접 UDP `TransportChannel`
(어셈블리 `CatGames.Net.Transport`, 지금은 이 컴퓨터 안의 127.0.0.1 만. 아래 "전송 구현"). 릴레이는 아직 없다. 이 문서는 구현이 지킬 약속과,
그 약속을 정할 때 확인하고 잰 Unity Transport 의 사실을 적는다. 약속의 요약은 인터페이스의 주석에도 있다. 쓰는 쪽의 본보기는 CatMakja 의 `NetLink` 다.

## 약속

1. **번호.** `LocalId`, `HostId`, `NetEvent.Peer` 는 `0` 이상 `NetLimits.MaxPeers` (16) 미만이다. 방장이 정한다.
   - 방이 사는 동안 한 기기의 번호는 바뀌지 않는다. 나간 기기의 번호는 `PeerLeft` 를 내보낸 뒤에야 다시 쓴다.
   - `State` 가 `Open` 이 되기 전에는 `LocalId` 와 `HostId` 가 −1 이다. 손님은 방장이 알려 준 뒤에야 제 번호를 안다.
   - 전송의 연결 핸들을 번호로 내놓지 않는다. 쓰는 쪽은 번호를 배열 색인으로 쓴다.
2. **주인은 하나.** 한 채널을 한 주인이 렌더 프레임마다 `Pump` → `Poll` (거짓이 나올 때까지) → `Send` … → `Flush` 의 차례로 부른다.
   - 끌어온 것은 돌려놓을 수 없다. `Poll` 을 부르는 곳이 둘이면 서로의 메시지를 삼킨다.
   - `Pump` 를 부르지 않은 프레임에는 `Poll` 이 새것을 내지 않는다. `Send` 한 것은 `Flush` 때 나간다.
   - `Flush` 를 빠뜨린 것이 영영 안 나간다고 믿지는 않는다. 진짜 전송은 다음 `Pump` 가 내보낸다 (한 프레임 늦게). 가짜 채널은 내보내지 않는다
     (더 엄하다: 빠뜨린 `Flush` 가 시험에서 드러난다). 쓰는 쪽은 프레임마다 `Flush` 를 부른다.
   - 받은 프레임에 보낸 답은 그 프레임의 `Flush` 로 나간다. 손님 → 방장 → 손님의 넘겨주기가 홉마다 한 프레임씩 늦지 않는다.
3. **최대 크기.** `MaxPayload` 는 `Open` 인 동안 바뀌지 않고 모든 상대에게 같다. 연결마다 다른 전송은 가장 작은 값이나 정해 둔 값을 준다.
4. **`Send` 의 결과.** 신뢰 창이 차면 `Busy` 이고 그 메시지는 넘어가지 않았다. 다시 보내는 것은 쓰는 쪽의 일이다 (차례를 지켜서).
5. **`Close`.** 끊는다는 말을 전송에 한 번 보내고 기다리지 않는다. 닿으면 남들은 까닭이 `Closed` 인 `PeerLeft` 를 받는다.
   - `Flush` 까지 한 것만 나갔다. 아직 확인받지 못한 신뢰 메시지는 닿는다는 보장이 없다.
   - 꼭 전할 말은 닫기 전에 보내고 `Flush` 한다. 게임 규약은 마지막 말이 사라져도 서지 않아야 한다 (`PeerLeft` 와 침묵으로도 나감을 안다).
6. **끊김의 까닭.** `PeerLeft` 의 `NetEvent.Reason` 은 `Closed` (스스로 닫음), `TimedOut` (조용해서 끊김), `Failed` (연결을 못 맺었거나 규약이 깨짐), `Unknown` 이다.
7. **시계는 없다.** 왕복 시간과 두 기기 시계의 차는 쓰는 쪽이 제 묶음에 실은 시각으로 잰다.

## 가짜 채널이 지키는 것과 못 지키는 것

`FakeNet` (`Tests/Support`) 은 2, 4, 5, 6 을 엄하게 지킨다: `Pump` 전에 닿은 것만 `Poll` 로 나오고, `Flush` 하지 않은 것은 나가지 않으며,
늦게 `Flush` 한 만큼 늦게 닿고, `Close` 는 `Flush` 하지 않은 것을 버린다.

다르게 지키는 것은 신뢰 창이다. `FakeNet` 은 받는 쪽이 `Poll` 할 때 창을 비운다. 진짜 전송은 받는 쪽 드라이버가 보낸 ack 로 비운다 (잰 값은 아래):
받는 앱이 `Pump` 를 부르지 않는 동안에는 비지 않고, `Pump` 만 부르면 `Poll` 하지 않아도 빈다. 주인은 `Pump` 뒤에 늘 `Poll` 을 끝까지 부르니 (약속 2)
둘의 차이는 "Pump 만 하고 Poll 하지 않는 주인" 에서만 나고, 그때는 가짜가 더 엄하다. 가짜는 그대로 둔다.

## Unity Transport 에서 확인한 것

`com.unity.transport` 6.6.0 (에디터 6000.6.3f1 에 든 것) 의 소스와 문서를 읽었다. 경로는 패키지 안의 것이다. 이 패키지는 온라인을 쓰는 게임의
매니페스트에만 넣는다 (지금은 CatMakja).

| 사실 | 출처 |
|---|---|
| `ScheduleUpdate` 가 받은 패킷과 시간 초과를 처리하고 `EndSend` 로 줄 세운 것을 보낸다. 틱마다 한 번 부르라고 적혀 있다 | `Runtime/NetworkDriver.cs` (`ScheduleUpdate` 의 주석) |
| `ScheduleFlushSend` 는 줄 세운 것만 보낸다. 지연을 줄이려 틱에 여러 번 불러도 될 만큼 가볍다고 적혀 있다 | 같은 파일 (`ScheduleFlushSend` 의 주석) |
| `EndSend` 는 아무것도 보내지 않고 줄에 넣기만 한다 | 같은 파일 (`EndSend` 의 주석) |
| `Disconnect` 뒤에 갱신을 한 번은 돌려야 상대가 안다. 아니면 상대는 시간 초과로 안다. 날아가던 신뢰 메시지의 전달은 약속하지 않는다 | 같은 파일 (`Disconnect` 의 주석) |
| 내가 `Disconnect` 를 부르면 내 드라이버에는 `Disconnect` 사건이 오지 않는다 | `Documentation~/event-consumption.md` |
| 끊김의 까닭은 `Disconnect` 사건의 읽개에 든 한 바이트다: `Default` 0, `Timeout` 1, `MaxConnectionAttempts` 2, `ClosedByRemote` 3, `AuthenticationFailure` 6, `ProtocolError` | `Documentation~/faq.md`, `Runtime/NetworkConnection.cs` (`DisconnectReason`) |
| `NetworkConnection` 은 핸들이다. 방 전체에서 같은 작은 번호가 아니고, 클라이언트는 서버가 자기를 몇 번으로 아는지 모른다 | `Runtime/NetworkConnection.cs` |
| 신뢰 파이프라인은 연결마다, 파이프라인마다 한 번에 32 묶음까지 날릴 수 있다 (기본. 최대 2040). 차면 `NetworkSendQueueFull` (−5) 이다 | `Documentation~/pipelines-usage.md`, `Documentation~/faq.md`, `Runtime/Pipelines/ReliableUtility.cs` (`k_DefaultWindowSize`) |
| 신뢰 창은 상대의 ack 로 빈다. 받는 앱이 읽었는가와 상관없다. 다시 보내는 틈은 64–200 ms 다 | `Runtime/Pipelines/ReliableUtility.cs` |
| 기본값: `ConnectTimeoutMS` 1000, `MaxConnectAttempts` 60, `DisconnectTimeoutMS` 30000, `HeartbeatTimeoutMS` 500, `MTU` 1400 | `Runtime/NetworkParams.cs` |
| 경로의 MTU 찾기 (`performPathMtuDiscovery`) 는 기본이 꺼짐이고, 꺼져 있으면 연결의 MTU 는 늘 설정의 `maxMessageSize` 다. 그래서 최대 크기는 연결과 상관없이 `maxMessageSize` − 파이프라인의 머리이고, 머리의 크기는 맺기 전에도 안다 (`MaxHeaderSize`). 찾기를 켜면 맺을 때 한 번 재고 더 작아질 수 있다 (0.6.0 의 이 줄은 켠 때의 일을 기본처럼 적었다: 틀렸다) | `Runtime/NetworkParams.cs` (`performPathMtuDiscovery` 의 주석), `Runtime/NetworkDriver.cs` (`GetMaxSupportedPayloadSize`, `MaxHeaderSize`) |
| `ScheduleUpdate` 는 앞 갱신의 사건 줄을 지운다. 꺼내지 않은 사건은 사라진다 (에디터에서는 오류 로그가 난다) | `Runtime/NetworkDriver.cs` (`ClearEventQueue`) |
| 묶지 않고 `Connect` 하면 드라이버가 모든 주소 (0.0.0.0) 에 묶는다 | `Runtime/NetworkDriver.cs` (`Connect`) |
| 흉내 지연·손실 (시뮬레이터 단계) 의 지연은 드라이버를 돌릴 때 풀린다. 지연의 눈금이 그 기기의 프레임이다 | `Runtime/Pipelines/SimulatorPipelineStage.cs` |
| 릴레이의 연결 유지 틈은 기본 3000 ms 다 | `Runtime/Relay/RelayNetworkParameter.cs` (`k_DefaultConnectionTimeMS`) |

## 전송 구현 (`CatGames.Net.Transport.TransportChannel`, S3b)

`Runtime/Net/Transport` 의 따로 둔 어셈블리다. `com.unity.transport` 가 있는 프로젝트에서만 컴파일되고 (versionDefines), 스스로 참조되지 않는다.
전송의 타입 (`NetworkDriver`, `NetworkConnection` 등) 은 이 어셈블리 밖으로 나가지 않는다.

- **입구.** `HostLoopback(settings)`, `JoinLoopback(settings)`: 127.0.0.1 에만 묶고 127.0.0.1 로만 맺는다 (개발용 직접 UDP). 손님도 맺기 전에
  127.0.0.1 의 빈 포트에 묶는다 (묶지 않으면 드라이버가 모든 주소에 묶는다). 릴레이 (S8) 는 같은 클래스에 입구를 더한다: 달라지는 것은 드라이버를
  만들 때의 설정과 맺는 주소뿐이다.
- **`Pump` 와 `Flush`.** `Pump` 는 `ScheduleUpdate().Complete()` 뒤에 드라이버의 사건을 끝까지 꺼내 채널의 줄로 옮긴다 (미리 잡아 둔 배열. 넘치면 늘린다).
  `Poll` 은 그 줄에서 꺼낸다: 주인이 `Poll` 을 끝까지 부르지 않아도 다음 `Pump` 가 사건을 지우지 않는다. `Flush` 는 `ScheduleFlushSend().Complete()` 다.
- **첫 인사와 번호.** 손님은 맺자마자 신뢰 길로 인사 (표식, 인사의 판, 앱의 규약 번호, 두 길의 최대 크기) 를 보낸다. 방장은 가장 작은 빈 번호를 답하거나
  까닭 (규약이 다름, 방이 참, 읽을 수 없음) 을 답하고 끊는다. 답을 받아야 손님의 `State` 가 `Open` 이고 그때 방장에 `PeerJoined` 가 난다.
  인사 전의 연결이 보낸 것은 주인에게 가지 않는다. 인사 없이 기한 (기본 5 초) 을 넘긴 연결은 끊는다. 열리지 못한 까닭은 `OpenFailure` (`NetOpenFailure`) 다.
- **`MaxPayload`.** 두 길 모두 1100 바이트로 정해 두었다. 드라이버의 `maxMessageSize` 는 1232 (IPv6 의 최소 MTU 1280 에서 IP·UDP 머리를 뺀 값) 이고
  경로의 MTU 찾기는 끈다. 파이프라인의 머리를 빼고 1100 이 들어가지 않으면 열지 않는다. 그보다 큰 것을 보내는 상대의 묶음은 버리고 센다.
- **끊김의 까닭.** `ClosedByRemote` → `Closed`, `Timeout` → `TimedOut`, `Default` → `Unknown`, 그 밖 → `Failed`.
- **시간.** 맺기는 500 ms × 10 번 (전송의 기본은 1 초 × 60 번), 끊김 시간 초과는 30 초 (전송의 기본 그대로: 쓰는 쪽의 침묵 한도가 먼저 안다).
- **자원.** 드라이버는 네이티브 메모리와 소켓을 쥔다. 살아 있는 채널의 명단을 두고 플레이 모드를 드나들 때와 스크립트를 다시 읽기 직전에 남은 것을 닫는다.
  꾸준한 상태 (`Pump`·`Poll`·`Send`·`Flush`) 의 관리 힙 할당은 0 이다.
- **흉내 지연·손실.** `TransportSettings.Sim` (개발용). 그 기기가 보내는 묶음에만 건다.

### 잰 것 (에디터, Apple M4, 한 프로세스의 드라이버 여럿을 127.0.0.1 로 이음)

- **홉.** 실제 60 Hz 로 도는 세 채널 (손님 1 → 방장 → 손님 2 → 방장 → 손님 1, 프레임의 때가 5.5 ms 씩 어긋남), 핑 70 개: 네 홉 280 개가 모두 받은 프레임에 넘어갔다.
  왕복은 가장 긴 것이 2 프레임, 평균 33.3 ms 로 프레임의 때가 정하는 값 그대로다 (두 길 같다). `Flush` 를 빼면 0 / 280, 왕복 6 프레임 (100 ms) 이다: 홉마다 한 프레임이 는다.
- **신뢰 창.** 받는 쪽이 `Pump` 를 부르지 않는 400 ms 동안 신뢰 메시지 32 개가 넘어가고 그 뒤는 `Busy` 다. 깨어난 뒤 100 개가 모두 차례대로 닿기까지 13 ms.
  찬 창이 다음 것을 받기까지 2.9 ms (받는 쪽의 `Pump` 한 번과 보내는 쪽의 `Pump` 한 번).
- **머리.** 소켓으로 나간 묶음은 주인이 넘긴 메시지보다 평균 35–37 바이트 크다 (IP 20 + UDP 8 + 전송과 파이프라인의 머리. 드라이버의 통계로 잰 값이고 스스로 보내는 확인·심박 묶음을 포함한다).
  CatMakja 의 세션에서 메시지 평균 91–142 바이트가 소켓에서 128–178 바이트, 기기 하나가 초당 6.9–14.2 KB 를 보낸다 (60 Hz, 2–4 기기. 표는 `Docs/CatMakja/milestones/M2.md` 의 S3b).
- **흉내 지연.** 시뮬레이터 단계가 잡아 둔 묶음은 그 드라이버가 갱신될 때 (`Pump`·`Flush`) 풀린다: 60 Hz 에서 지연의 눈금이 16.7 ms 라 평균 반 프레임쯤 는다.
  가짜 채널 (가상 시계, 눈금 없음) 과 견주면 가까운 링크에서 되감기가 한 프레임쯤 깊게 나온다.
- **할당.** `Pump`·`Poll`·`Send`·`Flush` 300 프레임에 관리 힙 할당 0.

## 다음 단계가 풀 것

- **배포 빌드에서 직접 UDP 를 막는 자리.** 입구가 `HostLoopback`·`JoinLoopback` 둘뿐이다. 방 서비스 (S5·S6) 가 개발 빌드에서만 이 둘을 부르고,
  배포 빌드에서는 릴레이의 입구만 부른다. 지금은 게임의 어느 런타임 어셈블리도 이 어셈블리를 참조하지 않는다 (CatMakja 의 `NetworkFenceTests` 가 지킨다).
- **열리지 못한 까닭.** `OpenFailure` 는 `TransportChannel` 에만 있다 (인터페이스에는 없다). 방 서비스가 화면에 올린다.
- **IL2CPP 와 기기.** 에디터 (Mono) 에서만 돌려 봤다. 플레이어 빌드에서 전송이 끌고 오는 크기 (Burst 잡), iOS 의 로컬 네트워크 권한이 뜨는지는 S5 에서 본다.
