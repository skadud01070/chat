# WebSocket 기반 채팅 시스템 구현 계획

## 프로젝트 개요
- **목적**: C#, TypeScript, Database 학습용 실시간 채팅 시스템
- **기술 스택**: .NET 8 + SQLite (Dapper) + TypeScript (Vite) + WebSocket
- **현재 상태**: 빈 프로젝트 (doc/tech-1.md만 존재)

## 구현 단계

### Phase 1: 데이터베이스 설계 및 설정

**1.1 SQLite 스키마 생성**
- 파일: `ChatServer/Database/Scripts/InitialSchema.sql`
- 테이블: Users, ChatRooms, RoomMembers, Messages
- Indexes: 성능 최적화용 인덱스 추가

**1.2 Database Infrastructure**
```
ChatServer/Database/
├── ConnectionFactory.cs        - SQLite connection 관리
├── DatabaseInitializer.cs      - DB 초기화 및 스키마 적용
└── Scripts/
    └── InitialSchema.sql       - 테이블 생성 스크립트
```

**핵심 스키마**:
- `Users`: UserId, Username, PasswordHash, Salt, CreatedAt, UpdatedAt, IsActive
- `ChatRooms`: RoomId, RoomName, CreatedBy, CreatedAt, IsActive
- `RoomMembers`: RoomMemberId, RoomId, UserId, JoinedAt, LeftAt, IsActive
- `Messages`: MessageId, RoomId, UserId, Content, SentAt, MessageType

### Phase 2: Backend Core (C# Server)

**2.1 Models 및 DTOs**
```
ChatServer/Models/
├── User.cs, ChatRoom.cs, Message.cs, RoomMember.cs
└── DTOs/
    ├── UserDto.cs, LoginRequest.cs
    ├── CreateRoomRequest.cs, MessageDto.cs
    └── WebSocketMessage.cs
```

**2.2 Repository Layer (Dapper)**
```
ChatServer/Repositories/
├── IUserRepository.cs & UserRepository.cs
├── IChatRoomRepository.cs & ChatRoomRepository.cs
└── IMessageRepository.cs & MessageRepository.cs
```

주요 메서드:
- UserRepository: Create, GetById, GetByUsername, Update, Delete, GetAllActive
- ChatRoomRepository: CreateRoom, GetRoomById, AddMember, RemoveMember, GetRoomMembers
- MessageRepository: SaveMessage, GetMessagesByRoom, GetMessageCount

**2.3 Security Layer**
```
ChatServer/Security/
└── PasswordHasher.cs          - BCrypt 해싱 (BCrypt.Net-Next 사용)
```

**2.4 Service Layer**
```
ChatServer/Services/
├── IAuthService.cs & AuthService.cs              - Register, Login
├── IUserService.cs & UserService.cs              - User 관리
└── IChatRoomService.cs & ChatRoomService.cs      - Room 및 메시지 관리
```

### Phase 3: WebSocket 구현

**3.1 WebSocket Protocol 설계**
```json
{
  "type": "auth|join|leave|message|userList|roomList|error",
  "payload": { /* type별 데이터 */ },
  "timestamp": "ISO8601"
}
```

**3.2 WebSocket 컴포넌트**
```
ChatServer/WebSocket/
├── WebSocketMiddleware.cs      - WebSocket 연결 처리
├── ChatHandler.cs              - 메시지 라우팅 및 비즈니스 로직
├── ChatRoomManager.cs          - In-memory 연결/방 관리
└── ClientConnection.cs         - 개별 클라이언트 상태
```

**핵심 파일: ChatHandler.cs** (C:\00project\2025\chat\ChatServer\WebSocket\ChatHandler.cs)
- HandleConnectionAsync: 연결 lifecycle 관리
- HandleMessageAsync: 메시지 타입별 라우팅
- HandleAuthAsync: 인증 처리
- HandleJoinRoomAsync, HandleLeaveRoomAsync: 방 입장/퇴장
- HandleChatMessageAsync: 채팅 메시지 처리

**핵심 파일: ChatRoomManager.cs** (C:\00project\2025\chat\ChatServer\WebSocket\ChatRoomManager.cs)
- ConcurrentDictionary로 connections 및 rooms 관리
- BroadcastToRoomAsync: 방 멤버에게 메시지 전송
- AddConnection, RemoveConnection: 연결 관리
- JoinRoom, LeaveRoom: 방 membership 관리

**3.3 Program.cs 설정**
- Dependency Injection 설정
- WebSocket middleware 등록
- Database 초기화
- CORS 설정 (Vite dev server용)

### Phase 4: Frontend (TypeScript Client)

**4.1 프로젝트 설정**
```
websocket-chat-client/
├── package.json               - Vite, TypeScript 설정
├── tsconfig.json              - TS compiler 설정
└── vite.config.ts             - Vite build 설정
```

**4.2 Type Definitions**
```
src/types/
├── Message.ts                 - MessageType enum, WebSocketMessage
├── User.ts                    - User interface
└── ChatRoom.ts                - ChatRoom interface
```

**4.3 WebSocket Client Layer**
```
src/client/
├── WebSocketClient.ts         - 연결 관리, 재연결 로직
└── MessageHandler.ts          - 메시지 처리
```

**핵심 파일: WebSocketClient.ts** (C:\00project\2025\chat\websocket-chat-client\src\client\WebSocketClient.ts)
- connect(): WebSocket 연결 및 이벤트 핸들러 설정
- send(): 메시지 전송
- on(): 메시지 타입별 핸들러 등록
- handleReconnect(): 자동 재연결

**4.4 Service Layer**
```
src/services/
├── AuthService.ts             - login, register
├── ChatService.ts             - joinRoom, sendMessage, onMessage
└── UserService.ts             - 사용자 관리
```

**4.5 UI Layer**
```
src/ui/
├── LoginView.ts               - 로그인/회원가입 UI
├── ChatView.ts                - 채팅 메시지 표시 및 입력
├── RoomList.ts                - 채팅방 목록
└── UserList.ts                - 사용자 목록

public/
├── index.html                 - HTML 구조
└── styles.css                 - 스타일링

src/main.ts                    - Application bootstrap
```

### Phase 5: 테스트 및 검증

**5.1 Backend Unit Tests** (xUnit)
```
ChatServer.Tests/
├── Services/AuthServiceTests.cs
├── Security/PasswordHasherTests.cs
└── Repositories/UserRepositoryTests.cs
```

**5.2 Integration Tests**
- WebSocket 연결 및 인증
- 다중 클라이언트 채팅
- 방 입장/퇴장 시나리오

**5.3 테스트 체크리스트**
- [ ] Password BCrypt 해싱 동작
- [ ] User CRUD 작업
- [ ] WebSocket 연결 및 인증
- [ ] 다중 클라이언트 동시 연결
- [ ] Room별 메시지 브로드캐스트
- [ ] 메시지 DB 저장 및 조회
- [ ] Frontend 실시간 메시지 수신

## Critical Files (구현 순서)

### Backend (우선순위 순)
1. `ChatServer/Database/Scripts/InitialSchema.sql` - DB 스키마 정의
2. `ChatServer/Database/ConnectionFactory.cs` - DB 연결 관리
3. `ChatServer/Models/User.cs` - 기본 모델
4. `ChatServer/Repositories/UserRepository.cs` - Dapper 사용 패턴 템플릿
5. `ChatServer/Security/PasswordHasher.cs` - BCrypt 해싱
6. `ChatServer/Services/AuthService.cs` - 인증 로직
7. `ChatServer/WebSocket/ChatRoomManager.cs` - 연결 관리
8. `ChatServer/WebSocket/ChatHandler.cs` - 메시지 라우팅
9. `ChatServer/WebSocket/WebSocketMiddleware.cs` - WebSocket endpoint
10. `ChatServer/Program.cs` - DI 및 앱 설정

### Frontend (우선순위 순)
1. `websocket-chat-client/package.json` - 프로젝트 설정
2. `websocket-chat-client/tsconfig.json` - TS 설정
3. `websocket-chat-client/src/types/Message.ts` - Type 정의
4. `websocket-chat-client/src/client/WebSocketClient.ts` - WebSocket 연결
5. `websocket-chat-client/src/services/AuthService.cs` - 인증
6. `websocket-chat-client/src/services/ChatService.ts` - 채팅
7. `websocket-chat-client/src/ui/LoginView.ts` - 로그인 UI
8. `websocket-chat-client/src/ui/ChatView.ts` - 채팅 UI
9. `websocket-chat-client/public/index.html` - HTML
10. `websocket-chat-client/src/main.ts` - Bootstrap

## 필수 패키지

### Backend (NuGet)
```bash
dotnet add package Dapper
dotnet add package Microsoft.Data.Sqlite
dotnet add package BCrypt.Net-Next
dotnet add package System.Text.Json
```

### Frontend (npm)
```bash
npm install -D typescript vite
```

## 주요 보안 고려사항

1. **Password Security**: BCrypt + Salt (BCrypt.Net-Next)
2. **Input Validation**: Username/Password 길이 및 형식 검증
3. **WebSocket Auth**: 연결 후 10초 내 인증 필수
4. **XSS Prevention**: Frontend에서 textContent 사용 (innerHTML 금지)
5. **Rate Limiting**: 분당 최대 30 메시지 제한
6. **SQL Injection**: Dapper parameterized queries

## 구현 타임라인

### Week 1-2: Database & Backend Core
- Day 1-2: DB 스키마 및 infrastructure
- Day 3-6: Models, Repositories, Security
- Day 7-10: Services
- Day 11-14: Unit tests

### Week 3-4: WebSocket
- Day 15-17: Protocol 및 middleware
- Day 18-23: ChatRoomManager, ChatHandler
- Day 24-28: Integration tests

### Week 5-6: Frontend
- Day 29-35: TypeScript setup 및 services
- Day 36-42: UI 구현 및 E2E 테스트

### Week 7: Integration & Polish
- Day 43-49: 통합 테스트, bug fixes, 문서화

## 잠재적 문제 및 해결책

1. **SQLite Database Locked**: WAL 모드 활성화
2. **WebSocket Timeout**: KeepAliveInterval 30초 설정
3. **Memory Leak**: Disconnect 시 명확한 cleanup
4. **CORS Issues**: Vite dev server origin 허용
5. **Race Condition**: Room join 확인 후 message 허용

## 완료 기준

**Backend**:
- ✅ SQLite DB 생성 및 스키마 적용
- ✅ User CRUD (BCrypt 해싱)
- ✅ WebSocket 인증 flow
- ✅ Chat room 생성/입장/퇴장
- ✅ 실시간 메시지 송수신 및 DB 저장
- ✅ 10+ unit tests 통과

**Frontend**:
- ✅ WebSocket 연결 및 재연결
- ✅ Login/Register UI
- ✅ 실시간 채팅 UI
- ✅ Room list 및 message history

**Integration**:
- ✅ 2+ 사용자 동시 채팅
- ✅ 여러 room 동시 운영
- ✅ Room 멤버만 메시지 수신
- ✅ 서버 재시작 후 데이터 유지
