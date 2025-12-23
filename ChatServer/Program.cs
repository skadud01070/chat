using ChatServer.Utilities;
using ChatServer.WebSocket;
using ChatServer.Database;
using ChatServer.Repositories;
using ChatServer.Repositories.Interfaces;
using ChatServer.Services;
using ChatServer.Services.Interfaces;
using Serilog;
using Microsoft.Extensions.Configuration;

// 1. 로깅 설정 초기화
AppLogger.Configure();

// 2. 빌더 생성
var builder = WebApplication.CreateBuilder(args);

// Serilog를 호스트의 로거로 사용하도록 설정
builder.Host.UseSerilog();

// 설정 파일(appsettings.json) 로드
builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

// Options Pattern 적용
builder.Services.Configure<ChatServer.Models.Options.WebSocketOptions>(
    builder.Configuration.GetSection("WebSocket"));
builder.Services.Configure<ChatServer.Models.Options.ChatOptions>(
    builder.Configuration.GetSection("Chat"));

// 3. 의존성 주입(Dependency Injection) 컨테이너에 서비스 등록

// Database 관련
builder.Services.AddSingleton<ConnectionFactory>();
builder.Services.AddSingleton<DatabaseInitializer>();

// Repositories (데이터 접근 계층) - Scoped로 변경
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();

// Services (비즈니스 로직 계층) - Scoped로 변경
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IValidationService, ValidationService>();

// 상태 관리가 필요한 서비스는 Singleton 유지
builder.Services.AddSingleton<ChatRoomManager>();
builder.Services.AddScoped<ChatHandler>();

// 4. 애플리케이션 빌드
var app = builder.Build();

// 5. 초기화 작업 실행 (비동기 처리)
using (var scope = app.Services.CreateScope())
{
    var dbInitializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    dbInitializer.Initialize();

    var chatRoomManager = scope.ServiceProvider.GetRequiredService<ChatRoomManager>();
    await chatRoomManager.LoadRoomsAsync();
}

// 6. WebSocket 옵션 설정 및 활성화
var wsConfig = builder.Configuration.GetSection("WebSocket").Get<ChatServer.Models.Options.WebSocketOptions>();
var webSocketOptions = new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(wsConfig?.KeepAliveIntervalSeconds ?? 120)
};
app.UseWebSockets(webSocketOptions);

// 7. 미들웨어 파이프라인 구성
app.UseMiddleware<WebSocketMiddleware>();

app.MapGet("/", () => "Chat Server is running!");

try
{
    // 8. 서버 실행
    Log.Information("Starting Chat Server...");
    await app.RunAsync("http://localhost:5000");
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
