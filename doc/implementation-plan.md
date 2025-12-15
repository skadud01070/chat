# 개발 계획서 (Optimized Development Plan)

사용자께서 제공해주신 `doc/implementation-plan.md`의 상세한 구조를 기반으로, **빠른 프로토타이핑(MVP)**과 **디버깅 용이성**을 강화한 최적화된 계획입니다.

## 1. 비교 및 개선 방향 (Comparison & Improvements)

| 항목 | 기존 계획 (`doc/implementation-plan.md`) | **제안하는 개선 방향** |
| :--- | :--- | :--- |
| **일정** | 7주 (순차적 개발) | **2주 (Agile/MVP 중심)**. 핵심 기능(통신)을 먼저 뚫고 살을 붙이는 방식. |
| **접근법** | DB -> Backend -> Frontend 순차 진행 | **Walking Skeleton**. DB-Backend-Frontend가 연결된 최소 기능을 먼저 구현. |
| **디버깅** | 언급 없음 | **Serilog 도입**. WebSocket은 디버깅이 어려우므로 구조화된 로깅 필수. |
| **설정** | 언급 없음 | **appsettings.json / .env**. DB 연결 문자열 및 보안 설정 분리. |
| **구조** | 매우 상세함 (우수함) | 기존의 상세한 구조를 그대로 채택하되, **복잡도는 단계적으로 증가**시킴. |

---

## 2. 아키텍처 및 파일 구조 (Architecture)

`doc/implementation-plan.md`의 구조를 따르되, **Logging**과 **Configuration**을 추가합니다.

### Backend (C# / .NET 8)
```
ChatServer/
├── Database/
│   ├── ConnectionFactory.cs
│   └── Scripts/InitialSchema.sql
├── Models/
│   └── (User, ChatRoom, Message 등)
├── Repositories/
│   └── (Dapper 구현체)
├── Services/
│   └── (Auth, Chat 비즈니스 로직)
├── WebSocket/
│   ├── WebSocketMiddleware.cs
│   ├── ChatHandler.cs
│   └── ChatRoomManager.cs
├── Utilities/                <-- [NEW]
│   └── AppLogger.cs          (Serilog 설정)
├── appsettings.json          <-- [NEW] (DB Connection String)
└── Program.cs
```

### Frontend (TypeScript / Vite)
```
websocket-chat-client/
├── src/
│   ├── client/
│   │   └── WebSocketClient.ts
│   ├── services/
│   ├── ui/
│   └── main.ts
├── .env                      <-- [NEW] (Server URL)
└── index.html
```

## 3. 데이터베이스 스키마 (SQLite)

기존 계획의 스키마를 그대로 사용합니다.

- **Users**: `UserId`, `Username`, `PasswordHash`, `CreatedAt`
- **ChatRooms**: `RoomId`, `RoomName`, `CreatedAt`
- **RoomMembers**: `RoomId`, `UserId`, `JoinedAt`
- **Messages**: `MessageId`, `RoomId`, `UserId`, `Content`, `SentAt`

## 4. 단계별 구현 계획 (Accelerated Timeline)

**목표: 2주 안에 핵심 기능 완료**

### Phase 1: Walking Skeleton (Day 1-2)
**목표**: "DB 없이"라도 클라이언트와 서버가 메시지를 주고받는 것 확인.
1.  **Backend**: .NET Console 프로젝트 생성 및 `WebSocketMiddleware` 구현 (Echo Server).
2.  **Frontend**: Vite 프로젝트 생성 및 `WebSocketClient`로 서버 연결 및 메시지 송수신 확인.
3.  **Logging**: Serilog 설정하여 연결/해제 로그 확인.

### Phase 2: Database & Auth (Day 3-5)
**목표**: 사용자 등록/로그인 및 DB 연동.
1.  **DB**: SQLite 설정, Dapper 설치, `Users` 테이블 생성.
2.  **Backend**: `UserRepository`, `AuthService` 구현 (BCrypt).
3.  **Protocol**: 로그인 프로토콜 정의 (`{ type: "LOGIN", payload: ... }`).
4.  **Frontend**: 로그인 UI 및 인증 흐름 구현.

### Phase 3: Chat Core (Day 6-9)
**목표**: 채팅방 생성 및 실시간 대화.
1.  **DB**: `ChatRooms`, `Messages` 테이블 생성.
2.  **Backend**: `ChatRoomManager` (In-Memory + DB Sync), `ChatHandler` 라우팅 구현.
3.  **Frontend**: 채팅방 목록, 입장, 메시지 전송 UI 구현.
4.  **Feature**: 브로드캐스팅 로직 (같은 방 사람들에게만 전송).

### Phase 4: Polish & Refactor (Day 10-14)
**목표**: 안정성 확보 및 코드 정리.
1.  **Reliability**:
    - **Heartbeat**: 서버-클라이언트 간 주기적 Ping/Pong으로 연결 상태 확인.
    - **Reconnection**: 연결 끊김 시 지수 백오프(Exponential Backoff)로 자동 재연결.
    - **Error Handling**: 글로벌 예외 처리기 및 명확한 에러 메시지 응답.
2.  **Configuration**:
    - **Backend**: `appsettings.json`으로 DB 연결 문자열 등 설정 분리.
    - **Frontend**: `.env`로 WebSocket 서버 URL 관리.
3.  **Refactoring**:
    - 비즈니스 로직을 Controller/Handler에서 Service Layer로 분리.
    - 코드 주석 및 문서화.

## 5. 핵심 기술 스택 (Confirmed)
- **Backend**: .NET 8, **Dapper**, **Serilog**, System.Net.WebSockets
- **Frontend**: TypeScript, Vite
- **Database**: SQLite
