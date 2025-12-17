# WebSocket 통신 프로토콜 문서

## 개요

본 문서는 채팅 애플리케이션의 클라이언트-서버 간 WebSocket 통신 프로토콜을 정의합니다.

### 연결 정보
- **서버 URL**: `ws://localhost:5000/ws`
- **프로토콜**: WebSocket
- **데이터 형식**: JSON (Text Frame)
- **인코딩**: UTF-8

### 메시지 구조

모든 메시지는 다음과 같은 JSON 구조를 따릅니다:

```json
{
  "type": "MESSAGE_TYPE",
  "payload": {
    // 타입별 데이터
  }
}
```

**필드 설명**:
- `type` (string, 필수): 메시지 타입을 나타내는 문자열
- `payload` (object, 필수): 타입별 데이터 객체

---

## 클라이언트 → 서버 메시지

### 1. LOGIN (로그인)

사용자 로그인 요청

**요청**:
```json
{
  "type": "LOGIN",
  "payload": {
    "username": "string",
    "password": "string"
  }
}
```

**필드**:
- `username` (string, 필수): 사용자 이름
- `password` (string, 필수): 비밀번호

**응답**:
- 성공: [LOGIN_SUCCESS](#1-login_success-로그인-성공)
- 실패: [ERROR](#7-error-에러-메시지) - "Invalid username or password"

**예시**:
```json
{
  "type": "LOGIN",
  "payload": {
    "username": "testuser",
    "password": "password123"
  }
}
```

---

### 2. REGISTER (회원가입)

신규 사용자 등록 요청

**요청**:
```json
{
  "type": "REGISTER",
  "payload": {
    "username": "string",
    "password": "string"
  }
}
```

**필드**:
- `username` (string, 필수): 사용자 이름 (고유해야 함)
- `password` (string, 필수): 비밀번호

**응답**:
- 성공: [REGISTER_SUCCESS](#2-register_success-회원가입-성공)
- 실패: [ERROR](#7-error-에러-메시지) - "Username already exists"

**예시**:
```json
{
  "type": "REGISTER",
  "payload": {
    "username": "newuser",
    "password": "securepass456"
  }
}
```

---

### 3. CREATE_ROOM (채팅방 생성)

새로운 채팅방 생성 요청

**요청**:
```json
{
  "type": "CREATE_ROOM",
  "payload": {
    "name": "string"
  }
}
```

**필드**:
- `name` (string, 필수): 채팅방 이름 (고유해야 함)

**응답**:
- 성공: [ROOM_CREATED](#3-room_created-방-생성-완료)
- 실패: [ERROR](#7-error-에러-메시지) - "Room name already exists"

**예시**:
```json
{
  "type": "CREATE_ROOM",
  "payload": {
    "name": "General Chat"
  }
}
```

---

### 4. GET_ROOMS (방 목록 조회)

전체 채팅방 목록 조회 요청

**요청**:
```json
{
  "type": "GET_ROOMS",
  "payload": {}
}
```

**필드**: 없음 (빈 payload)

**응답**:
- 성공: [ROOMS_LIST](#4-rooms_list-방-목록-응답)

**예시**:
```json
{
  "type": "GET_ROOMS",
  "payload": {}
}
```

---

### 5. JOIN_ROOM (채팅방 입장)

특정 채팅방에 입장 요청

**요청**:
```json
{
  "type": "JOIN_ROOM",
  "payload": {
    "roomId": number,
    "userId": number
  }
}
```

**필드**:
- `roomId` (number, 필수): 입장할 채팅방 ID
- `userId` (number, 필수): 현재 로그인한 사용자 ID

**응답**:
- 성공: [JOIN_SUCCESS](#5-join_success-방-입장-완료) + [RECENT_MESSAGES](#6-recent_messages-이전-메시지-목록)
- 실패: [ERROR](#7-error-에러-메시지)

**예시**:
```json
{
  "type": "JOIN_ROOM",
  "payload": {
    "roomId": 1,
    "userId": 123
  }
}
```

**참고**: 입장 성공 시 서버는 자동으로 최근 50개 메시지를 `RECENT_MESSAGES`로 전송합니다.

---

### 6. SEND_MESSAGE (메시지 전송)

채팅방에 메시지 전송

**요청**:
```json
{
  "type": "SEND_MESSAGE",
  "payload": {
    "roomId": number,
    "userId": number,
    "username": "string",
    "content": "string"
  }
}
```

**필드**:
- `roomId` (number, 필수): 메시지를 보낼 채팅방 ID
- `userId` (number, 필수): 발신자 사용자 ID
- `username` (string, 필수): 발신자 사용자 이름
- `content` (string, 필수): 메시지 내용

**응답**:
- 성공: 같은 방의 모든 클라이언트에게 [NEW_MESSAGE](#8-new_message-새-메시지-브로드캐스트) 브로드캐스트
- 실패: [ERROR](#7-error-에러-메시지)

**예시**:
```json
{
  "type": "SEND_MESSAGE",
  "payload": {
    "roomId": 1,
    "userId": 123,
    "username": "testuser",
    "content": "안녕하세요!"
  }
}
```

**참고**: 메시지는 DB에 저장되며, 같은 방에 있는 모든 사용자(발신자 포함)에게 브로드캐스트됩니다.

---

## 서버 → 클라이언트 메시지

### 1. LOGIN_SUCCESS (로그인 성공)

로그인 성공 응답

**응답**:
```json
{
  "type": "LOGIN_SUCCESS",
  "payload": {
    "message": "string",
    "userId": number,
    "username": "string"
  }
}
```

**필드**:
- `message` (string): 환영 메시지
- `userId` (number): 사용자 고유 ID
- `username` (string): 사용자 이름

**예시**:
```json
{
  "type": "LOGIN_SUCCESS",
  "payload": {
    "message": "Welcome testuser!",
    "userId": 123,
    "username": "testuser"
  }
}
```

**클라이언트 처리**:
- `userId`와 `username`을 로컬 상태에 저장
- 로비 화면으로 전환

---

### 2. REGISTER_SUCCESS (회원가입 성공)

회원가입 성공 응답

**응답**:
```json
{
  "type": "REGISTER_SUCCESS",
  "payload": "Registration successful"
}
```

**필드**:
- `payload` (string): 성공 메시지

**예시**:
```json
{
  "type": "REGISTER_SUCCESS",
  "payload": "Registration successful"
}
```

**클라이언트 처리**:
- 사용자에게 성공 알림 표시
- 로그인 화면으로 유도

---

### 3. ROOM_CREATED (방 생성 완료)

채팅방 생성 성공 응답

**응답**:
```json
{
  "type": "ROOM_CREATED",
  "payload": {
    "RoomId": number,
    "Name": "string",
    "CreatedAt": "string"
  }
}
```

**필드**:
- `RoomId` (number): 생성된 채팅방 ID
- `Name` (string): 채팅방 이름
- `CreatedAt` (string): 생성 일시 (ISO 8601 형식)

**예시**:
```json
{
  "type": "ROOM_CREATED",
  "payload": {
    "RoomId": 5,
    "Name": "General Chat",
    "CreatedAt": "2025-12-17T10:30:00Z"
  }
}
```

**클라이언트 처리**:
- 생성된 방을 방 목록에 추가
- 사용자에게 성공 알림 표시

---

### 4. ROOMS_LIST (방 목록 응답)

전체 채팅방 목록 응답

**응답**:
```json
{
  "type": "ROOMS_LIST",
  "payload": [
    {
      "RoomId": number,
      "Name": "string",
      "CreatedAt": "string"
    }
  ]
}
```

**필드**:
- `payload` (array): 채팅방 객체 배열
  - `RoomId` (number): 채팅방 ID
  - `Name` (string): 채팅방 이름
  - `CreatedAt` (string): 생성 일시

**예시**:
```json
{
  "type": "ROOMS_LIST",
  "payload": [
    {
      "RoomId": 1,
      "Name": "General",
      "CreatedAt": "2025-12-15T08:00:00Z"
    },
    {
      "RoomId": 2,
      "Name": "Random",
      "CreatedAt": "2025-12-16T12:00:00Z"
    }
  ]
}
```

**클라이언트 처리**:
- 방 목록 UI 업데이트

---

### 5. JOIN_SUCCESS (방 입장 완료)

채팅방 입장 성공 응답

**응답**:
```json
{
  "type": "JOIN_SUCCESS",
  "payload": {
    "roomId": number
  }
}
```

**필드**:
- `roomId` (number): 입장한 채팅방 ID

**예시**:
```json
{
  "type": "JOIN_SUCCESS",
  "payload": {
    "roomId": 1
  }
}
```

**클라이언트 처리**:
- 현재 방 ID 저장
- 채팅 화면으로 전환

**참고**: 이 메시지 직후 [RECENT_MESSAGES](#6-recent_messages-이전-메시지-목록)가 자동으로 전송됩니다.

---

### 6. RECENT_MESSAGES (이전 메시지 목록)

채팅방 입장 시 최근 메시지 목록 전송

**응답**:
```json
{
  "type": "RECENT_MESSAGES",
  "payload": [
    {
      "MessageId": number,
      "RoomId": number,
      "UserId": number,
      "Username": "string",
      "Content": "string",
      "SentAt": "string"
    }
  ]
}
```

**필드**:
- `payload` (array): 메시지 객체 배열 (최대 50개, 최신순)
  - `MessageId` (number): 메시지 고유 ID
  - `RoomId` (number): 채팅방 ID
  - `UserId` (number): 발신자 ID
  - `Username` (string): 발신자 이름
  - `Content` (string): 메시지 내용
  - `SentAt` (string): 전송 일시 (ISO 8601 형식)

**예시**:
```json
{
  "type": "RECENT_MESSAGES",
  "payload": [
    {
      "MessageId": 10,
      "RoomId": 1,
      "UserId": 123,
      "Username": "testuser",
      "Content": "안녕하세요",
      "SentAt": "2025-12-17T10:25:00Z"
    },
    {
      "MessageId": 11,
      "RoomId": 1,
      "UserId": 456,
      "Username": "anotheruser",
      "Content": "반갑습니다",
      "SentAt": "2025-12-17T10:26:00Z"
    }
  ]
}
```

**클라이언트 처리**:
- 배열을 역순으로 정렬 (과거 → 최신 순)
- 채팅 화면에 메시지 표시

---

### 7. ERROR (에러 메시지)

서버 에러 또는 요청 실패 응답

**응답**:
```json
{
  "type": "ERROR",
  "payload": "string"
}
```

**필드**:
- `payload` (string): 에러 메시지

**에러 메시지 종류**:
- `"Invalid JSON format"`: JSON 파싱 실패
- `"Unknown message type"`: 알 수 없는 메시지 타입
- `"Username and password required"`: 필수 필드 누락
- `"Invalid username or password"`: 로그인 실패
- `"Username already exists"`: 회원가입 시 중복 사용자명
- `"Room name required"`: 방 이름 누락
- `"Room name already exists"`: 방 생성 시 중복 방 이름
- `"Internal server error"`: 서버 내부 오류

**예시**:
```json
{
  "type": "ERROR",
  "payload": "Invalid username or password"
}
```

**클라이언트 처리**:
- 사용자에게 에러 메시지 표시
- 적절한 에러 처리 (재시도, 입력 검증 등)

---

### 8. NEW_MESSAGE (새 메시지 브로드캐스트)

채팅방의 모든 사용자에게 실시간 메시지 브로드캐스트

**응답**:
```json
{
  "type": "NEW_MESSAGE",
  "payload": {
    "roomId": number,
    "userId": number,
    "username": "string",
    "content": "string",
    "sentAt": "string"
  }
}
```

**필드**:
- `roomId` (number): 채팅방 ID
- `userId` (number): 발신자 ID
- `username` (string): 발신자 이름
- `content` (string): 메시지 내용
- `sentAt` (string): 전송 일시 (ISO 8601 형식)

**예시**:
```json
{
  "type": "NEW_MESSAGE",
  "payload": {
    "roomId": 1,
    "userId": 123,
    "username": "testuser",
    "content": "안녕하세요!",
    "sentAt": "2025-12-17T10:30:15Z"
  }
}
```

**클라이언트 처리**:
- 현재 방 ID와 일치하는 경우 메시지 표시
- 발신자 본인 포함 모든 사용자가 수신

**참고**: 이 메시지는 `SEND_MESSAGE` 요청의 응답으로 같은 방의 모든 사용자에게 전송됩니다.

---

## 통신 흐름 예시

### 1. 회원가입 및 로그인 흐름

```mermaid
sequenceDiagram
    participant C as Client
    participant S as Server

    C->>S: REGISTER {username, password}
    S->>C: REGISTER_SUCCESS

    C->>S: LOGIN {username, password}
    S->>C: LOGIN_SUCCESS {userId, username}
```

**메시지 순서**:
```
1. Client → Server: {"type":"REGISTER","payload":{"username":"test","password":"1234"}}
2. Server → Client: {"type":"REGISTER_SUCCESS","payload":"Registration successful"}
3. Client → Server: {"type":"LOGIN","payload":{"username":"test","password":"1234"}}
4. Server → Client: {"type":"LOGIN_SUCCESS","payload":{"userId":1,"username":"test"}}
```

---

### 2. 방 생성 및 입장 흐름

```mermaid
sequenceDiagram
    participant C as Client
    participant S as Server

    C->>S: CREATE_ROOM {name}
    S->>C: ROOM_CREATED {RoomId, Name}

    C->>S: JOIN_ROOM {roomId, userId}
    S->>C: JOIN_SUCCESS {roomId}
    S->>C: RECENT_MESSAGES [messages]
```

**메시지 순서**:
```
1. Client → Server: {"type":"CREATE_ROOM","payload":{"name":"General"}}
2. Server → Client: {"type":"ROOM_CREATED","payload":{"RoomId":1,"Name":"General"}}
3. Client → Server: {"type":"JOIN_ROOM","payload":{"roomId":1,"userId":1}}
4. Server → Client: {"type":"JOIN_SUCCESS","payload":{"roomId":1}}
5. Server → Client: {"type":"RECENT_MESSAGES","payload":[...]}
```

---

### 3. 메시지 송수신 흐름

```mermaid
sequenceDiagram
    participant C1 as Client 1
    participant S as Server
    participant C2 as Client 2

    C1->>S: SEND_MESSAGE {roomId, userId, content}
    S-->>C1: NEW_MESSAGE (broadcast)
    S-->>C2: NEW_MESSAGE (broadcast)
```

**메시지 순서**:
```
1. Client 1 → Server: {"type":"SEND_MESSAGE","payload":{"roomId":1,"userId":1,"username":"user1","content":"Hello"}}
2. Server → Client 1: {"type":"NEW_MESSAGE","payload":{"roomId":1,"userId":1,"username":"user1","content":"Hello","sentAt":"2025-12-17T10:30:00Z"}}
3. Server → Client 2: {"type":"NEW_MESSAGE","payload":{"roomId":1,"userId":1,"username":"user1","content":"Hello","sentAt":"2025-12-17T10:30:00Z"}}
```

---

## 연결 관리

### 연결 생성
```javascript
const socket = new WebSocket('ws://localhost:5000/ws');

socket.onopen = () => {
    console.log('Connected to server');
};
```

### 연결 종료
```javascript
socket.onclose = () => {
    console.log('Disconnected from server');
    // 재연결 로직 실행
};
```

### 에러 처리
```javascript
socket.onerror = (error) => {
    console.error('WebSocket error:', error);
};
```

### 재연결 전략

현재 클라이언트는 자동 재연결 기능을 제공합니다:
- 연결 끊김 감지 시 3초 후 재연결 시도
- 재연결 성공 시 자동 로그인 및 방 재입장

```javascript
socket.onclose = () => {
    setTimeout(() => {
        // 재연결 시도
        connect();
    }, 3000);
};
```

---

## 보안 고려사항

### 현재 구현의 제약사항

1. **평문 전송**: 비밀번호가 평문으로 전송됨
   - **권장**: HTTPS/WSS 사용

2. **토큰 인증 부재**: 세션 기반 인증 미구현
   - **권장**: JWT 또는 세션 토큰 사용

3. **권한 검증 부족**: 방 입장 시 권한 확인 없음
   - **권장**: 사용자별 방 접근 권한 확인

4. **입력 검증 미흡**: 기본적인 `IsNullOrEmpty` 검증만 존재
   - **권장**: 길이 제한, 특수문자 검증, XSS 방어

---

## 버전 정보

- **프로토콜 버전**: 1.0
- **작성일**: 2025-12-17
- **서버 버전**: ASP.NET Core 8.0
- **클라이언트 버전**: TypeScript + Vite

---

## 변경 이력

| 날짜 | 버전 | 변경 내용 |
|------|------|-----------|
| 2025-12-17 | 1.0 | 초기 프로토콜 문서 작성 |

---

## 참고 자료

- [WebSocket API (MDN)](https://developer.mozilla.org/en-US/docs/Web/API/WebSocket)
- [RFC 6455 - The WebSocket Protocol](https://tools.ietf.org/html/rfc6455)
- [System.Text.Json](https://learn.microsoft.com/en-us/dotnet/api/system.text.json)
