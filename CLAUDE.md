3# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

WebSocket 기반 실시간 채팅 애플리케이션으로, C# ASP.NET Core 백엔드 서버와 TypeScript/Vite 프론트엔드 클라이언트로 구성됩니다.

### 기술 스택
- **Backend**: ASP.NET Core 8.0 (WebSocket), SQLite, Dapper ORM, BCrypt, Serilog
- **Frontend**: TypeScript, Vite, Vanilla JS (프레임워크 미사용)
- **Database**: SQLite (chat.db)

## 프로젝트 구조

```
chat/
├── ChatServer/                 # C# 백엔드 서버
│   ├── Database/              # DB 연결 및 초기화
│   ├── Models/                # 데이터 모델 (User, ChatRoom, Message)
│   ├── Repositories/          # 데이터 액세스 계층 (Dapper 기반)
│   ├── Services/              # 비즈니스 로직 (AuthService, ChatRoomManager)
│   ├── WebSocket/             # WebSocket 핸들러 및 미들웨어
│   ├── Utilities/             # 로깅 설정 (AppLogger)
│   ├── Program.cs             # 진입점 및 DI 설정
│   └── appsettings.json       # 설정 파일
│
└── websocket-chat-client/     # TypeScript 프론트엔드
    ├── src/
    │   ├── client/            # WebSocketClient 클래스
    │   ├── main.ts            # UI 구성 및 이벤트 핸들러
    │   └── style.css          # 스타일
    └── package.json
```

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
npm run dev      # 개발 서버 실행 (Vite)
npm run build    # 프로덕션 빌드
npm run preview  # 빌드 결과 미리보기
```

클라이언트는 기본적으로 `http://localhost:5173`에서 실행됩니다.

## 핵심 아키텍처

### WebSocket 통신 프로토콜

모든 메시지는 JSON 형식으로 전송되며 다음 구조를 따릅니다:
```json
{
  "type": "MESSAGE_TYPE",
  "payload": { /* 타입별 데이터 */ }
}
```

**지원되는 메시지 타입**:
- `LOGIN`: 로그인 요청
- `REGISTER`: 회원가입 요청
- `CREATE_ROOM`: 채팅방 생성
- `JOIN_ROOM`: 채팅방 입장
- `SEND_MESSAGE`: 메시지 전송
- `LOGIN_SUCCESS`: 로그인 성공 응답
- `REGISTER_SUCCESS`: 회원가입 성공 응답
- `ROOM_CREATED`: 방 생성 완료 응답
- `JOIN_SUCCESS`: 방 입장 완료 응답
- `NEW_MESSAGE`: 새 메시지 브로드캐스트
- `RECENT_MESSAGES`: 최근 메시지 목록 전송
- `ERROR`: 에러 메시지

### 서버 계층 구조

**의존성 흐름**: Program.cs → Services → Repositories → Database

1. **Database Layer** (`Database/`):
   - `ConnectionFactory`: SQLite 연결 생성
   - `DatabaseInitializer`: DB 테이블 초기화 및 스키마 관리

2. **Repository Layer** (`Repositories/`):
   - Dapper를 사용한 데이터 액세스
   - 각 엔티티별 CRUD 작업 담당
   - 모든 메서드는 비동기(`async/await`)

3. **Service Layer** (`Services/`):
   - `AuthService`: 로그인/회원가입 로직, BCrypt 해싱
   - `ChatRoomManager`: 메모리 내 활성 채팅방 및 WebSocket 연결 관리
     - `ConcurrentDictionary` 사용으로 멀티스레드 안전성 확보
     - WebSocket 연결과 사용자 매핑 관리

4. **WebSocket Layer** (`WebSocket/`):
   - `WebSocketMiddleware`: WebSocket 연결 수락 및 메시지 루프 관리
   - `ChatHandler`: 메시지 타입별 비즈니스 로직 라우팅

### 서비스 수명 주기

`Program.cs`에서 모든 서비스가 `Singleton`으로 등록됩니다:
```csharp
builder.Services.AddSingleton<ConnectionFactory>();
builder.Services.AddSingleton<UserRepository>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<ChatRoomManager>();
builder.Services.AddSingleton<ChatHandler>();
```

**중요**: 현재 모든 서비스가 Singleton이므로 상태 공유 시 스레드 안전성에 주의해야 합니다.

### 클라이언트 아키텍처

**WebSocketClient** (`src/client/WebSocketClient.ts`):
- 서버와의 WebSocket 연결 관리
- 자동 재연결 로직 포함 (3초 간격)
- 재연결 시 자동 로그인 및 방 재입장 지원
- 콜백 기반 이벤트 처리 (`onLoginSuccess`, `onNewMessage` 등)

**UI 관리** (`src/main.ts`):
- Vanilla JavaScript로 DOM 직접 조작
- 세 가지 섹션: 인증, 로비, 채팅
- 인라인 스타일 사용 (CSS 클래스 미사용)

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

## 로깅

Serilog를 사용하며 두 곳에 로그 출력:
- Console (실시간 모니터링)
- File (`logs/log-YYYYMMDD.txt`, 일별 롤링)

로깅 설정: `ChatServer/Utilities/AppLogger.cs`

## 주요 고려사항

### 보안
- 비밀번호는 BCrypt로 해싱 저장
- 현재 HTTP/WS만 지원 (HTTPS/WSS 미구현)
- 토큰 기반 인증 미구현 (세션 관리 없음)
- 클라이언트에서 평문 비밀번호를 WebSocket으로 전송

### 상태 관리
- `ChatRoomManager`가 메모리에 활성 채팅방과 WebSocket 연결 유지
- 서버 재시작 시 활성 연결은 모두 소실 (DB는 유지)
- 클라이언트 재연결 시 자동으로 이전 상태 복구 시도

### 멀티스레드
- `ConcurrentDictionary` 사용으로 기본적인 스레드 안전성 확보
- 일부 컬렉션 수정 시 `lock` 사용 (`ChatRoomManager.JoinRoom`)
- Repository는 Singleton이지만 Dapper 연결은 `using`으로 매 요청마다 생성/해제

## 알려진 제약사항

1. **네임스페이스 주석**: 코드 전체에 네임스페이스 설명 주석이 과도하게 포함됨
2. **프레임워크 미사용**: 클라이언트가 React/Vue 등 프레임워크 없이 Vanilla JS 사용
3. **타입 안정성**: 클라이언트 콜백에 `any` 타입 다수 사용
4. **에러 핸들링**: 포괄적인 `catch (Exception ex)` 블록 사용, 세부 예외 처리 부족
5. **Validation**: 입력값 검증이 기본적인 `IsNullOrEmpty` 수준
6. **환경 분리**: 개발/프로덕션 환경 설정 분리 없음
7. **테스트**: 단위 테스트 및 통합 테스트 부재
