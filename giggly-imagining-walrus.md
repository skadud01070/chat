# WebSocket 채팅 애플리케이션 종합 리팩토링 계획

## 프로젝트 개요
- **Frontend**: TypeScript, Vite, Vanilla JS
- **Backend**: C# ASP.NET Core 8.0, SQLite, Dapper
- **목적**: 학습 중심의 종합 리팩토링 (모든 Priority 1-4 포함)
- **접근 방식**: 단계별 점진적 개선, 각 단계마다 동작하는 상태 유지

---

## Phase 1: 타입 안정성 및 인터페이스 기반 구조 (Priority 1)

### 학습 목표
- TypeScript 타입 시스템 활용
- C# 인터페이스 기반 설계 (DI, 테스트 가능성)
- DTO(Data Transfer Object) 패턴

### Frontend 작업

#### 1.1 타입 정의 파일 생성
**파일**: `websocket-chat-client/src/types/models.ts` (신규)

```typescript
// User, Room, Message 인터페이스 정의
export interface User {
  UserId: number;
  Username: string;
  CreatedAt?: string;
}

export interface Room {
  RoomId: number;
  Name: string;
  ParticipantCount: number;
  Participants?: string[];
}

export interface Message {
  MessageId?: number;
  Username: string;
  Content: string;
  SentAt?: string;
}

export enum MessageType {
  LOGIN = 'LOGIN',
  LOGIN_SUCCESS = 'LOGIN_SUCCESS',
  REGISTER = 'REGISTER',
  REGISTER_SUCCESS = 'REGISTER_SUCCESS',
  CREATE_ROOM = 'CREATE_ROOM',
  ROOM_CREATED = 'ROOM_CREATED',
  JOIN_ROOM = 'JOIN_ROOM',
  JOIN_SUCCESS = 'JOIN_SUCCESS',
  SEND_MESSAGE = 'SEND_MESSAGE',
  NEW_MESSAGE = 'NEW_MESSAGE',
  RECENT_MESSAGES = 'RECENT_MESSAGES',
  GET_ROOMS = 'GET_ROOMS',
  ROOMS_LIST = 'ROOMS_LIST',
  GET_USERS = 'GET_USERS',
  USERS_LIST = 'USERS_LIST',
  ERROR = 'ERROR'
}

export interface WebSocketMessage {
  type: MessageType;
  payload: any; // Phase 2에서 구체화
}
```

#### 1.2 WebSocketClient 타입 적용
**파일**: `websocket-chat-client/src/client/WebSocketClient.ts`

- 모든 `any` 타입을 구체적 인터페이스로 교체
- 콜백 함수 시그니처에 타입 적용
- 메시지 타입을 enum으로 변경

```typescript
// 변경 전
public onRoomCreated: ((room: any) => void) | null = null;

// 변경 후
public onRoomCreated: ((room: Room) => void) | null = null;
```

### Backend 작업

#### 1.3 DTO 클래스 생성
**파일**: `ChatServer/Models/DTOs/` (신규 디렉토리)

- `MessageDto.cs`: 메시지 응답 DTO
- `RoomDto.cs`: 방 정보 DTO
- `UserDto.cs`: 사용자 정보 DTO
- `WebSocketMessageDto.cs`: WebSocket 메시지 구조

```csharp
// MessageDto.cs
public class MessageDto
{
    public int MessageId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
```

#### 1.4 Repository 인터페이스 생성
**파일**: `ChatServer/Repositories/Interfaces/` (신규 디렉토리)

```csharp
// IUserRepository.cs
public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByUserIdAsync(int userId);
    Task<int> CreateUserAsync(User user);
}

// IChatRoomRepository.cs
public interface IChatRoomRepository
{
    Task<int> CreateRoomAsync(ChatRoom room);
    Task<ChatRoom?> GetByRoomIdAsync(int roomId);
    Task<IEnumerable<ChatRoom>> GetAllRoomsAsync();
}

// IMessageRepository.cs
public interface IMessageRepository
{
    Task<int> AddMessageAsync(Message message);
    Task<IEnumerable<MessageDto>> GetRecentMessagesAsync(int roomId, int count = 50);
}
```

**파일 수정**:
- `ChatServer/Repositories/UserRepository.cs` - 인터페이스 구현
- `ChatServer/Repositories/ChatRoomRepository.cs` - 인터페이스 구현
- `ChatServer/Repositories/MessageRepository.cs` - 인터페이스 구현, `dynamic` → `MessageDto`

#### 1.5 Service 인터페이스 생성
**파일**: `ChatServer/Services/Interfaces/IAuthService.cs` (신규)

```csharp
public interface IAuthService
{
    Task<User?> LoginAsync(string username, string password);
    Task<User?> RegisterAsync(string username, string password);
}
```

**파일 수정**: `ChatServer/Services/AuthService.cs` - 인터페이스 구현

---

## Phase 2: Critical 버그 수정 (Priority 1)

### 학습 목표
- ASP.NET Core Service Lifetime 이해 (Singleton, Scoped, Transient)
- 비동기 프로그래밍 베스트 프랙티스 (async/await, 데드락 방지)
- Race Condition 및 동시성 제어

### Backend 작업

#### 2.1 Service Lifetime 수정
**파일**: `ChatServer/Program.cs`

```csharp
// 변경 전
builder.Services.AddSingleton<UserRepository>();
builder.Services.AddSingleton<ChatRoomRepository>();
builder.Services.AddSingleton<MessageRepository>();
builder.Services.AddSingleton<AuthService>();

// 변경 후
builder.Services.AddSingleton<ConnectionFactory>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<ChatRoomManager>(); // 상태 관리가 필요하므로 유지
builder.Services.AddSingleton<ChatHandler>();
```

**이유**: Repository는 매 요청마다 새 DB 연결을 생성하므로 Scoped가 적합

#### 2.2 비동기 블로킹 호출 제거
**파일**: `ChatServer/Program.cs` (61번째 줄)

```csharp
// 변경 전
chatRoomManager.LoadRoomsAsync().Wait();

// 변경 후
await chatRoomManager.LoadRoomsAsync();
```

**파일 전체 구조 변경**: `Program.cs`의 top-level statements를 async Main으로 감싸기

```csharp
// 변경 전
var app = builder.Build();

// 변경 후
var app = builder.Build();

// 앱 시작 전 비동기 초기화
using (var scope = app.Services.CreateScope())
{
    var chatRoomManager = scope.ServiceProvider.GetRequiredService<ChatRoomManager>();
    await chatRoomManager.LoadRoomsAsync();
}
```

#### 2.3 Race Condition 수정
**파일**: `ChatServer/WebSocket/ChatHandler.cs` (120-125번째 줄)

```csharp
// 변경 전
if (_connectedUsers.ContainsKey(username))
{
    await SendMessageAsync(webSocket, "ERROR", "Duplicate login detected...");
    return;
}
_connectedUsers[username] = webSocket;

// 변경 후
if (!_connectedUsers.TryAdd(username, webSocket))
{
    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Duplicate login detected...");
    return;
}
```

**이유**: `TryAdd`는 atomic 연산으로 동시 로그인 시도 시 race condition 방지

### Frontend 작업

#### 2.4 any 타입 제거
**파일**: `websocket-chat-client/src/client/WebSocketClient.ts`

Phase 1에서 정의한 인터페이스를 모든 콜백에 적용:

```typescript
// 모든 콜백을 구체적 타입으로 변경
public onLoginSuccess: ((username: string) => void) | null = null;
public onRoomCreated: ((room: Room) => void) | null = null;
public onJoinSuccess: ((roomId: number) => void) | null = null;
public onNewMessage: ((message: { username: string; content: string }) => void) | null = null;
public onRecentMessages: ((messages: Message[]) => void) | null = null;
public onRoomsList: ((rooms: Room[]) => void) | null = null;
public onUsersList: ((users: User[]) => void) | null = null;
```

---

## Phase 3: 아키텍처 리팩토링 - 관심사 분리 (Priority 1-2)

### 학습 목표
- Single Responsibility Principle (SRP)
- Component 분리 및 모듈화
- EventEmitter 패턴
- 코드 중복 제거 (DRY 원칙)

### Frontend 작업

#### 3.1 EventEmitter 패턴 도입
**파일**: `websocket-chat-client/src/utils/EventEmitter.ts` (신규)

```typescript
export class EventEmitter<EventMap> {
  private listeners: Map<keyof EventMap, Set<Function>> = new Map();

  on<K extends keyof EventMap>(event: K, listener: (data: EventMap[K]) => void): void {
    if (!this.listeners.has(event)) {
      this.listeners.set(event, new Set());
    }
    this.listeners.get(event)!.add(listener);
  }

  off<K extends keyof EventMap>(event: K, listener: (data: EventMap[K]) => void): void {
    this.listeners.get(event)?.delete(listener);
  }

  emit<K extends keyof EventMap>(event: K, data: EventMap[K]): void {
    this.listeners.get(event)?.forEach(listener => listener(data));
  }
}
```

#### 3.2 WebSocketClient 리팩토링
**파일**: `websocket-chat-client/src/client/WebSocketClient.ts`

```typescript
// 콜백 패턴 제거, EventEmitter로 교체
interface WebSocketEvents {
  loginSuccess: string;
  roomCreated: Room;
  joinSuccess: number;
  newMessage: { username: string; content: string };
  recentMessages: Message[];
  roomsList: Room[];
  usersList: User[];
  error: string;
  connectionLost: void;
}

export class WebSocketClient extends EventEmitter<WebSocketEvents> {
  // public onLoginSuccess 등 모두 제거
  // 대신: this.emit('loginSuccess', username);
}
```

#### 3.3 ChatUI 컴포넌트 분리
**신규 파일들**:

1. `websocket-chat-client/src/ui/components/AuthForm.ts`
   - 로그인/회원가입 폼 관리
   - 입력 validation
   - 이벤트 핸들러

2. `websocket-chat-client/src/ui/components/Lobby.ts`
   - 로비 화면 전체 관리
   - RoomList, UserList 포함

3. `websocket-chat-client/src/ui/components/RoomList.ts`
   - 방 목록 표시
   - 방 생성/입장 UI

4. `websocket-chat-client/src/ui/components/UserList.ts`
   - 사용자 목록 표시
   - 중복 코드 제거 (displayUsersList, displayLoginUsersList 통합)

5. `websocket-chat-client/src/ui/components/ChatRoom.ts`
   - 채팅방 UI 관리
   - 메시지 전송/표시

**파일 수정**: `websocket-chat-client/src/ui/ChatUI.ts`
- 407줄 → 약 100줄로 축소
- 컴포넌트 조합 및 조율만 담당
- 직접적인 DOM 조작 제거

```typescript
export class ChatUI {
  private authForm: AuthForm;
  private lobby: Lobby;
  private chatRoom: ChatRoom;
  private router: Router;

  constructor(webSocketClient: WebSocketClient) {
    this.authForm = new AuthForm(webSocketClient);
    this.lobby = new Lobby(webSocketClient);
    this.chatRoom = new ChatRoom(webSocketClient);
    this.router = new Router(
      () => this.showLogin(),
      () => this.showLobby()
    );
    this.setupEventListeners();
  }

  private setupEventListeners(): void {
    // EventEmitter 패턴 사용
    this.authForm.on('loginSuccess', () => this.router.navigate('/lobby'));
    this.lobby.on('roomJoined', (roomId) => this.chatRoom.show(roomId));
    this.chatRoom.on('leave', () => this.lobby.show());
  }
}
```

### Backend 작업

#### 3.4 WebSocket 상태 관리 통합
**문제**: `ChatHandler`와 `ChatRoomManager` 둘 다 WebSocket 상태 관리

**해결**: WebSocket 연결 관리를 `ChatRoomManager`로 통합

**파일 수정**: `ChatServer/WebSocket/ChatHandler.cs`
- `_connectedUsers`, `_socketToUser` static dictionary 제거
- `ChatRoomManager`의 메서드 활용

**파일 수정**: `ChatServer/Services/ChatRoomManager.cs`
- WebSocket 연결 추가/제거 메서드 추가
- 사용자 → WebSocket 매핑 관리 강화

#### 3.5 중복 코드 제거
**파일**: `ChatServer/WebSocket/ChatHandler.cs`

```csharp
// 공통 validation 메서드 추가
private async Task<(string? username, string? password)> ValidateCredentials(
    JsonElement payload,
    WebSocket webSocket)
{
    var username = payload.GetProperty("username").GetString();
    var password = payload.GetProperty("password").GetString();

    if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
    {
        await SendMessageAsync(webSocket, MessageType.ERROR.ToString(),
            "Username and password required");
        return (null, null);
    }

    return (username, password);
}

// HandleLoginAsync, HandleRegisterAsync에서 재사용
```

#### 3.6 과도한 주석 제거
**적용 파일**: 모든 C# 파일
- 네임스페이스 설명 주석 제거
- .NET 기본 타입 설명 제거
- 의미 있는 비즈니스 로직 주석만 유지

```csharp
// 제거할 주석 예시
// RequestDelegate, HttpContext: Microsoft.AspNetCore.Http 네임스페이스
// Task: System.Threading.Tasks 네임스페이스

// 유지할 주석 예시
// 재연결 시 자동 로그인을 위해 사용자 정보 저장
```

---

## Phase 4: 상태 관리 및 에러 처리 (Priority 2)

### 학습 목표
- 중앙집중식 상태 관리
- 에러 처리 계층화
- 구조화된 로깅
- Toast/Notification 패턴

### Frontend 작업

#### 4.1 중앙 상태 관리 구현
**파일**: `websocket-chat-client/src/state/AppState.ts` (신규)

```typescript
interface State {
  user: User | null;
  currentRoom: Room | null;
  rooms: Room[];
  users: User[];
  messages: Message[];
  isConnected: boolean;
}

export class AppState extends EventEmitter<{ stateChanged: Partial<State> }> {
  private state: State = {
    user: null,
    currentRoom: null,
    rooms: [],
    users: [],
    messages: [],
    isConnected: false
  };

  getState(): Readonly<State> {
    return { ...this.state };
  }

  setState(updates: Partial<State>): void {
    this.state = { ...this.state, ...updates };
    this.emit('stateChanged', updates);
  }

  // 특정 상태 getter
  getCurrentUser(): User | null { return this.state.user; }
  getCurrentRoom(): Room | null { return this.state.currentRoom; }
  getRooms(): Room[] { return [...this.state.rooms]; }
}
```

**파일 수정**:
- `websocket-chat-client/src/client/WebSocketClient.ts` - AppState 연동
- `websocket-chat-client/src/ui/ChatUI.ts` - AppState 구독
- 모든 컴포넌트 - 상태 직접 관리 제거, AppState 참조

#### 4.2 Toast 알림 시스템 구현
**파일**: `websocket-chat-client/src/ui/components/Toast.ts` (신규)

```typescript
export enum ToastType {
  INFO = 'info',
  SUCCESS = 'success',
  WARNING = 'warning',
  ERROR = 'error'
}

export class ToastManager {
  private container: HTMLElement;

  constructor() {
    this.container = document.createElement('div');
    this.container.id = 'toast-container';
    document.body.appendChild(this.container);
  }

  show(message: string, type: ToastType = ToastType.INFO, duration: number = 3000): void {
    const toast = document.createElement('div');
    toast.className = `toast toast-${type}`;
    toast.textContent = message;
    this.container.appendChild(toast);

    setTimeout(() => {
      toast.classList.add('fade-out');
      setTimeout(() => toast.remove(), 300);
    }, duration);
  }
}
```

**파일 수정**:
- 모든 `alert()` 호출을 `toastManager.show()` 로 교체
- CSS 스타일 추가 (`style.css`)

#### 4.3 에러 처리 계층 추가
**파일**: `websocket-chat-client/src/utils/ErrorHandler.ts` (신규)

```typescript
export enum ErrorType {
  NETWORK = 'NETWORK',
  VALIDATION = 'VALIDATION',
  AUTHENTICATION = 'AUTHENTICATION',
  SERVER = 'SERVER'
}

export class AppError extends Error {
  constructor(
    public type: ErrorType,
    message: string,
    public details?: any
  ) {
    super(message);
    this.name = 'AppError';
  }
}

export class ErrorHandler {
  constructor(private toastManager: ToastManager) {}

  handle(error: Error | AppError): void {
    if (error instanceof AppError) {
      this.handleAppError(error);
    } else {
      this.handleUnknownError(error);
    }
  }

  private handleAppError(error: AppError): void {
    switch (error.type) {
      case ErrorType.NETWORK:
        this.toastManager.show('네트워크 연결을 확인해주세요', ToastType.ERROR);
        break;
      case ErrorType.VALIDATION:
        this.toastManager.show(error.message, ToastType.WARNING);
        break;
      case ErrorType.AUTHENTICATION:
        this.toastManager.show('로그인이 필요합니다', ToastType.ERROR);
        break;
      case ErrorType.SERVER:
        this.toastManager.show('서버 오류가 발생했습니다', ToastType.ERROR);
        console.error('Server error:', error.details);
        break;
    }
  }

  private handleUnknownError(error: Error): void {
    console.error('Unexpected error:', error);
    this.toastManager.show('알 수 없는 오류가 발생했습니다', ToastType.ERROR);
  }
}
```

### Backend 작업

#### 4.4 구조화된 로깅 적용
**파일**: 모든 서비스 및 핸들러 파일

```csharp
// 변경 전
Log.Information($"User logged in: {user.Username}");

// 변경 후 (구조화된 로깅)
Log.Information("User logged in: {Username} with ID {UserId}",
    user.Username, user.UserId);
```

**추가 로깅**:
- 방 생성/삭제 이벤트
- 메시지 전송 실패
- DB 연결 실패
- WebSocket 연결/해제

#### 4.5 구체적 예외 처리
**파일**: `ChatServer/WebSocket/ChatHandler.cs`

```csharp
// 변경 전
catch (Exception ex)
{
    Log.Error(ex, "Error handling message");
    await SendMessageAsync(webSocket, "ERROR", "Internal server error");
}

// 변경 후
catch (JsonException ex)
{
    Log.Warning(ex, "Invalid JSON format from client");
    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(),
        "Invalid message format");
}
catch (WebSocketException ex)
{
    Log.Error(ex, "WebSocket communication error");
    // 연결 종료 처리
}
catch (Exception ex)
{
    Log.Error(ex, "Unexpected error handling message");
    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(),
        "Internal server error");
}
```

---

## Phase 5: Validation 및 보안 강화 (Priority 2-3)

### 학습 목표
- 입력 검증 (Input Validation)
- 비즈니스 규칙 검증
- 보안 베스트 프랙티스

### Frontend 작업

#### 5.1 Validation 레이어 추가
**파일**: `websocket-chat-client/src/utils/Validator.ts` (신규)

```typescript
export interface ValidationResult {
  isValid: boolean;
  errors: string[];
}

export class Validator {
  static validateUsername(username: string): ValidationResult {
    const errors: string[] = [];

    if (!username || username.trim().length === 0) {
      errors.push('사용자 이름을 입력해주세요');
    }
    if (username.length < 3) {
      errors.push('사용자 이름은 3자 이상이어야 합니다');
    }
    if (username.length > 20) {
      errors.push('사용자 이름은 20자 이하여야 합니다');
    }
    if (!/^[a-zA-Z0-9_]+$/.test(username)) {
      errors.push('사용자 이름은 영문, 숫자, 언더스코어만 사용 가능합니다');
    }

    return { isValid: errors.length === 0, errors };
  }

  static validatePassword(password: string): ValidationResult {
    const errors: string[] = [];

    if (!password || password.length === 0) {
      errors.push('비밀번호를 입력해주세요');
    }
    if (password.length < 6) {
      errors.push('비밀번호는 6자 이상이어야 합니다');
    }
    if (password.length > 50) {
      errors.push('비밀번호는 50자 이하여야 합니다');
    }

    return { isValid: errors.length === 0, errors };
  }

  static validateRoomName(name: string): ValidationResult {
    const errors: string[] = [];

    if (!name || name.trim().length === 0) {
      errors.push('방 이름을 입력해주세요');
    }
    if (name.length > 50) {
      errors.push('방 이름은 50자 이하여야 합니다');
    }

    return { isValid: errors.length === 0, errors };
  }

  static validateMessage(message: string): ValidationResult {
    const errors: string[] = [];

    if (!message || message.trim().length === 0) {
      errors.push('메시지를 입력해주세요');
    }
    if (message.length > 500) {
      errors.push('메시지는 500자 이하여야 합니다');
    }

    return { isValid: errors.length === 0, errors };
  }
}
```

**파일 수정**: 모든 컴포넌트의 이벤트 핸들러에 validation 적용

### Backend 작업

#### 5.2 Validation Service 생성
**파일**: `ChatServer/Services/ValidationService.cs` (신규)

```csharp
public interface IValidationService
{
    ValidationResult ValidateUsername(string username);
    ValidationResult ValidatePassword(string password);
    ValidationResult ValidateRoomName(string name);
    ValidationResult ValidateMessage(string message);
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class ValidationService : IValidationService
{
    public ValidationResult ValidateUsername(string username)
    {
        var result = new ValidationResult { IsValid = true };

        if (string.IsNullOrWhiteSpace(username))
        {
            result.IsValid = false;
            result.Errors.Add("Username is required");
        }
        else if (username.Length < 3)
        {
            result.IsValid = false;
            result.Errors.Add("Username must be at least 3 characters");
        }
        else if (username.Length > 20)
        {
            result.IsValid = false;
            result.Errors.Add("Username must be at most 20 characters");
        }
        else if (!System.Text.RegularExpressions.Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
        {
            result.IsValid = false;
            result.Errors.Add("Username can only contain letters, numbers, and underscores");
        }

        return result;
    }

    // ValidatePassword, ValidateRoomName, ValidateMessage 구현
}
```

**파일 수정**:
- `ChatServer/Services/AuthService.cs` - validation 적용
- `ChatServer/WebSocket/ChatHandler.cs` - validation 적용
- `ChatServer/Program.cs` - ValidationService DI 등록

#### 5.3 비밀번호 강도 검증
**파일**: `ChatServer/Services/ValidationService.cs`

```csharp
public ValidationResult ValidatePassword(string password)
{
    var result = new ValidationResult { IsValid = true };

    if (string.IsNullOrWhiteSpace(password))
    {
        result.IsValid = false;
        result.Errors.Add("Password is required");
    }
    else if (password.Length < 8)
    {
        result.IsValid = false;
        result.Errors.Add("Password must be at least 8 characters");
    }
    else if (password.Length > 50)
    {
        result.IsValid = false;
        result.Errors.Add("Password must be at most 50 characters");
    }
    // 선택사항: 복잡도 요구사항 추가
    // - 대문자, 소문자, 숫자, 특수문자 포함 여부

    return result;
}
```

---

## Phase 6: UI/UX 개선 및 스타일 정리 (Priority 3)

### 학습 목표
- CSS 모듈화 및 BEM 방법론
- 반응형 디자인
- 접근성 (Accessibility)

### Frontend 작업

#### 6.1 인라인 스타일 제거 및 CSS 클래스 적용
**파일**: `websocket-chat-client/src/style.css`

```css
/* 인증 섹션 */
.auth-section {
  display: none;
}

.auth-section.active {
  display: block;
}

.auth-section input {
  display: block;
  margin: 5px auto;
  padding: 8px;
  width: 100%;
  max-width: 300px;
  border: 1px solid #ccc;
  border-radius: 4px;
}

.auth-section button {
  margin: 5px;
}

/* 로비 섹션 */
.lobby-section {
  display: none;
}

.lobby-section.active {
  display: block;
}

.room-creation {
  border: 1px solid #ccc;
  padding: 10px;
  margin-bottom: 10px;
  border-radius: 4px;
}

.room-join {
  border: 1px solid #ccc;
  padding: 10px;
  border-radius: 4px;
}

/* 채팅 섹션 */
.chat-section {
  display: none;
}

.chat-section.active {
  display: block;
}

.messages-container {
  height: 300px;
  overflow-y: scroll;
  border: 1px solid #ccc;
  padding: 10px;
  margin-bottom: 10px;
  text-align: left;
  background: #f9f9f9;
}

.message {
  color: black;
  padding: 5px;
  border-bottom: 1px solid #eee;
}

/* 리스트 */
.room-list, .user-list {
  list-style: none;
  padding: 0;
}

.room-list li, .user-list li {
  padding: 8px;
  margin: 4px 0;
  background: #f5f5f5;
  border-radius: 4px;
  cursor: pointer;
}

.room-list li:hover {
  background: #e0e0e0;
}

/* Toast 알림 */
#toast-container {
  position: fixed;
  top: 20px;
  right: 20px;
  z-index: 9999;
}

.toast {
  padding: 12px 20px;
  margin-bottom: 10px;
  border-radius: 4px;
  color: white;
  box-shadow: 0 2px 8px rgba(0,0,0,0.2);
  animation: slideIn 0.3s ease-out;
}

.toast-info { background-color: #2196F3; }
.toast-success { background-color: #4CAF50; }
.toast-warning { background-color: #FF9800; }
.toast-error { background-color: #F44336; }

.toast.fade-out {
  animation: slideOut 0.3s ease-out;
}

@keyframes slideIn {
  from {
    transform: translateX(100%);
    opacity: 0;
  }
  to {
    transform: translateX(0);
    opacity: 1;
  }
}

@keyframes slideOut {
  from {
    transform: translateX(0);
    opacity: 1;
  }
  to {
    transform: translateX(100%);
    opacity: 0;
  }
}
```

**파일 수정**:
- `websocket-chat-client/index.html` - 모든 인라인 스타일 제거, CSS 클래스 적용
- 모든 컴포넌트 파일 - `element.style.xxx` 제거, `classList` 사용

#### 6.2 접근성 개선
**파일**: `websocket-chat-client/index.html`

```html
<!-- ARIA 레이블 추가 -->
<input
  type="text"
  id="usernameInput"
  placeholder="Username"
  aria-label="사용자 이름"
  class="auth-input">

<button
  id="loginButton"
  type="button"
  aria-label="로그인">
  Login
</button>

<!-- 메시지 영역에 role 추가 -->
<div
  id="messages"
  class="messages-container"
  role="log"
  aria-live="polite"
  aria-label="채팅 메시지">
</div>
```

#### 6.3 로딩 상태 표시
**파일**: `websocket-chat-client/src/ui/components/LoadingSpinner.ts` (신규)

```typescript
export class LoadingSpinner {
  private spinner: HTMLElement;

  constructor() {
    this.spinner = document.createElement('div');
    this.spinner.className = 'loading-spinner';
    this.spinner.innerHTML = '<div class="spinner"></div>';
  }

  show(container: HTMLElement): void {
    container.appendChild(this.spinner);
  }

  hide(): void {
    this.spinner.remove();
  }
}
```

**CSS 추가**:
```css
.loading-spinner {
  display: flex;
  justify-content: center;
  align-items: center;
  padding: 20px;
}

.spinner {
  border: 4px solid rgba(0, 0, 0, 0.1);
  border-left-color: #646cff;
  border-radius: 50%;
  width: 40px;
  height: 40px;
  animation: spin 1s linear infinite;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}
```

### Backend 작업

#### 6.4 설정 외부화
**파일**: `ChatServer/appsettings.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=chat.db"
  },
  "WebSocket": {
    "KeepAliveIntervalSeconds": 120,
    "BufferSizeKB": 4
  },
  "Chat": {
    "MaxRecentMessages": 50,
    "MaxMessageLength": 500,
    "MaxRoomNameLength": 50
  },
  "Serilog": {
    "RetainedFileCountLimit": 10
  }
}
```

**파일**: `ChatServer/Models/Options/` (신규 디렉토리)

```csharp
// WebSocketOptions.cs
public class WebSocketOptions
{
    public int KeepAliveIntervalSeconds { get; set; } = 120;
    public int BufferSizeKB { get; set; } = 4;
}

// ChatOptions.cs
public class ChatOptions
{
    public int MaxRecentMessages { get; set; } = 50;
    public int MaxMessageLength { get; set; } = 500;
    public int MaxRoomNameLength { get; set; } = 50;
}
```

**파일 수정**: `ChatServer/Program.cs`

```csharp
// Options Pattern 적용
builder.Services.Configure<WebSocketOptions>(
    builder.Configuration.GetSection("WebSocket"));
builder.Services.Configure<ChatOptions>(
    builder.Configuration.GetSection("Chat"));
```

**파일 수정**:
- `ChatServer/WebSocket/WebSocketMiddleware.cs` - `IOptions<WebSocketOptions>` 주입
- `ChatServer/Repositories/MessageRepository.cs` - `IOptions<ChatOptions>` 주입

#### 6.5 환경별 설정 파일 생성
**신규 파일**:
- `ChatServer/appsettings.Development.json`
- `ChatServer/appsettings.Production.json`

```json
// appsettings.Development.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information"
    }
  },
  "WebSocket": {
    "KeepAliveIntervalSeconds": 60
  }
}

// appsettings.Production.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "WebSocket": {
    "KeepAliveIntervalSeconds": 120
  }
}
```

---

## Phase 7: 성능 최적화 (Priority 3-4)

### 학습 목표
- N+1 쿼리 문제 해결
- 메모리 효율성 (ArrayPool, ImmutableList)
- 불필요한 연산 제거

### Backend 작업

#### 7.1 N+1 쿼리 문제 해결
**파일**: `ChatServer/Services/ChatRoomManager.cs` (72-98번째 줄)

```csharp
// 변경 전
foreach (var room in _activeRooms.Values)
{
    var participantsUserIds = GetParticipantsUserIds(room.RoomId);
    foreach (var userId in participantsUserIds)
    {
        var user = await _userRepository.GetByUserIdAsync(userId); // N+1
        if (user != null)
        {
            participantsUserNames.Add(user.Username);
        }
    }
}

// 변경 후
// 1. 모든 참가자 ID를 먼저 수집
var allParticipantIds = _activeRooms.Values
    .SelectMany(room => GetParticipantsUserIds(room.RoomId))
    .Distinct()
    .ToList();

// 2. 단일 쿼리로 모든 사용자 정보 조회
var users = await _userRepository.GetUsersByIdsAsync(allParticipantIds);
var userDict = users.ToDictionary(u => u.UserId, u => u.Username);

// 3. 각 방에 매핑
foreach (var room in _activeRooms.Values)
{
    var participantsUserIds = GetParticipantsUserIds(room.RoomId);
    var participantsUserNames = participantsUserIds
        .Where(id => userDict.ContainsKey(id))
        .Select(id => userDict[id])
        .ToList();

    // ... 나머지 로직
}
```

**파일 수정**: `ChatServer/Repositories/UserRepository.cs`

```csharp
// 신규 메서드 추가
public async Task<IEnumerable<User>> GetUsersByIdsAsync(IEnumerable<int> userIds)
{
    using var connection = _connectionFactory.CreateConnection();
    var sql = "SELECT UserId, Username, CreatedAt FROM Users WHERE UserId IN @UserIds";
    return await connection.QueryAsync<User>(sql, new { UserIds = userIds });
}
```

#### 7.2 ArrayPool 사용 (WebSocket 버퍼)
**파일**: `ChatServer/WebSocket/WebSocketMiddleware.cs`

```csharp
using System.Buffers;

// 변경 전
var buffer = new byte[1024 * 4];

// 변경 후
var bufferSize = 1024 * 4;
var buffer = ArrayPool<byte>.Shared.Rent(bufferSize);
try
{
    // WebSocket 수신 로직
}
finally
{
    ArrayPool<byte>.Shared.Return(buffer);
}
```

#### 7.3 중복 조회 제거
**파일**: `ChatServer/Services/ChatRoomManager.cs` (102-112번째 줄)

```csharp
// 변경 전
lock (connections)
{
    return connections
        .Where(socket => _socketUsers.TryGetValue(socket, out var userId))
        .Select(socket => _socketUsers[socket]) // 중복 조회
        .ToList();
}

// 변경 후
lock (connections)
{
    var result = new List<int>();
    foreach (var socket in connections)
    {
        if (_socketUsers.TryGetValue(socket, out var userId))
        {
            result.Add(userId);
        }
    }
    return result;
}
```

#### 7.4 메시지 직렬화 최적화
**파일**: `ChatServer/WebSocket/ChatHandler.cs`

```csharp
// 변경 전
var json = JsonSerializer.Serialize(new { type = "NEW_MESSAGE", payload = broadcastMessage });
await _chatRoomManager.BroadcastToRoomAsync(roomId, json);

// BroadcastToRoomAsync 내부
var buffer = System.Text.Encoding.UTF8.GetBytes(message); // 중복 인코딩

// 변경 후
var json = JsonSerializer.Serialize(new { type = MessageType.NEW_MESSAGE, payload = broadcastMessage });
var buffer = System.Text.Encoding.UTF8.GetBytes(json);
await _chatRoomManager.BroadcastToRoomAsync(roomId, buffer);
```

**파일 수정**: `ChatServer/Services/ChatRoomManager.cs`

```csharp
// BroadcastToRoomAsync 시그니처 변경
public async Task BroadcastToRoomAsync(int roomId, byte[] messageBuffer)
{
    // string → byte[] 변환 제거
    // 직접 WebSocket.SendAsync 호출
}
```

### Frontend 작업

#### 7.5 불필요한 리렌더링 방지
**파일**: 모든 컴포넌트

```typescript
// 변경 전 (매번 DOM 재생성)
displayRoomsList(rooms: Room[]): void {
  this.roomListElement.innerHTML = '';
  rooms.forEach(room => this.addRoom(room));
}

// 변경 후 (변경된 항목만 업데이트)
displayRoomsList(rooms: Room[]): void {
  const existingRoomIds = new Set(
    Array.from(this.roomListElement.children).map(el => el.dataset.roomId)
  );

  // 새로운 방만 추가
  rooms.forEach(room => {
    if (!existingRoomIds.has(room.RoomId.toString())) {
      this.addRoom(room);
    }
  });

  // 삭제된 방 제거
  Array.from(this.roomListElement.children).forEach(el => {
    const roomId = el.dataset.roomId;
    if (!rooms.some(r => r.RoomId.toString() === roomId)) {
      el.remove();
    }
  });
}
```

---

## Phase 8: 테스트 및 품질 보증 (Priority 4)

### 학습 목표
- 단위 테스트 (Unit Testing)
- 통합 테스트 (Integration Testing)
- 테스트 주도 개발 (TDD) 개념

### Frontend 작업

#### 8.1 테스트 환경 설정
**파일**: `websocket-chat-client/package.json`

```json
{
  "devDependencies": {
    "vitest": "^1.0.0",
    "@vitest/ui": "^1.0.0",
    "jsdom": "^23.0.0"
  },
  "scripts": {
    "test": "vitest",
    "test:ui": "vitest --ui",
    "test:coverage": "vitest --coverage"
  }
}
```

**파일**: `websocket-chat-client/vitest.config.ts` (신규)

```typescript
import { defineConfig } from 'vitest/config';

export default defineConfig({
  test: {
    environment: 'jsdom',
    globals: true
  }
});
```

#### 8.2 Validator 단위 테스트
**파일**: `websocket-chat-client/src/utils/Validator.test.ts` (신규)

```typescript
import { describe, it, expect } from 'vitest';
import { Validator } from './Validator';

describe('Validator', () => {
  describe('validateUsername', () => {
    it('should accept valid username', () => {
      const result = Validator.validateUsername('user123');
      expect(result.isValid).toBe(true);
      expect(result.errors).toHaveLength(0);
    });

    it('should reject empty username', () => {
      const result = Validator.validateUsername('');
      expect(result.isValid).toBe(false);
      expect(result.errors).toContain('사용자 이름을 입력해주세요');
    });

    it('should reject username shorter than 3 characters', () => {
      const result = Validator.validateUsername('ab');
      expect(result.isValid).toBe(false);
      expect(result.errors).toContain('사용자 이름은 3자 이상이어야 합니다');
    });

    it('should reject username with special characters', () => {
      const result = Validator.validateUsername('user@123');
      expect(result.isValid).toBe(false);
    });
  });

  // validatePassword, validateRoomName, validateMessage 테스트
});
```

#### 8.3 AppState 테스트
**파일**: `websocket-chat-client/src/state/AppState.test.ts` (신규)

```typescript
import { describe, it, expect, vi } from 'vitest';
import { AppState } from './AppState';

describe('AppState', () => {
  it('should initialize with default state', () => {
    const state = new AppState();
    expect(state.getCurrentUser()).toBeNull();
    expect(state.getRooms()).toEqual([]);
  });

  it('should update state and emit event', () => {
    const state = new AppState();
    const listener = vi.fn();
    state.on('stateChanged', listener);

    const user = { UserId: 1, Username: 'test' };
    state.setState({ user });

    expect(state.getCurrentUser()).toEqual(user);
    expect(listener).toHaveBeenCalledWith({ user });
  });

  it('should return immutable state copy', () => {
    const state = new AppState();
    const stateCopy1 = state.getState();
    const stateCopy2 = state.getState();

    expect(stateCopy1).not.toBe(stateCopy2); // 다른 객체
    expect(stateCopy1).toEqual(stateCopy2); // 같은 내용
  });
});
```

### Backend 작업

#### 8.4 테스트 프로젝트 생성
**명령어**:
```bash
cd ChatServer
dotnet new xunit -n ChatServer.Tests
dotnet add ChatServer.Tests/ChatServer.Tests.csproj reference ChatServer/ChatServer.csproj
dotnet add ChatServer.Tests package Moq
dotnet add ChatServer.Tests package FluentAssertions
```

#### 8.5 Repository 단위 테스트
**파일**: `ChatServer.Tests/Repositories/UserRepositoryTests.cs` (신규)

```csharp
using Xunit;
using Moq;
using FluentAssertions;
using ChatServer.Repositories;
using ChatServer.Models;

public class UserRepositoryTests : IDisposable
{
    private readonly IUserRepository _userRepository;
    private readonly ConnectionFactory _connectionFactory;

    public UserRepositoryTests()
    {
        // 테스트용 인메모리 DB 사용
        _connectionFactory = new ConnectionFactory(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["ConnectionStrings:DefaultConnection"] = "Data Source=:memory:"
                })
                .Build()
        );
        _userRepository = new UserRepository(_connectionFactory);

        // DB 초기화
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        connection.Execute(@"
            CREATE TABLE Users (
                UserId INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT UNIQUE NOT NULL,
                PasswordHash TEXT NOT NULL,
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
            )
        ");
    }

    [Fact]
    public async Task CreateUserAsync_Should_Create_New_User()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            PasswordHash = "hashedpassword"
        };

        // Act
        var userId = await _userRepository.CreateUserAsync(user);

        // Assert
        userId.Should().BeGreaterThan(0);
        var retrievedUser = await _userRepository.GetByUserIdAsync(userId);
        retrievedUser.Should().NotBeNull();
        retrievedUser!.Username.Should().Be("testuser");
    }

    [Fact]
    public async Task GetByUsernameAsync_Should_Return_User_If_Exists()
    {
        // Arrange
        var user = new User { Username = "existinguser", PasswordHash = "hash" };
        await _userRepository.CreateUserAsync(user);

        // Act
        var result = await _userRepository.GetByUsernameAsync("existinguser");

        // Assert
        result.Should().NotBeNull();
        result!.Username.Should().Be("existinguser");
    }

    [Fact]
    public async Task GetByUsernameAsync_Should_Return_Null_If_Not_Exists()
    {
        // Act
        var result = await _userRepository.GetByUsernameAsync("nonexistent");

        // Assert
        result.Should().BeNull();
    }

    public void Dispose()
    {
        // 테스트 후 정리
    }
}
```

#### 8.6 AuthService 단위 테스트
**파일**: `ChatServer.Tests/Services/AuthServiceTests.cs` (신규)

```csharp
using Xunit;
using Moq;
using FluentAssertions;
using ChatServer.Services;
using ChatServer.Repositories;
using ChatServer.Models;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IValidationService> _mockValidationService;
    private readonly IAuthService _authService;

    public AuthServiceTests()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockValidationService = new Mock<IValidationService>();
        _authService = new AuthService(
            _mockUserRepository.Object,
            _mockValidationService.Object
        );
    }

    [Fact]
    public async Task LoginAsync_Should_Return_User_With_Correct_Credentials()
    {
        // Arrange
        var username = "testuser";
        var password = "password123";
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
        var user = new User
        {
            UserId = 1,
            Username = username,
            PasswordHash = hashedPassword
        };

        _mockUserRepository
            .Setup(r => r.GetByUsernameAsync(username))
            .ReturnsAsync(user);

        // Act
        var result = await _authService.LoginAsync(username, password);

        // Assert
        result.Should().NotBeNull();
        result!.Username.Should().Be(username);
    }

    [Fact]
    public async Task LoginAsync_Should_Return_Null_With_Incorrect_Password()
    {
        // Arrange
        var username = "testuser";
        var correctPassword = "password123";
        var wrongPassword = "wrongpassword";
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(correctPassword);
        var user = new User
        {
            UserId = 1,
            Username = username,
            PasswordHash = hashedPassword
        };

        _mockUserRepository
            .Setup(r => r.GetByUsernameAsync(username))
            .ReturnsAsync(user);

        // Act
        var result = await _authService.LoginAsync(username, wrongPassword);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task RegisterAsync_Should_Create_New_User_With_Hashed_Password()
    {
        // Arrange
        var username = "newuser";
        var password = "password123";

        _mockValidationService
            .Setup(v => v.ValidateUsername(username))
            .Returns(new ValidationResult { IsValid = true });

        _mockValidationService
            .Setup(v => v.ValidatePassword(password))
            .Returns(new ValidationResult { IsValid = true });

        _mockUserRepository
            .Setup(r => r.GetByUsernameAsync(username))
            .ReturnsAsync((User?)null);

        _mockUserRepository
            .Setup(r => r.CreateUserAsync(It.IsAny<User>()))
            .ReturnsAsync(1);

        // Act
        var result = await _authService.RegisterAsync(username, password);

        // Assert
        result.Should().NotBeNull();
        _mockUserRepository.Verify(
            r => r.CreateUserAsync(It.Is<User>(u =>
                u.Username == username &&
                BCrypt.Net.BCrypt.Verify(password, u.PasswordHash)
            )),
            Times.Once
        );
    }
}
```

#### 8.7 ValidationService 테스트
**파일**: `ChatServer.Tests/Services/ValidationServiceTests.cs` (신규)

```csharp
using Xunit;
using FluentAssertions;
using ChatServer.Services;

public class ValidationServiceTests
{
    private readonly IValidationService _validationService;

    public ValidationServiceTests()
    {
        _validationService = new ValidationService();
    }

    [Theory]
    [InlineData("validuser", true)]
    [InlineData("user123", true)]
    [InlineData("user_name", true)]
    [InlineData("ab", false)] // 너무 짧음
    [InlineData("", false)] // 비어있음
    [InlineData("user@name", false)] // 특수문자
    [InlineData("verylongusernamethatexceedsmaximumlength", false)] // 너무 김
    public void ValidateUsername_Should_Validate_Correctly(string username, bool expectedValid)
    {
        // Act
        var result = _validationService.ValidateUsername(username);

        // Assert
        result.IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("password123", true)]
    [InlineData("Pass123!", true)]
    [InlineData("short", false)] // 너무 짧음
    [InlineData("", false)] // 비어있음
    public void ValidatePassword_Should_Validate_Correctly(string password, bool expectedValid)
    {
        // Act
        var result = _validationService.ValidatePassword(password);

        // Assert
        result.IsValid.Should().Be(expectedValid);
    }
}
```

---

## Phase 9: 문서화 및 정리 (Priority 4)

### 학습 목표
- 코드 문서화 (JSDoc, XML Documentation)
- README 작성
- 아키텍처 문서화

### Frontend 작업

#### 9.1 JSDoc 추가
**파일**: 모든 TypeScript 파일

```typescript
/**
 * WebSocket 연결을 관리하고 서버와 통신하는 클라이언트 클래스
 *
 * @example
 * ```typescript
 * const client = new WebSocketClient('ws://localhost:5000/ws');
 * client.on('loginSuccess', (username) => {
 *   console.log('Logged in as', username);
 * });
 * client.connect();
 * ```
 */
export class WebSocketClient extends EventEmitter<WebSocketEvents> {
  /**
   * WebSocket 서버에 연결
   *
   * @throws {Error} WebSocket 연결 실패 시
   */
  connect(): void {
    // ...
  }

  /**
   * 서버에 로그인 요청
   *
   * @param username - 사용자 이름 (3-20자, 영문/숫자/언더스코어)
   * @param password - 비밀번호 (6-50자)
   */
  login(username: string, password: string): void {
    // ...
  }
}
```

#### 9.2 README 작성
**파일**: `websocket-chat-client/README.md` (신규)

```markdown
# WebSocket Chat Client

TypeScript와 Vite로 구현된 실시간 채팅 클라이언트

## 주요 기능
- 실시간 메시지 전송/수신
- 채팅방 생성 및 입장
- 자동 재연결
- Toast 알림

## 기술 스택
- TypeScript
- Vite
- Vanilla JavaScript (프레임워크 없음)
- WebSocket API

## 아키텍처

### 디렉토리 구조
```
src/
├── client/          # WebSocket 통신
├── ui/              # UI 컴포넌트
│   └── components/  # 재사용 가능한 컴포넌트
├── state/           # 상태 관리
├── types/           # TypeScript 타입 정의
└── utils/           # 유틸리티 함수
```

### 주요 컴포넌트
- **WebSocketClient**: 서버와의 WebSocket 연결 관리
- **AppState**: 중앙집중식 상태 관리
- **ChatUI**: UI 컴포넌트 조율
- **Router**: 클라이언트 사이드 라우팅

## 개발 환경 설정

### 요구사항
- Node.js 18+
- npm 또는 yarn

### 설치 및 실행
```bash
npm install
npm run dev
```

### 테스트
```bash
npm run test
npm run test:ui
npm run test:coverage
```

### 빌드
```bash
npm run build
npm run preview
```

## 사용 방법

### 기본 사용
1. 서버 실행 (ChatServer)
2. `npm run dev`로 클라이언트 실행
3. `http://localhost:5173`에 접속
4. 회원가입 또는 로그인

### 커스터마이징
- `src/style.css`: 스타일 수정
- `src/types/models.ts`: 타입 정의 수정
- `src/client/WebSocketClient.ts`: 서버 URL 변경

## 라이센스
MIT
```

### Backend 작업

#### 9.3 XML Documentation 추가
**파일**: 모든 C# 파일

```csharp
/// <summary>
/// 사용자 인증을 처리하는 서비스
/// </summary>
public class AuthService : IAuthService
{
    /// <summary>
    /// 사용자 로그인을 처리합니다.
    /// </summary>
    /// <param name="username">사용자 이름</param>
    /// <param name="password">비밀번호 (평문)</param>
    /// <returns>로그인 성공 시 User 객체, 실패 시 null</returns>
    /// <exception cref="ArgumentNullException">username 또는 password가 null인 경우</exception>
    public async Task<User?> LoginAsync(string username, string password)
    {
        // ...
    }
}
```

#### 9.4 README 작성
**파일**: `ChatServer/README.md` (신규)

```markdown
# Chat Server

ASP.NET Core 8.0 기반 WebSocket 채팅 서버

## 주요 기능
- WebSocket 실시간 통신
- 사용자 인증 (BCrypt 해싱)
- 채팅방 관리
- 메시지 저장 (SQLite)

## 기술 스택
- ASP.NET Core 8.0
- SQLite
- Dapper ORM
- BCrypt.Net
- Serilog

## 아키텍처

### 계층 구조
```
Database Layer (SQLite)
    ↓
Repository Layer (Dapper)
    ↓
Service Layer (Business Logic)
    ↓
WebSocket Layer (Communication)
```

### 디렉토리 구조
```
ChatServer/
├── Database/        # DB 연결 및 초기화
├── Models/          # 데이터 모델 및 DTO
├── Repositories/    # 데이터 액세스
├── Services/        # 비즈니스 로직
├── WebSocket/       # WebSocket 핸들러
└── Utilities/       # 유틸리티 (로깅 등)
```

## 개발 환경 설정

### 요구사항
- .NET 8.0 SDK
- SQLite

### 실행
```bash
dotnet restore
dotnet build
dotnet run
```

서버는 `http://localhost:5000`에서 실행됩니다.

### 테스트
```bash
cd ChatServer.Tests
dotnet test
```

## 설정

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=chat.db"
  },
  "WebSocket": {
    "KeepAliveIntervalSeconds": 120,
    "BufferSizeKB": 4
  }
}
```

### 환경변수
- `ASPNETCORE_ENVIRONMENT`: Development, Production

## API 문서

### WebSocket 프로토콜

모든 메시지는 JSON 형식:
```json
{
  "type": "MESSAGE_TYPE",
  "payload": { }
}
```

#### 클라이언트 → 서버
- `LOGIN`: 로그인
- `REGISTER`: 회원가입
- `CREATE_ROOM`: 방 생성
- `JOIN_ROOM`: 방 입장
- `SEND_MESSAGE`: 메시지 전송
- `GET_ROOMS`: 방 목록 조회
- `GET_USERS`: 사용자 목록 조회

#### 서버 → 클라이언트
- `LOGIN_SUCCESS`: 로그인 성공
- `ROOM_CREATED`: 방 생성 완료
- `JOIN_SUCCESS`: 방 입장 완료
- `NEW_MESSAGE`: 새 메시지
- `RECENT_MESSAGES`: 최근 메시지 목록
- `ROOMS_LIST`: 방 목록
- `USERS_LIST`: 사용자 목록
- `ERROR`: 에러

## 보안 고려사항
- 비밀번호는 BCrypt로 해싱하여 저장
- 현재 HTTP/WS만 지원 (프로덕션에서는 HTTPS/WSS 권장)
- 토큰 기반 인증 미구현 (향후 추가 예정)

## 라이센스
MIT
```

#### 9.5 아키텍처 다이어그램
**파일**: `docs/architecture.md` (신규)

```markdown
# 시스템 아키텍처

## 전체 구조

```
┌─────────────────┐         WebSocket         ┌─────────────────┐
│                 │◄────────────────────────►│                 │
│  Web Client     │     ws://localhost:5000   │  ASP.NET Core   │
│  (TypeScript)   │                           │     Server      │
│                 │                           │     (C#)        │
└─────────────────┘                           └─────────────────┘
        │                                              │
        │                                              │
   ┌────▼────┐                                   ┌────▼────┐
   │ Browser │                                   │ SQLite  │
   │ Storage │                                   │   DB    │
   └─────────┘                                   └─────────┘
```

## Frontend 아키텍처

```
┌─────────────────────────────────────────┐
│            Main (Entry Point)           │
└──────────────┬──────────────────────────┘
               │
    ┌──────────┼──────────┐
    │          │          │
┌───▼───┐  ┌───▼───┐  ┌──▼──────┐
│ChatUI │  │Router │  │WebSocket│
│       │  │       │  │Client   │
└───┬───┘  └───────┘  └────┬────┘
    │                       │
    │      ┌────────────────┤
    │      │                │
┌───▼──────▼───┐      ┌────▼─────┐
│ Components   │      │AppState  │
│ - AuthForm   │◄─────┤          │
│ - Lobby      │      └──────────┘
│ - ChatRoom   │
│ - RoomList   │
│ - UserList   │
└──────────────┘
```

## Backend 아키텍처

```
┌─────────────────────────────────────────┐
│        WebSocket Middleware             │
└──────────────┬──────────────────────────┘
               │
        ┌──────▼────────┐
        │  ChatHandler  │
        └──────┬────────┘
               │
    ┌──────────┼──────────┐
    │          │          │
┌───▼───┐  ┌───▼──────┐  ┌──▼──────────┐
│Auth   │  │ChatRoom  │  │Validation   │
│Service│  │Manager   │  │Service      │
└───┬───┘  └────┬─────┘  └─────────────┘
    │           │
    │      ┌────┴────┐
    │      │         │
┌───▼──────▼───┐  ┌─▼────────┐
│ Repositories │  │Connection│
│ - User       │◄─┤Factory   │
│ - ChatRoom   │  └──────────┘
│ - Message    │
└──────┬───────┘
       │
   ┌───▼───┐
   │SQLite │
   │  DB   │
   └───────┘
```

## 주요 플로우

### 1. 로그인 플로우
```
Client                    Server
  │                         │
  ├─ LOGIN ────────────────►│
  │                         ├─ AuthService.LoginAsync()
  │                         ├─ UserRepository.GetByUsername()
  │                         ├─ BCrypt.Verify()
  │                         │
  │◄─── LOGIN_SUCCESS ──────┤
  │                         │
  ├─ GET_ROOMS ────────────►│
  │                         ├─ ChatRoomManager.GetAllRooms()
  │                         │
  │◄─── ROOMS_LIST ─────────┤
```

### 2. 메시지 전송 플로우
```
Client A                 Server                  Client B
  │                        │                        │
  ├─ SEND_MESSAGE ────────►│                        │
  │                        ├─ MessageRepo.Add()     │
  │                        ├─ Broadcast()           │
  │                        ├────────────────────────►│
  │                        │        NEW_MESSAGE     │
  │◄───────────────────────┤                        │
  │       NEW_MESSAGE      │                        │
```
```

---

## Phase 10: 죽은 코드 제거 및 최종 정리 (Priority 4)

### 학습 목표
- 코드 정리 및 유지보수성
- 불필요한 코드 식별

### 작업 목록

#### 10.1 Frontend
- `websocket-chat-client/src/counter.ts` 삭제
- 사용하지 않는 import 제거
- console.log 정리 (개발용만 유지, 프로덕션 제거)
- 주석 처리된 코드 제거

#### 10.2 Backend
- 사용하지 않는 메서드 제거
- 중복 네임스페이스 정리
- 불필요한 using 문 제거 (ImplicitUsings 활성화 상태)

#### 10.3 최종 검증
- 모든 테스트 통과 확인
- 빌드 경고 제거
- Lint 검사 통과
- TypeScript strict 모드 확인

---

## 핵심 파일 목록

### 생성할 파일 (Frontend)
- `websocket-chat-client/src/types/models.ts`
- `websocket-chat-client/src/utils/EventEmitter.ts`
- `websocket-chat-client/src/utils/Validator.ts`
- `websocket-chat-client/src/utils/ErrorHandler.ts`
- `websocket-chat-client/src/state/AppState.ts`
- `websocket-chat-client/src/ui/components/AuthForm.ts`
- `websocket-chat-client/src/ui/components/Lobby.ts`
- `websocket-chat-client/src/ui/components/RoomList.ts`
- `websocket-chat-client/src/ui/components/UserList.ts`
- `websocket-chat-client/src/ui/components/ChatRoom.ts`
- `websocket-chat-client/src/ui/components/Toast.ts`
- `websocket-chat-client/src/ui/components/LoadingSpinner.ts`
- `websocket-chat-client/vitest.config.ts`
- `websocket-chat-client/README.md`

### 수정할 파일 (Frontend)
- `websocket-chat-client/src/client/WebSocketClient.ts`
- `websocket-chat-client/src/ui/ChatUI.ts`
- `websocket-chat-client/src/ui/Router.ts`
- `websocket-chat-client/src/main.ts`
- `websocket-chat-client/src/style.css`
- `websocket-chat-client/index.html`
- `websocket-chat-client/package.json`

### 삭제할 파일 (Frontend)
- `websocket-chat-client/src/counter.ts`

### 생성할 파일 (Backend)
- `ChatServer/Models/DTOs/MessageDto.cs`
- `ChatServer/Models/DTOs/RoomDto.cs`
- `ChatServer/Models/DTOs/UserDto.cs`
- `ChatServer/Models/DTOs/WebSocketMessageDto.cs`
- `ChatServer/Models/Options/WebSocketOptions.cs`
- `ChatServer/Models/Options/ChatOptions.cs`
- `ChatServer/Repositories/Interfaces/IUserRepository.cs`
- `ChatServer/Repositories/Interfaces/IChatRoomRepository.cs`
- `ChatServer/Repositories/Interfaces/IMessageRepository.cs`
- `ChatServer/Services/Interfaces/IAuthService.cs`
- `ChatServer/Services/ValidationService.cs`
- `ChatServer/appsettings.Development.json`
- `ChatServer/appsettings.Production.json`
- `ChatServer/README.md`
- `ChatServer.Tests/` (전체 테스트 프로젝트)
- `docs/architecture.md`

### 수정할 파일 (Backend)
- `ChatServer/Repositories/UserRepository.cs`
- `ChatServer/Repositories/ChatRoomRepository.cs`
- `ChatServer/Repositories/MessageRepository.cs`
- `ChatServer/Services/AuthService.cs`
- `ChatServer/Services/ChatRoomManager.cs`
- `ChatServer/WebSocket/ChatHandler.cs`
- `ChatServer/WebSocket/WebSocketMiddleware.cs`
- `ChatServer/Program.cs`
- `ChatServer/appsettings.json`

---

## 실행 계획

### 권장 진행 순서
1. **Phase 1**: 타입 안정성 기반 마련 (1-2일)
2. **Phase 2**: Critical 버그 수정 (1일)
3. **Phase 3**: 아키텍처 리팩토링 (3-4일) - 가장 큰 변경
4. **Phase 4**: 상태 관리 및 에러 처리 (2-3일)
5. **Phase 5**: Validation 및 보안 (1-2일)
6. **Phase 6**: UI/UX 개선 (2-3일)
7. **Phase 7**: 성능 최적화 (1-2일)
8. **Phase 8**: 테스트 (2-3일)
9. **Phase 9**: 문서화 (1일)
10. **Phase 10**: 최종 정리 (0.5일)

**총 예상 기간**: 15-22일 (학습 시간 포함)

### 각 Phase 완료 후 확인사항
- [ ] 애플리케이션이 정상 동작하는가?
- [ ] 새로운 버그가 발생하지 않았는가?
- [ ] 테스트가 통과하는가?
- [ ] 코드 리뷰 완료
- [ ] 커밋 생성 (의미 있는 커밋 메시지)

### 학습 포인트 체크리스트
- [ ] TypeScript 타입 시스템 이해
- [ ] EventEmitter 패턴 이해
- [ ] 상태 관리 패턴 이해
- [ ] C# 인터페이스 및 DI 이해
- [ ] Service Lifetime 차이점 이해
- [ ] async/await 베스트 프랙티스
- [ ] Repository Pattern 이해
- [ ] DTO 패턴 이해
- [ ] Validation 계층화
- [ ] 단위 테스트 작성법
- [ ] N+1 쿼리 문제 이해

---

## 참고 자료

### 학습 자료
- TypeScript 공식 문서: https://www.typescriptlang.org/docs/
- ASP.NET Core 공식 문서: https://learn.microsoft.com/aspnet/core/
- WebSocket API: https://developer.mozilla.org/en-US/docs/Web/API/WebSocket
- Dapper 문서: https://github.com/DapperLib/Dapper
- Vitest 문서: https://vitest.dev/
- xUnit 문서: https://xunit.net/

### 디자인 패턴
- Repository Pattern
- Service Layer Pattern
- EventEmitter Pattern
- Observer Pattern (상태 관리)
- Options Pattern (설정 관리)

### 베스트 프랙티스
- SOLID 원칙
- DRY (Don't Repeat Yourself)
- KISS (Keep It Simple, Stupid)
- 관심사 분리 (Separation of Concerns)
- 의존성 주입 (Dependency Injection)
