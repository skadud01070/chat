# WebSocket Chat Client 리팩토링 설계서

작성일: 2025-12-17 10:37:57

## 1. 개요

현재 `main.ts`에 집중된 UI 로직을 `ChatUI.ts`로 분리하여 단일 책임 원칙(SRP)을 준수하는 구조로 리팩토링합니다.

## 2. 아키텍처 설계

### 2.1 계층 구조

```
┌─────────────────────────────────────────────────┐
│                   main.ts                        │
│  책임: 애플리케이션 초기화 및 연결               │
└─────────────────────────────────────────────────┘
                      │
        ┌─────────────┴─────────────┐
        ▼                           ▼
┌──────────────────┐      ┌──────────────────────┐
│ WebSocketClient  │      │      ChatUI          │
│ (통신 계층)       │◄─────│   (UI 계층)          │
└──────────────────┘      └──────────────────────┘
```

### 2.2 파일별 책임

#### WebSocketClient.ts (통신 계층)
**단일 책임: WebSocket 통신 관리**

- WebSocket 연결/재연결 관리
- 메시지 송수신 (JSON 직렬화/역직렬화)
- 사용자 인증 상태 관리 (userId, username, password)
- 현재 방 상태 관리 (currentRoomId)
- UI 콜백 인터페이스 제공

**변경 사항: 없음** (이미 잘 분리되어 있음)

#### ChatUI.ts (UI 계층) - 신규 작성
**단일 책임: 사용자 인터페이스 관리**

- DOM 요소 참조 관리
- 사용자 입력 이벤트 처리
- 화면 전환 로직 (auth → lobby → chat)
- 메시지 UI 렌더링
- 방 목록 UI 렌더링

**주요 메서드:**
```typescript
class ChatUI {
    // 생성자: WebSocketClient 주입
    constructor(client: WebSocketClient)
    
    // 초기화
    private initializeElements(): void
    private setupEventListeners(): void
    private setupWebSocketCallbacks(): void
    
    // 화면 전환
    private showAuthSection(): void
    private showLobbySection(username: string): void
    private showChatSection(roomId: number): void
    
    // UI 업데이트
    private addMessageToUI(sender: string, text: string): void
    private addRoomToList(room: any): void
    private clearMessages(): void
    
    // 이벤트 핸들러
    private handleLogin(): void
    private handleRegister(): void
    private handleCreateRoom(): void
    private handleJoinRoom(): void
    private handleSendMessage(): void
    private handleLeaveRoom(): void
}
```

#### main.ts (진입점)
**단일 책임: 애플리케이션 부트스트랩**

- HTML 구조 생성 (DOM 초기화)
- WebSocketClient 인스턴스 생성
- ChatUI 인스턴스 생성
- 초기 연결 시작

**변경 후 코드 (간소화):**
```typescript
import './style.css'
import { WebSocketClient } from './client/WebSocketClient';
import { ChatUI } from './ui/ChatUI';

// HTML 구조 생성
document.querySelector<HTMLDivElement>('#app')!.innerHTML = `
  <div>
    <h1>WebSocket Chat</h1>
    
    <!-- 로그인/회원가입 섹션 -->
    <div id="auth-section" class="card">
      <!-- ... -->
    </div>

    <!-- 로비 섹션 -->
    <div id="lobby-section" class="card" style="display:none;">
      <!-- ... -->
    </div>

    <!-- 채팅 섹션 -->
    <div id="chat-section" class="card" style="display:none;">
      <!-- ... -->
    </div>
  </div>
`;

// 애플리케이션 초기화
const client = new WebSocketClient('ws://localhost:5000/ws');
const ui = new ChatUI(client);
client.connect();
```

## 3. 데이터 흐름

### 3.1 사용자 입력 → 서버
```
사용자 클릭/입력
    ↓
ChatUI (이벤트 핸들러)
    ↓
WebSocketClient (메서드 호출)
    ↓
서버
```

### 3.2 서버 → UI 업데이트
```
서버 메시지
    ↓
WebSocketClient (onmessage)
    ↓
콜백 함수 호출
    ↓
ChatUI (UI 업데이트)
```

## 4. 구현 순서

### Phase 1: ChatUI 클래스 골격 작성
1. ChatUI.ts 파일 생성
2. 기본 클래스 구조 작성
3. constructor에서 WebSocketClient 주입받기
4. private 필드 정의 (DOM 요소, 상태)

### Phase 2: DOM 요소 초기화
1. `initializeElements()` 메서드 구현
2. 모든 DOM 요소 참조 저장
3. null 체크 및 에러 처리

### Phase 3: 이벤트 리스너 설정
1. `setupEventListeners()` 메서드 구현
2. 버튼 클릭, 키보드 입력 등 이벤트 연결
3. 각 이벤트 핸들러 메서드 구현

### Phase 4: WebSocket 콜백 연결
1. `setupWebSocketCallbacks()` 메서드 구현
2. client의 콜백 함수들을 ChatUI 메서드로 연결
3. UI 업데이트 로직 구현

### Phase 5: main.ts 리팩토링
1. UI 로직 제거
2. ChatUI import 및 인스턴스 생성
3. 간소화된 코드로 정리

### Phase 6: 테스트 및 검증
1. 로그인/회원가입 테스트
2. 방 생성/입장 테스트
3. 메시지 송수신 테스트
4. 재연결 시나리오 테스트

## 5. 주의사항

### 5.1 상태 관리
- `currentRoomId`는 WebSocketClient에서 관리 (재연결 복구용)
- ChatUI는 표시만 담당 (중복 상태 관리 금지)

### 5.2 에러 처리
- WebSocketClient의 alert()는 그대로 유지
- ChatUI에서 추가적인 사용자 피드백 제공 가능

### 5.3 타입 안전성
- 콜백 함수 타입 명시
- DOM 요소 타입 단언 사용

## 6. 기대 효과

1. **유지보수성 향상**: 각 파일의 책임이 명확해짐
2. **테스트 용이성**: UI와 통신 로직을 독립적으로 테스트 가능
3. **재사용성**: ChatUI를 다른 WebSocket 클라이언트와도 사용 가능
4. **가독성**: main.ts가 간결해져서 진입점 파악 용이

## 7. 향후 확장 가능성

- ChatUI를 여러 컴포넌트로 분리 (AuthUI, LobbyUI, ChatRoomUI)
- 상태 관리 라이브러리 도입 (필요시)
- TypeScript 인터페이스로 계약 명확화
