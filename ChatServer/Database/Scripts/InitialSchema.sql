-- Users 테이블 생성: 사용자 정보를 저장합니다.
CREATE TABLE IF NOT EXISTS Users (
    UserId INTEGER PRIMARY KEY AUTOINCREMENT, -- 고유 ID (자동 증가)
    Username TEXT NOT NULL UNIQUE,            -- 사용자명 (중복 불가)
    PasswordHash TEXT NOT NULL,               -- 암호화된 비밀번호
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP -- 가입 일시 (기본값: 현재 시간)
);

-- 검색 성능 향상을 위해 Username 컬럼에 인덱스 생성
CREATE INDEX IF NOT EXISTS IX_Users_Username ON Users(Username);
