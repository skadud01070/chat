# 로그인 기능 개선 구현 계획

이 문서는 중복 로그인 방지, 새로고침 시 로그인 유지, 로그아웃 기능을 구현하기 위한 가이드입니다.

## 1. 중복 로그인 방지 (서버 측)

**파일:** `ChatServer/WebSocket/ChatHandler.cs`

서버 메모리에 접속한 사용자를 추적하는 딕셔너리를 추가하여 중복 로그인을 막습니다.

### 1.1. 접속자 관리 딕셔너리 추가
`ChatHandler` 클래스 내부에 접속 중인 사용자를 관리할 변수를 추가합니다.

```csharp
// ChatHandler 클래스 내부
private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, System.Net.WebSockets.WebSocket> _connectedUsers = new();
private static readonly System.Collections.Concurrent.ConcurrentDictionary<System.Net.WebSockets.WebSocket, string> _socketToUser = new();
```

### 1.2. 로그인 처리 수정 (`HandleLoginAsync`)
로그인 시도 시 이미 접속한 사용자인지 확인합니다.

```csharp
// HandleLoginAsync 메서드 내부 (비밀번호 확인 후, 로그인 성공 처리 전)

// ... (비밀번호 검증 성공 후)

// 중복 로그인 체크
if (_connectedUsers.ContainsKey(username))
{
    // 이미 접속 중이라면 에러 메시지 전송
    await SendMessageAsync(webSocket, "ERROR", "Duplicate login detected. You are already logged in.");
    return; 
}

// 접속자 목록에 추가
_connectedUsers.TryAdd(username, webSocket);
_socketToUser.TryAdd(webSocket, username);

// ... (기존 로그인 성공 로직: SendMessageAsync("LOGIN_SUCCESS", ...) 등)
```

### 1.3. 연결 종료 처리 수정 (`OnDisconnected`)
사용자가 연결을 끊으면 목록에서 제거합니다.

```csharp
// OnDisconnected 메서드 내부
public async Task OnDisconnected(System.Net.WebSockets.WebSocket socket)
{
    // 접속자 목록에서 제거
    if (_socketToUser.TryRemove(socket, out var username))
    {
        _connectedUsers.TryRemove(username, out _);
        Log.Information($"User logged out: {username}");
    }

    _chatRoomManager.RemoveClient(socket);
    await Task.CompletedTask;
}
```

---

## 2. 새로고침 시 로그인 유지 (클라이언트 측)

**파일:** `websocket-chat-client/src/client/WebSocketClient.ts`

### 2.1. 자동 로그인 설정 메서드 추가
`WebSocketClient` 클래스에 자동 로그인을 위한 정보를 미리 설정하는 메서드를 추가합니다.

```typescript
// WebSocketClient 클래스 내부
public setAutoLogin(username: string, password: string): void {
    this.username = username;
    this.savedPassword = password;
}
```

**파일:** `websocket-chat-client/src/ui/ChatUI.ts`

### 2.2. 로그인 성공 시 정보 저장
로그인 성공 시 `sessionStorage`에 정보를 저장합니다.

```typescript
// handleLogin 메서드 내부
private handleLogin(): void {
    const username = this.usernameInput.value.trim();
    const password = this.passwordInput.value.trim();
    
    // ... (유효성 검사)

    // 세션 스토리지에 저장
    sessionStorage.setItem('chat_username', username);
    sessionStorage.setItem('chat_password', password);

    this.webSocketClient.login(username, password);
}
```

### 2.3. 앱 시작 시 자동 로그인 시도
`ChatUI` 생성자에서 저장된 정보가 있는지 확인하고 설정합니다.

```typescript
// ChatUI constructor 내부 (initializeElements 호출 후)
constructor(webSocketClient: WebSocketClient) {
    this.webSocketClient = webSocketClient;
    this.initializeElements();
    this.setupEventListeners();
    this.setupWebSocketCallbacks();

    // 자동 로그인 체크
    this.checkAutoLogin();
}

private checkAutoLogin(): void {
    const savedUser = sessionStorage.getItem('chat_username');
    const savedPass = sessionStorage.getItem('chat_password');

    if (savedUser && savedPass) {
        console.log('Found saved credentials, setting up auto-login...');
        this.webSocketClient.setAutoLogin(savedUser, savedPass);
    }
}
```

---

## 3. 로그아웃 기능 추가 (클라이언트 측)

**파일:** `websocket-chat-client/index.html`

### 3.1. 로그아웃 버튼 추가
로비 섹션에 로그아웃 버튼을 추가합니다.

```html
<!-- lobby-section 내부 적절한 위치 (예: Welcome 메시지 옆) -->
<div id="lobby-section" class="card" style="display:none;">
    <h2>Lobby</h2>
    <p>Welcome, <span id="currentUser"></span>! <button id="logoutButton" style="font-size: 0.8em; padding: 2px 8px;">Logout</button></p>
    <!-- ... -->
</div>
```

**파일:** `websocket-chat-client/src/ui/ChatUI.ts`

### 3.2. 로그아웃 버튼 요소 및 이벤트 연결

```typescript
// ChatUI 클래스 멤버 변수 추가
private logoutButton!: HTMLElement;

// initializeElements 메서드 수정
private initializeElements(): void {
    // ... 기존 코드
    this.logoutButton = document.getElementById('logoutButton')!;
}

// setupEventListeners 메서드 수정
private setupEventListeners(): void {
    // ... 기존 코드
    this.logoutButton.addEventListener('click', () => this.handleLogout());
}

// handleLogout 메서드 추가
private handleLogout(): void {
    // 1. 저장된 정보 삭제
    sessionStorage.removeItem('chat_username');
    sessionStorage.removeItem('chat_password');

    // 2. 페이지 새로고침 (가장 깔끔한 초기화 방법)
    window.location.reload();
}
```
