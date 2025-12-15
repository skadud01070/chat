-- Users 테이블 생성: 사용자 정보를 저장합니다.
CREATE TABLE IF NOT EXISTS Users (
    UserId INTEGER PRIMARY KEY AUTOINCREMENT, -- 고유 ID (자동 증가)
    Username TEXT NOT NULL UNIQUE,            -- 사용자명 (중복 불가)
    PasswordHash TEXT NOT NULL,               -- 암호화된 비밀번호
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP -- 가입 일시 (기본값: 현재 시간)
);

-- 검색 성능 향상을 위해 Username 컬럼에 인덱스 생성
CREATE INDEX IF NOT EXISTS IX_Users_Username ON Users(Username);

-- ChatRooms 테이블 생성: 채팅방 정보를 저장합니다.
CREATE TABLE IF NOT EXISTS ChatRooms (
    RoomId INTEGER PRIMARY KEY AUTOINCREMENT, -- 방 고유 ID
    Name TEXT NOT NULL UNIQUE,                -- 방 이름 (중복 불가)
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP -- 생성 일시
);

-- Messages 테이블 생성: 채팅 메시지를 저장합니다.
CREATE TABLE IF NOT EXISTS Messages (
    MessageId INTEGER PRIMARY KEY AUTOINCREMENT, -- 메시지 고유 ID
    RoomId INTEGER NOT NULL,                     -- 방 ID (Foreign Key)
    UserId INTEGER NOT NULL,                     -- 보낸 사용자 ID (Foreign Key)
    Content TEXT NOT NULL,                       -- 메시지 내용
    SentAt DATETIME DEFAULT CURRENT_TIMESTAMP,   -- 전송 일시
    FOREIGN KEY(RoomId) REFERENCES ChatRooms(RoomId), -- ChatRooms 테이블 참조
    FOREIGN KEY(UserId) REFERENCES Users(UserId)      -- Users 테이블 참조
);

-- 특정 방의 메시지를 빠르게 조회하기 위한 인덱스
CREATE INDEX IF NOT EXISTS IX_Messages_RoomId ON Messages(RoomId);
