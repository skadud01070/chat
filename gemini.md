# 작업 목록 (Task List)

## Phase 1: Walking Skeleton (완료)
- [x] **Backend 설정**
    - [x] .NET Console Application 생성 (`ChatServer`)
    - [x] 의존성 설치 (`Serilog`, `System.Net.WebSockets`)
    - [x] 기본 HTTP 리스너가 포함된 `Program.cs` 구현
    - [x] `WebSocketMiddleware` 구현 (Echo 로직)
    - [x] 로깅을 위한 `Serilog` 설정
- [x] **Frontend 설정**
    - [x] Vite 프로젝트 생성 (`websocket-chat-client`)
    - [x] 의존성 설치
    - [x] `WebSocketClient.ts` 구현
    - [x] 연결 테스트를 위한 기본 UI (`index.html` / `main.ts`) 생성
- [x] **검증**
    - [x] Client와 Server 간 WebSocket 연결 확인 (수동)
    - [x] Echo 기능 확인 (수동)
    - [x] 로깅 출력 확인 (수동)

## Phase 2: Database & Auth (진행 중)
- [x] **Database 설정**
    - [x] `Dapper`, `Microsoft.Data.Sqlite` 설치
    - [x] `InitialSchema.sql` 생성 (Users 테이블)
    - [x] `ConnectionFactory` 구현
- [x] **인증 (Authentication)**
    - [x] `User` 모델 구현
    - [x] `UserRepository` 구현 (생성, 사용자명으로 조회)
    - [x] `AuthService` 구현 (회원가입, 로그인 - BCrypt 사용)
    - [x] 로그인을 위한 WebSocket 프로토콜 업데이트

## Phase 3: Chat Core
- [ ] **채팅방 관리**
    - [ ] `ChatRooms`, `Messages` 테이블 생성
    - [ ] `ChatRoomManager` 구현
    - [ ] `ChatHandler` 라우팅 구현
- [ ] **Frontend 채팅 UI**
    - [ ] 채팅방 목록 UI 구현
    - [ ] 채팅방 UI 구현
    - [ ] 메시지 전송/수신 구현

## Phase 4: Polish & Refactor
- [ ] **안정성 및 신뢰성 (Reliability & Stability)**
    - [ ] Heartbeat (Ping/Pong) 메커니즘 구현
    - [ ] 클라이언트 자동 재연결 구현 (Exponential Backoff)
    - [ ] 글로벌 예외 처리 구현 (Backend)
    - [ ] 연결 타임아웃 처리 추가
- [ ] **설정 및 인프라 (Configuration & Infrastructure)**
    - [ ] 설정을 `appsettings.json`으로 분리 (DB 연결 등)
    - [ ] 클라이언트 설정을 `.env`로 분리 (서버 URL)
    - [ ] (선택 사항) Backend용 Dockerfile 추가
- [ ] **리팩토링 및 코드 품질 (Refactoring & Code Quality)**
    - [ ] 비즈니스 로직을 Service Layer로 추출
    - [ ] 코드 주석 및 문서화 추가
    - [ ] API 응답 형식 표준화 (성공/에러)
