using ChatServer.Utilities;
using ChatServer.WebSocket;
using Serilog;

AppLogger.Configure();

var builder = WebApplication.CreateBuilder(args);

// Add Serilog
builder.Host.UseSerilog();

var app = builder.Build();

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
