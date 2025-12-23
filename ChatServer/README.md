# Chat Server

ASP.NET Core 8.0 기반의 고성능 WebSocket 채팅 서버입니다. Dapper와 SQLite를 사용하여 가볍고 효율적인 데이터 처리를 지원합니다.

## 주요 기능

- **WebSocket 통신**: 저지연 실시간 메시징 처리
- **인증 시스템**: BCrypt를 사용한 안전한 비밀번호 해싱 및 검증
- **방 관리**: 메모리와 DB를 연동한 효율적인 채팅방 관리
- **성능 최적화**:
  - N+1 쿼리 방지를 위한 일괄 조회 로직 적용
  - `ArrayPool<byte>`를 사용한 메모리 할당 최적화
  - 브로드캐스트 시 직렬화 오버헤드 최소화
- **유연한 설정**: `appsettings.json`을 통한 WebSocket 버퍼 및 유지 시간 설정

## 기술 스택

- **Framework**: ASP.NET Core 8.0
- **Database**: SQLite
- **ORM**: Dapper
- **Logging**: Serilog
- **Testing**: xUnit, Moq, FluentAssertions

## 시작하기

### 요구사항
- .NET 8.0 SDK 이상

### 실행 방법
```bash
# 프로젝트 폴더로 이동
cd ChatServer

# 의존성 복구 및 실행
dotnet run
```

### 테스트 실행
```bash
# 테스트 프로젝트 폴더로 이동
cd ChatServer.Tests

# 테스트 실행
dotnet test
```

## 프로젝트 구조

```
ChatServer/
├── Database/        # DB 연결 팩토리 및 초기화
├── Models/          # 엔티티 및 DTO, 설정 옵션 클래스
├── Repositories/    # 데이터 액세스 계층 (인터페이스 분리)
├── Services/        # 비즈니스 로직 (인증, 방 관리, 검증)
├── WebSocket/       # WebSocket 미들웨어 및 메시지 핸들러
└── Utilities/       # 공통 유틸리티
```

## 설정 (appsettings.json)

```json
{
  "WebSocket": {
    "KeepAliveIntervalSeconds": 120,
    "BufferSizeKB": 4
  },
  "Chat": {
    "MaxRecentMessages": 50
  }
}
```

## 라이센스
MIT License
