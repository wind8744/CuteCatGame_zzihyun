# 네트워크 채널의 계약 (`CatGames.Net.INetChannel`)

`INetChannel` 은 방 하나의 연결이다. 전송 구현 (Unity Transport 의 직접 UDP 와 릴레이) 은 아직 없다. 이 문서는 구현이 지킬 약속과,
그 약속을 정할 때 확인한 Unity Transport 의 사실을 적는다. 약속의 요약은 인터페이스의 주석에도 있다. 쓰는 쪽의 본보기는 CatMakja 의 `NetLink` 다.

## 약속

1. **번호.** `LocalId`, `HostId`, `NetEvent.Peer` 는 `0` 이상 `NetLimits.MaxPeers` (16) 미만이다. 방장이 정한다.
   - 방이 사는 동안 한 기기의 번호는 바뀌지 않는다. 나간 기기의 번호는 `PeerLeft` 를 내보낸 뒤에야 다시 쓴다.
   - `State` 가 `Open` 이 되기 전에는 `LocalId` 와 `HostId` 가 −1 이다. 손님은 방장이 알려 준 뒤에야 제 번호를 안다.
   - 전송의 연결 핸들을 번호로 내놓지 않는다. 쓰는 쪽은 번호를 배열 색인으로 쓴다.
2. **주인은 하나.** 한 채널을 한 주인이 렌더 프레임마다 `Pump` → `Poll` (거짓이 나올 때까지) → `Send` … → `Flush` 의 차례로 부른다.
   - 끌어온 것은 돌려놓을 수 없다. `Poll` 을 부르는 곳이 둘이면 서로의 메시지를 삼킨다.
   - `Pump` 를 부르지 않은 프레임에는 `Poll` 이 새것을 내지 않는다. `Send` 한 것은 `Flush` 때 나간다.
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

못 지키는 것은 신뢰 창이다. `FakeNet` 은 받는 쪽이 `Poll` 할 때 창을 비운다. 진짜 전송은 ack 로 비운다 (아래). 받는 앱이 멈춘 동안의 `Busy` 는
진짜 전송에 붙여 다시 본다.

## Unity Transport 에서 확인한 것

`com.unity.transport` 6.6.0 (에디터 6000.6.3f1 에 든 것) 의 소스와 문서를 읽었다. 경로는 패키지 안의 것이다. 패키지를 프로젝트에 넣은 것은 아니다.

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
| 경로의 MTU 는 연결을 맺을 때 한 번 잰다. 최대 크기는 연결마다 묻고 (`GetMaxSupportedMessageSize`), 다 재기 전에는 `NetworkStateMismatch` 다 | `Runtime/NetworkParams.cs`, `Runtime/NetworkDriver.cs` |
| 릴레이의 연결 유지 틈은 기본 3000 ms 다 | `Runtime/Relay/RelayNetworkParameter.cs` (`k_DefaultConnectionTimeMS`) |

## 구현 (S3b) 이 풀어야 할 것

- **`Pump` 와 `Flush`.** `Pump` 는 `ScheduleUpdate().Complete()` 와 사건 끌어오기, `Flush` 는 `ScheduleFlushSend().Complete()` 에 놓는다. 둘을 한 번의 갱신에 묶으면
  받은 프레임의 답이 다음 프레임에 나가 홉마다 한 프레임이 는다.
- **번호.** 방장이 손님의 연결에 번호를 붙이고 손님에게 알려 주는 첫 인사가 채널 안에 있어야 한다. 그 인사가 끝나야 `State` 가 `Open` 이다.
- **`MaxPayload`.** 연결마다 다르고 맺은 뒤에야 알 수 있으니, 채널은 정해 둔 값 (파이프라인 머리를 뺀 안전한 크기) 을 내고 그보다 작은 연결은 맺지 않는다.
- **끊김의 까닭.** 위 표의 바이트를 `NetLeaveReason` 으로 옮긴다: `ClosedByRemote` → `Closed`, `Timeout` → `TimedOut`, 그 밖 → `Failed`.
- **`DisconnectTimeoutMS` 30 초.** 기본값이면 조용히 죽은 상대를 전송이 30 초 뒤에야 알린다. 쓰는 쪽 (CatMakja 의 세션) 은 제 침묵 한도로 먼저 안다.
- **신뢰 창.** 받는 앱이 멈춘 동안에도 ack 가 가는지, 그때 `Busy` 가 어떻게 보이는지는 진짜 전송에서 잰다.
