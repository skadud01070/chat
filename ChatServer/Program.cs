using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ChatServer.Utilities;
using ChatServer.WebSocket;
using ChatServer.Database;
using ChatServer.Repositories;
using ChatServer.Services;
using Serilog;
using Microsoft.Extensions.Configuration; // AddJsonFile 확장 메서드용
// 1. 로깅 설정 초기화
// AppLogger: ChatServer.Utilities 네임스페이스
AppLogger.Configure();

// 2. 빌더 생성
// WebApplication: Microsoft.AspNetCore.Builder 네임스페이스
var builder = WebApplication.CreateBuilder(args);

// Serilog를 호스트의 로거로 사용하도록 설정
// UseSerilog: Serilog 네임스페이스 (확장 메서드)
builder.Host.UseSerilog();

// 설정 파일(appsettings.json) 로드
builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

// 3. 의존성 주입(Dependency Injection) 컨테이너에 서비스 등록
// AddSingleton: Microsoft.Extensions.DependencyInjection 네임스페이스

// Database 관련
// ConnectionFactory: ChatServer.Database 네임스페이스
builder.Services.AddSingleton<ConnectionFactory>();
// DatabaseInitializer: ChatServer.Database 네임스페이스
builder.Services.AddSingleton<DatabaseInitializer>();

// Repositories (데이터 접근 계층)
// UserRepository: ChatServer.Repositories 네임스페이스
builder.Services.AddSingleton<UserRepository>();
// ChatRoomRepository: ChatServer.Repositories 네임스페이스
builder.Services.AddSingleton<ChatRoomRepository>();
// MessageRepository: ChatServer.Repositories 네임스페이스
builder.Services.AddSingleton<MessageRepository>();

// Services (비즈니스 로직 계층)
// AuthService: ChatServer.Services 네임스페이스
builder.Services.AddSingleton<AuthService>();
// ChatRoomManager: ChatServer.Services 네임스페이스
builder.Services.AddSingleton<ChatRoomManager>();

// WebSocket 관련
// ChatHandler: ChatServer.WebSocket 네임스페이스
builder.Services.AddSingleton<ChatHandler>();

// 4. 애플리케이션 빌드
var app = builder.Build();

// 5. 초기화 작업 실행
// GetRequiredService: Microsoft.Extensions.DependencyInjection 네임스페이스
var dbInitializer = app.Services.GetRequiredService<DatabaseInitializer>();
dbInitializer.Initialize();

// ChatRoomManager 초기화 (DB에서 방 목록 로드)
var chatRoomManager = app.Services.GetRequiredService<ChatRoomManager>();
// Wait(): 비동기 메서드를 동기적으로 기다림 (서버 시작 시 필수 작업이므로)
chatRoomManager.LoadRoomsAsync().Wait();

// 6. WebSocket 옵션 설정 및 활성화
// WebSocketOptions: Microsoft.AspNetCore.Builder 네임스페이스
// TimeSpan: System 네임스페이스
var webSocketOptions = new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromMinutes(2)
};
// UseWebSockets: Microsoft.AspNetCore.Builder 네임스페이스
app.UseWebSockets(webSocketOptions);

// 7. 미들웨어 파이프라인 구성
// WebSocketMiddleware: ChatServer.WebSocket 네임스페이스
app.UseMiddleware<WebSocketMiddleware>();

// MapGet: Microsoft.AspNetCore.Builder 네임스페이스
app.MapGet("/", () => "Chat Server is running!");

try
{
    // 8. 서버 실행
    // Log: Serilog 네임스페이스
    Log.Information("Starting Chat Server...");
    app.Run("http://localhost:5000");
}
catch (Exception ex) // Exception: System 네임스페이스
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
