# 시스템 아키텍처 가이드

본 문서는 채팅 애플리케이션의 전체적인 구조와 설계 원칙을 설명합니다.

## 1. 전체 시스템 구조

애플리케이션은 클라이언트-서버 모델을 따르며, 실시간 통신을 위해 WebSocket 프로토콜을 사용합니다.

```mermaid
graph LR
    Client[TypeScript Client] <-->|WebSocket| Server[ASP.NET Core Server]
    Server <--> DB[(SQLite)]
```

## 2. Backend 아키텍처 (ChatServer)

백엔드는 계층화된 아키텍처(Layered Architecture)를 따르며, 의존성 주입(DI)을 통해 각 계층 간의 결합도를 낮췄습니다.

### 계층 구조
- **WebSocket Layer**: 클라이언트의 연결을 관리하고 메시지를 수신/송신합니다. (`WebSocketMiddleware`, `ChatHandler`)
- **Service Layer**: 비즈니스 로직을 처리합니다. (`AuthService`, `ChatRoomManager`, `ValidationService`)
- **Repository Layer**: 데이터베이스에 직접 접근합니다. (`UserRepository`, `ChatRoomRepository`, `MessageRepository`)
- **Data Layer**: SQLite 데이터베이스와 연결을 관리합니다. (`ConnectionFactory`)

### 주요 설계 특징
- **Singleton ChatRoomManager**: 서버 메모리 상에서 활성 연결과 방 정보를 관리하기 위해 싱글톤으로 운영됩니다.
- **Options Pattern**: 서버 설정을 강타입 클래스로 관리하여 타입 안정성을 확보했습니다.
- **Performance**: `ArrayPool`을 사용한 버퍼 관리와 N+1 쿼리 최적화가 적용되어 있습니다.

## 3. Frontend 아키텍처 (websocket-chat-client)

프론트엔드는 컴포넌트 기반 아키텍처와 중앙 집중식 상태 관리를 결합한 구조입니다.

### 주요 구성 요소
- **AppState (Singleton)**: 애플리케이션의 유일한 상태 저장소입니다. 상태 변경 시 이벤트를 발생시켜 UI를 갱신합니다.
- **WebSocketClient**: 서버와의 통신을 전담하며, 자동 재연결 로직을 포함합니다.
- **ChatUI & Router**: 전체적인 화면 전환과 라우팅을 조율합니다.
- **Components**: 각 기능별로 분리된 UI 단위입니다. (AuthForm, Lobby, ChatRoom 등)

### 데이터 흐름 (Unidirectional Data Flow)
1. **Action**: 사용자가 버튼을 클릭하거나 메시지를 입력합니다.
2. **Client Request**: `WebSocketClient`가 서버로 요청을 보냅니다.
3. **State Update**: 서버로부터 응답을 받으면 `AppState`를 업데이트합니다.
4. **UI Render**: `AppState`의 이벤트를 구독 중인 컴포넌트들이 변경된 상태를 화면에 반영합니다.

## 4. 통신 프로토콜 (WebSocket Message)

모든 메시지는 JSON 형식을 사용하며, `type`과 `payload` 필드를 가집니다.

```json
{
  "type": "SEND_MESSAGE",
  "payload": {
    "roomId": 1,
    "content": "안녕하세요!"
  }
}
```

### 주요 메시지 타입
- `LOGIN`, `LOGIN_SUCCESS`
- `CREATE_ROOM`, `ROOM_CREATED`
- `JOIN_ROOM`, `JOIN_SUCCESS`
- `SEND_MESSAGE`, `NEW_MESSAGE`
- `ERROR`

## 5. 보안 및 유효성 검사

- **비밀번호**: 서버 저장 시 `BCrypt`를 사용하여 해싱 처리합니다.
- **입력값 검증**: 클라이언트와 서버 양측에서 동일한 규칙으로 유효성 검사를 수행합니다. (`Validator.ts` & `ValidationService.cs`)
- **XSS 방지**: 클라이언트 렌더링 시 `textContent`를 사용하여 스크립트 주입을 방지합니다.
