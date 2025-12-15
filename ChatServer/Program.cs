using ChatServer.Utilities;
using ChatServer.WebSocket;
using ChatServer.Database;
using ChatServer.Repositories;
using ChatServer.Services;
using Serilog;

AppLogger.Configure();

var builder = WebApplication.CreateBuilder(args);

// Add Serilog
builder.Host.UseSerilog();

// Database
builder.Services.AddSingleton<ConnectionFactory>();
builder.Services.AddSingleton<DatabaseInitializer>();

// Repositories
builder.Services.AddSingleton<UserRepository>();

// Services
builder.Services.AddSingleton<AuthService>();

// WebSocket
builder.Services.AddSingleton<ChatHandler>();

var app = builder.Build();

// Initialize Database
var dbInitializer = app.Services.GetRequiredService<DatabaseInitializer>();
dbInitializer.Initialize();

// Enable WebSockets
var webSocketOptions = new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromMinutes(2)
};
app.UseWebSockets(webSocketOptions);

// Use WebSocket Middleware
app.UseMiddleware<WebSocketMiddleware>();

app.MapGet("/", () => "Chat Server is running!");

try
{
    Log.Information("Starting Chat Server...");
    app.Run("http://localhost:5000");
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
