# WebSocket Chat Client

TypeScript와 Vite로 구현된 실시간 채팅 클라이언트입니다. 프레임워크 없이 Vanilla TypeScript로 구현되어 가볍고 빠릅니다.

## 주요 기능

- **실시간 채팅**: WebSocket을 통한 즉각적인 메시지 송수신
- **채팅방 관리**: 방 생성, 목록 조회, 특정 방 입장 및 퇴장
- **사용자 관리**: 회원가입, 로그인, 현재 접속자 목록 확인
- **자동 재연결**: 서버 연결이 끊겼을 때 자동으로 재연결 및 세션 복구 시도
- **상태 관리**: `AppState`를 통한 중앙 집중식 상태 관리 및 UI 동기화
- **반응형 디자인**: 모바일 및 데스크톱 환경을 지원하는 현대적인 UI

## 기술 스택

- **Language**: TypeScript
- **Build Tool**: Vite
- **Testing**: Vitest, JSDOM
- **Styling**: Vanilla CSS (BEM 방법론 적용)
- **Architecture**: Component-based architecture with Singleton State

## 시작하기

### 요구사항
- Node.js 18.0 이상
- npm 9.0 이상

### 설치 및 실행
```bash
# 의존성 설치
npm install

# 개발 서버 실행
npm run dev

# 빌드
npm run build
```

### 테스트 실행
```bash
# 모든 테스트 실행
npm test

# UI 모드로 테스트 실행
npm run test:ui

# 커버리지 확인
npm run test:coverage
```

## 프로젝트 구조

```
src/
├── client/          # WebSocket 통신 로직
├── state/           # AppState (싱글톤 상태 관리)
├── types/           # 공통 타입 정의 (models.ts)
├── ui/              # UI 관련 코드
│   ├── components/  # 재사용 가능한 UI 컴포넌트 (Auth, Lobby, Chat 등)
│   ├── Router.ts    # 클라이언트 사이드 라우팅
│   └── ChatUI.ts    # 전체 UI 조율
└── utils/           # 유틸리티 (Validator, EventEmitter, ErrorHandler)
```

## 라이센스
MIT License
