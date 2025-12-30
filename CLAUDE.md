# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

WebSocket 기반 실시간 채팅 애플리케이션으로, C# ASP.NET Core 백엔드 서버와 TypeScript/Vite 프론트엔드 클라이언트로 구성됩니다.

### 기술 스택
- **Backend**: ASP.NET Core 8.0 (WebSocket), SQLite, Dapper ORM, BCrypt, Serilog
- **Frontend**: TypeScript, Vite, Vanilla JS (프레임워크 미사용), Vitest
- **Database**: SQLite (chat.db)

## 빌드 및 실행

### 백엔드 서버
```bash
# ChatServer 디렉토리에서
dotnet build
dotnet run

# 또는 솔루션 루트에서
dotnet build Chat.sln
dotnet run --project ChatServer/ChatServer.csproj
```

서버는 `http://localhost:5000`에서 실행되며, WebSocket은 `/ws` 엔드포인트에서 수신합니다.

### 프론트엔드 클라이언트
```bash
# websocket-chat-client 디렉토리에서
npm install
npm run dev              # 개발 서버 실행 (Vite)
npm run build            # 프로덕션 빌드 (TypeScript 컴파일 + Vite 빌드)
npm run preview          # 빌드 결과 미리보기
npm run test             # Vitest 테스트 실행
npm run test:ui          # Vitest UI 모드로 테스트 실행
npm run test:coverage    # 테스트 커버리지 확인
```

클라이언트는 기본적으로 `http://localhost:5173`에서 실행됩니다.

### 동시 개발 워크플로우
일반적인 개발 시나리오:
1. 터미널 1: `cd ChatServer && dotnet run` (백엔드 서버)
2. 터미널 2: `cd websocket-chat-client && npm run dev` (프론트엔드)
3. 브라우저에서 `http://localhost:5173` 접속

## 핵심 아키텍처

### WebSocket 통신 프로토콜

모든 메시지는 JSON 형식으로 전송되며 다음 구조를 따릅니다:
```json
{
  "type": "MESSAGE_TYPE",
  "payload": { /* 타입별 데이터 */ }
}
```

**지원되는 메시지 타입** (서버/클라이언트 공통):
- 인증: `LOGIN`, `LOGIN_SUCCESS`, `REGISTER`, `REGISTER_SUCCESS`
- 방 관리: `CREATE_ROOM`, `ROOM_CREATED`, `GET_ROOMS`, `ROOMS_LIST`
- 방 입장: `JOIN_ROOM`, `JOIN_SUCCESS`
- 메시지: `SEND_MESSAGE`, `NEW_MESSAGE`, `RECENT_MESSAGES`
- 사용자: `GET_USERS`, `USERS_LIST`, `GET_LOGIN_USERS`, `LOGIN_USERS_LIST`
- 에러: `ERROR`

**중요**: 서버(`ChatServer/Models/Enums/MessageType.cs`)와 클라이언트(`websocket-chat-client/src/types/models.ts`)의 MessageType은 동기화되어야 합니다.

### 서버 계층 구조

**의존성 흐름**: Program.cs → Services → Repositories → Database

1. **Database Layer** (`Database/`):
   - `ConnectionFactory`: SQLite 연결 생성 (Singleton)
   - `DatabaseInitializer`: DB 테이블 초기화 및 스키마 관리 (Singleton)

2. **Repository Layer** (`Repositories/`):
   - Dapper를 사용한 데이터 액세스
   - 각 엔티티별 CRUD 작업 담당 (UserRepository, ChatRoomRepository, MessageRepository)
   - 모든 메서드는 비동기(`async/await`)
   - **Scoped** 수명 주기로 등록됨

3. **Service Layer** (`Services/`):
   - `AuthService`: 로그인/회원가입 로직, BCrypt 해싱 (**Scoped**)
   - `ValidationService`: 입력값 검증 로직 (**Scoped**)
   - `ChatRoomManager`: 메모리 내 활성 채팅방 및 WebSocket 연결 관리 (**Singleton**)
     - `ConcurrentDictionary` 사용으로 멀티스레드 안전성 확보
     - WebSocket 연결과 사용자 매핑 관리
     - 서버 재시작 시 DB에서 방 목록 재로드 (`LoadRoomsAsync`)

4. **WebSocket Layer** (`WebSocket/`):
   - `WebSocketMiddleware`: WebSocket 연결 수락 및 메시지 루프 관리
   - `ChatHandler`: 메시지 타입별 비즈니스 로직 라우팅 (**Scoped**)

### 서비스 수명 주기 (Program.cs)

```csharp
// Database - Singleton
builder.Services.AddSingleton<ConnectionFactory>();
builder.Services.AddSingleton<DatabaseInitializer>();

// Repositories - Scoped
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();

// Services - Scoped (상태 관리 제외)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IValidationService, ValidationService>();

// 상태 관리 서비스 - Singleton
builder.Services.AddSingleton<ChatRoomManager>();
builder.Services.AddScoped<ChatHandler>();
```

**중요 변경사항**: 이전 버전에서는 대부분 Singleton이었으나, 현재는 상태 관리가 필요한 `ChatRoomManager`만 Singleton이고 나머지는 Scoped로 변경되었습니다. 이는 요청별 격리와 스레드 안전성을 개선합니다.

### 클라이언트 아키텍처

프로젝트는 Vanilla TypeScript로 작성되었으며, 다음과 같은 구조를 따릅니다:

**주요 디렉토리**:
- `src/client/`: WebSocketClient 클래스 (서버 통신)
- `src/state/`: AppState (전역 상태 관리, Singleton 패턴)
- `src/ui/`: UI 컴포넌트 및 라우터
- `src/utils/`: ErrorHandler, EventEmitter 등 유틸리티
- `src/types/`: TypeScript 타입 정의

**WebSocketClient** (`src/client/WebSocketClient.ts`):
- 서버와의 WebSocket 연결 관리
- 자동 재연결 로직 포함 (3초 간격)
- 재연결 시 자동 로그인 및 방 재입장 지원
- EventEmitter 상속으로 이벤트 기반 통신
- AppState와 통합되어 상태 자동 업데이트

**AppState** (`src/state/AppState.ts`):
- Singleton 패턴으로 전역 상태 관리
- Observable 패턴으로 UI 자동 업데이트
- 현재 사용자, 방, 메시지, 연결 상태 등 관리

**라우터** (`src/ui/router/Router.ts`):
- 세 가지 뷰: 인증(Auth), 로비(Lobby), 채팅(Chat)
- 상태 변화에 따른 자동 뷰 전환

## 데이터베이스 스키마

**Users 테이블**:
```sql
UserId INTEGER PRIMARY KEY AUTOINCREMENT
Username TEXT UNIQUE NOT NULL
PasswordHash TEXT NOT NULL
CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
```

**ChatRooms 테이블**:
```sql
RoomId INTEGER PRIMARY KEY AUTOINCREMENT
Name TEXT UNIQUE NOT NULL
CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
```

**Messages 테이블**:
```sql
MessageId INTEGER PRIMARY KEY AUTOINCREMENT
RoomId INTEGER (FK → ChatRooms)
UserId INTEGER (FK → Users)
Content TEXT NOT NULL
SentAt TEXT DEFAULT CURRENT_TIMESTAMP
```

DB 파일 위치: `ChatServer/bin/Debug/net8.0/chat.db`

## 로깅

Serilog를 사용하며 두 곳에 로그 출력:
- Console (실시간 모니터링)
- File (`ChatServer/logs/log-YYYYMMDD.txt`, 일별 롤링)

로깅 설정: `ChatServer/Utilities/AppLogger.cs`

## 주요 고려사항

### 보안
- 비밀번호는 BCrypt로 해싱 저장
- 현재 HTTP/WS만 지원 (HTTPS/WSS 미구현)
- 토큰 기반 인증 미구현 (세션 관리 없음)
- 클라이언트에서 평문 비밀번호를 WebSocket으로 전송

### 상태 관리
- `ChatRoomManager`가 메모리에 활성 채팅방과 WebSocket 연결 유지
- 서버 재시작 시 활성 연결은 모두 소실되나, DB에서 방 목록은 자동 복구 (`LoadRoomsAsync`)
- 클라이언트 재연결 시 자동으로 이전 상태 복구 시도 (로그인 및 방 재입장)

### 멀티스레드
- `ConcurrentDictionary` 사용으로 기본적인 스레드 안전성 확보
- 일부 컬렉션 수정 시 `lock` 사용 (`ChatRoomManager.JoinRoom`)
- Repository는 Scoped로 등록되어 요청별로 독립적인 인스턴스 사용
- Dapper 연결은 `using`으로 매 요청마다 생성/해제

### 클라이언트 재연결 메커니즘
`WebSocketClient`는 연결 끊김 시 자동으로 다음을 수행합니다:
1. 3초 후 재연결 시도
2. 연결 성공 시 저장된 credentials로 자동 로그인
3. 로그인 성공 시 이전에 있던 방에 자동 재입장
4. 재입장 성공 시 최근 메시지 자동 로드

## 알려진 제약사항

1. **프레임워크 미사용**: 클라이언트가 React/Vue 등 프레임워크 없이 Vanilla TypeScript 사용
2. **타입 안정성**: WebSocket payload에 `any` 타입 사용 (구조화 필요)
3. **에러 핸들링**: 포괄적인 `catch (Exception ex)` 블록 사용, 세부 예외 처리 부족
4. **환경 분리**: 개발/프로덕션 환경 설정 분리 없음 (appsettings.json 단일 파일)
5. **테스트**: 백엔드 단위 테스트 부재 (프론트엔드만 Vitest 설정됨)
6. **보안**: 평문 비밀번호 전송, HTTPS/WSS 미지원

## 개발 시 주의사항

### MessageType 동기화
새로운 메시지 타입 추가 시 반드시 두 파일을 함께 수정:
- `ChatServer/Models/Enums/MessageType.cs` (C# enum)
- `websocket-chat-client/src/types/models.ts` (TypeScript const object)

### Options Pattern
서버 설정은 `appsettings.json`에서 관리되며 Options Pattern으로 주입:
- `WebSocketOptions`: KeepAliveInterval 등 WebSocket 설정
- `ChatOptions`: MaxRecentMessages 등 채팅 관련 설정

설정 변경 시 `ChatServer/Models/Options/` 폴더의 클래스도 함께 수정 필요.

### 상태 관리 서비스 수정 시
`ChatRoomManager`는 Singleton이므로 상태 공유에 주의:
- Thread-safe 컬렉션 사용 (`ConcurrentDictionary`)
- 복잡한 상태 변경 시 `lock` 사용
- 서버 재시작 시 `LoadRoomsAsync`로 DB에서 복구
