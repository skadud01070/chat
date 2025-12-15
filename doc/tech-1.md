Program.cs
 └─ WebSocket Middleware
     └─ ChatHandler
         └─ ChatRoomManager
             └─ ClientConnection
             └─ ChatMessage


websocket-chat-client/
├── src/
│   ├── client.ts          // WebSocket 클라이언트 (Node.js용)
│   └── browser.ts         // 브라우저용 로직
├── public/
│   ├── index.html
│   └── bundle.js          // 빌드된 JS
├── dist/                  // 컴파일된 파일
├── package.json
└── tsconfig.json


SQLite


1. 구현 내용
    사용자추가 (간단 생성, 아이디, 비번)
    사용자목록
    사용자삭제
    사용자수정
    사용자조회

    채팅
    - 생성
    - 초대
    - 입장
    - 퇴장
    - 메시지
    - 조회


2. 비구현 내용

3. 목적
- c#, js, ts, db 스터디
