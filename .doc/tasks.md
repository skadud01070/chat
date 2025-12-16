# 프로젝트 작업 관리 (Task Management)

## 프로젝트 개요
- **목표**: .NET 8 + SQLite + TypeScript(Vite) 기반의 실시간 웹 채팅 시스템 구축
- **현재 단계**: Phase 4 - 안정성 확보 및 리팩토링 (Polish & Refactor)

## 진행 상황 (Progress)

### Phase 1: Walking Skeleton (완료)
- [x] Backend 프로젝트 생성 및 WebSocket 에코 서버 구현
- [x] Frontend 프로젝트 생성 및 WebSocket 클라이언트 구현
- [x] 기본 통신 테스트 완료

### Phase 2: Database & Auth (완료)
- [x] SQLite DB 연동 및 `Users` 테이블 생성
- [x] 사용자 모델(`User`) 및 리포지토리(`UserRepository`) 구현
- [x] 인증 서비스(`AuthService`) 구현 (BCrypt 암호화)
- [x] 로그인/회원가입 프로토콜 및 UI 구현
- [x] 모든 소스 코드에 초보자용 주석 추가

### Phase 3: Chat Core (완료)
이 단계에서는 실제 채팅방을 만들고 메시지를 주고받는 기능을 구현합니다.

#### 3-1. 데이터베이스 및 모델 (Database & Models)
- [x] **DB 스키마 추가**: `ChatRooms`, `Messages` 테이블 생성 SQL 작성
- [x] **모델 클래스 생성**: `ChatRoom`, `Message` 클래스 작성 (주석 포함)
- [x] **리포지토리 구현**: `ChatRoomRepository`, `MessageRepository` 구현

#### 3-2. 채팅방 관리 (Chat Room Management)
- [x] **매니저 서비스**: 메모리 상에서 활성 채팅방을 관리하는 `ChatRoomManager` 구현
- [x] **핸들러 업데이트**: `ChatHandler`에 방 생성, 입장, 퇴장 로직 추가

#### 3-3. 프론트엔드 채팅 UI (Frontend Chat UI)
- [x] **채팅방 목록 UI**: 생성된 방 목록 표시 및 입장 버튼 구현
- [x] **채팅방 UI**: 메시지 목록 표시 및 전송 기능 연동
- [x] **실시간 연동**: 메시지 수신 시 UI 업데이트 로직 구현

## Phase 4: Polish & Refactor (진행 중)
- [ ] **안정성 확보**: WebSocket 재연결 로직 및 에러 처리 강화
- [ ] **코드 리팩토링**: 설정 분리 및 코드 구조 개선
