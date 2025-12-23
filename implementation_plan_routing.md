# URL 라우팅 및 접근 제어 구현 계획

이 문서는 `/login`, `/lobby` URL을 통한 라우팅과 로그인 상태에 따른 접근 제어(리다이렉트)를 구현하기 위한 가이드입니다.

## 1. 라우팅 로직 추가 (`src/ui/ChatUI.ts`)

`ChatUI` 클래스에 URL을 감지하고 화면을 전환하는 로직을 추가합니다.

### 1.1. `handleRoute` 메서드 추가
현재 URL(`window.location.pathname`)과 로그인 상태(`sessionStorage`)를 확인하여 적절한 화면을 보여주거나 리다이렉트합니다.

```typescript
// ChatUI 클래스 내부 메서드로 추가
private handleRoute(): void {
    const path = window.location.pathname;
    const isLoggedIn = !!sessionStorage.getItem('chat_username');

    console.log(`Routing: path=${path}, loggedIn=${isLoggedIn}`);

    // 1. 로비 접근 시도 (로그인 필요)
    if (path === '/lobby') {
        if (!isLoggedIn) {
            alert('로그인이 필요한 서비스입니다.');
            // 로그인 페이지로 리다이렉트 (기록 대체)
            history.replaceState(null, '', '/login'); 
            this.showAuthSection();
        } else {
            // 정상 접근: 로비 화면 표시
            // (주의: 소켓 연결은 별도로 checkAutoLogin 등에서 처리됨)
            this.lobbySection.style.display = 'block';
            this.authSection.style.display = 'none';
            this.chatSection.style.display = 'none';
        }
    } 
    // 2. 로그인 페이지 접근 시도 (이미 로그인 된 경우)
    else if (path === '/' || path === '/login') {
        if (isLoggedIn) {
            // 로비로 리다이렉트
            history.replaceState(null, '', '/lobby');
            this.showLobbySection(sessionStorage.getItem('chat_username')!);
        } else {
            // 정상 접근: 로그인 화면 표시
            this.showAuthSection();
            // URL을 명시적으로 /login으로 변경하고 싶다면 아래 주석 해제
            // history.replaceState(null, '', '/login');
        }
    }
    // 3. 그 외 알 수 없는 경로는 로그인 화면으로
    else {
        history.replaceState(null, '', '/login');
        this.showAuthSection();
    }
}

// 헬퍼 메서드: 로그인 화면만 보여주기
private showAuthSection(): void {
    this.authSection.style.display = 'block';
    this.lobbySection.style.display = 'none';
    this.chatSection.style.display = 'none';
}
```

### 1.2. 생성자(`constructor`) 수정
앱 시작 시와 뒤로가기 버튼 클릭 시 라우팅 로직이 실행되도록 설정합니다.

```typescript
constructor(webSocketClient: WebSocketClient) {
    // ... 기존 초기화 코드 ...
    this.initializeElements();
    this.setupEventListeners();
    this.setupWebSocketCallbacks();

    // 1. 뒤로가기/앞으로가기 이벤트 감지
    window.addEventListener('popstate', () => this.handleRoute());

    // 2. 앱 시작 시 초기 라우팅 실행
    // (checkAutoLogin보다 먼저 실행하거나, checkAutoLogin 내부에서 처리할 수도 있음)
    // 여기서는 checkAutoLogin이 소켓 연결을 담당하므로, 
    // handleRoute는 '화면 표시'와 'URL 리다이렉트'에 집중합니다.
    this.handleRoute();
    
    // 자동 로그인 체크 (소켓 연결 시도)
    this.checkAutoLogin();
}
```

### 1.3. 화면 전환 시 URL 변경 (`pushState`)
로그인 성공 시나 로그아웃 시 URL을 변경해줍니다.

**로그인 성공 시 (`showLobbySection` 수정)**
```typescript
private showLobbySection(username: string): void {
    // ... 기존 코드 ...
    
    // URL을 /lobby로 변경 (페이지 이동 없음)
    if (window.location.pathname !== '/lobby') {
        history.pushState(null, '', '/lobby');
    }
}
```

**로그아웃 시 (`handleLogout` 수정)**
```typescript
private handleLogout(): void {
    sessionStorage.removeItem('chat_username');
    sessionStorage.removeItem('chat_password');

    // 로그아웃 후 /login으로 이동하며 새로고침
    // (새로고침을 하면 서버 설정에 따라 index.html이 다시 로드되고 handleRoute가 실행됨)
    window.location.href = '/login'; 
}
```

---

## 2. 참고 사항 (Vite 개발 서버)
Vite 개발 서버(`npm run dev`)는 기본적으로 SPA 라우팅을 지원하므로, 브라우저 주소창에 직접 `http://localhost:5173/lobby`를 입력해도 `index.html`을 반환해줍니다. 따라서 별도의 서버 설정 없이 위 코드만으로 동작합니다.
