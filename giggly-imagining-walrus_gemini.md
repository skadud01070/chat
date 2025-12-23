# WebSocket 채팅 애플리케이션 리팩토링 진행 현황 (Gemini)

## 프로젝트 개요
- **Frontend**: TypeScript, Vite, Vanilla JS (Component-based Architecture)
- **Backend**: C# ASP.NET Core 8.0, SQLite, Dapper
- **현재 상태**: Phase 4 완료, Phase 5 대기 중

---

## ✅ Phase 1: 타입 안정성 및 인터페이스 기반 구조 (완료)

### Frontend
- **타입 정의**: `src/types/models.ts` 생성
  - `User`, `Room`, `Message`, `WebSocketMessage` 인터페이스 정의
  - `MessageType`을 `const object`로 정의하여 `erasableSyntaxOnly` 호환성 확보
- **WebSocketClient**: `any` 타입 제거 및 강력한 타입 적용

### Backend
- **DTO 패턴 도입**: `MessageDto`, `RoomDto`, `UserDto` 생성
- **Repository 인터페이스**: `IUserRepository`, `IChatRoomRepository`, `IMessageRepository` 도입 및 구현
- **Service 인터페이스**: `IAuthService` 도입

---

## ✅ Phase 2: Critical 버그 수정 (완료)

### Backend
- **DI 생명주기 수정**:
  - Repository 및 Service: `Scoped`로 변경
  - Manager 및 Handler: `Singleton` / `Scoped` 조정
  - `ChatRoomManager`에서 `IServiceScopeFactory`를 사용하여 `Scoped` Repository 주입 문제 해결
- **비동기 처리**: `Program.cs` 초기화 로직을 `await`로 변경하여 블로킹 제거
- **동시성 제어**: `ConcurrentDictionary` 및 `TryAdd` 사용하여 Race Condition 방지

---

## ✅ Phase 3: 아키텍처 리팩토링 - 관심사 분리 (완료)

### Frontend
- **EventEmitter 패턴**: `src/utils/EventEmitter.ts` 구현하여 결합도 감소
- **컴포넌트 분리**:
  - `AuthForm`: 로그인/회원가입
  - `Lobby`: 대기실 (방 목록, 유저 목록 포함)
  - `RoomList` / `UserList`: 리스트 관리
  - `ChatRoom`: 채팅방
- **ChatUI**: 라우팅 및 컴포넌트 조율 담당 (`Router.ts` 활용)

### Backend
- **Middleware 개선**: `WebSocketMiddleware`에서 `ChatHandler`를 요청 범위(Request Scope) 내에서 해결하도록 수정

---

## ✅ Phase 4: 상태 관리 및 에러 처리 (완료)

### Frontend
- **중앙 집중식 상태 관리**: `src/state/AppState.ts` (Singleton) 구현
  - User, Room, Messages 등 전역 상태 관리 및 변경 알림
- **Toast 알림 시스템**: `src/ui/components/Toast.ts` 구현
  - `alert()` 대체, 세련된 UI 피드백 제공
- **에러 핸들링**: `src/utils/ErrorHandler.ts` 구현
  - 에러 유형(`NETWORK`, `VALIDATION`, `AUTH`, `SERVER`)별 통합 처리
- **빌드 최적화**: `erasableSyntaxOnly` 호환을 위해 `enum`을 `const object`로 리팩토링, 미사용 코드 제거

---

## 🔜 Phase 5: Validation 및 보안 강화 (예정)

### Frontend
- **Validator**: 입력값 검증 로직 (`src/utils/Validator.ts`)
- **보안**: `sessionStorage` 의존성 감소 및 보안 강화

### Backend
- **Validation Service**: 서버 측 입력 검증
- **보안**: 비밀번호 정책 강화, SQL Injection 방지 (Dapper 파라미터 바인딩 확인)
