# Changelog

## [0.3.0] - 2026-11-25
- 타입 안전 이벤트 버스 `EventBus` 추가 (`CatGames.Core.Events`)
- 세이브 시스템 `ISaveable` / `SaveSystem` 추가 (`CatGames.Core.Save`): 섹션별 버전, 원자적 쓰기와 백업, 읽지 못한 파일 보존
- `Services` 요약 주석 수정: 구현이 하나뿐인 순수 C# 서비스는 구체 타입으로 등록한다
- `com.unity.modules.jsonserialize` 의존성 명시

## [0.2.0] - 2026-11-24
- `Services` 서비스 로케이터 추가
- `ISceneFlow` / `SceneFlow` 씬 전환 추가
- `CatLog` 로깅 래퍼 추가
- static 정리 분석기 활성화 (`CatGames.Core.globalconfig`)
- 최소 Unity 버전을 6000.6으로 올림 (static 정리 속성 사용)

## [0.1.1] - 2026-11-24
- 테스트 asmdef를 현재 형식으로 교체 (폐기된 optionalUnityReferences 제거)

## [0.1.0] - 2026-11-24
- 패키지 골격 생성
