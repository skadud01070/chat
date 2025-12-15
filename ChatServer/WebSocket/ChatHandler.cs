using System;
using System.Threading;
using System.Threading.Tasks;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ChatServer.Services;
using Serilog;

namespace ChatServer.WebSocket
{
    // 클라이언트로부터 받은 메시지를 분석하고 적절한 로직을 실행하는 핸들러 클래스입니다.
    public class ChatHandler
    {
        private readonly AuthService _authService;

        public ChatHandler(AuthService authService)
        {
            _authService = authService;
        }

        // WebSocket: System.Net.WebSockets 네임스페이스
        public async Task HandleMessageAsync(System.Net.WebSockets.WebSocket webSocket, string message)
        {
            try
            {
                // JsonDocument, JsonElement: System.Text.Json 네임스페이스
                var jsonDoc = JsonDocument.Parse(message);
                var root = jsonDoc.RootElement;

                if (root.TryGetProperty("type", out var typeElement))
                {
                    var type = typeElement.GetString();
                    switch (type)
                    {
                        case "LOGIN":
                            await HandleLoginAsync(webSocket, root);
                            break;
                        case "REGISTER":
                            await HandleRegisterAsync(webSocket, root);
                            break;
                        default:
                            await SendMessageAsync(webSocket, "ERROR", "Unknown message type");
                            break;
                    }
                }
            }
            catch (JsonException) // JsonException: System.Text.Json 네임스페이스
            {
                await SendMessageAsync(webSocket, "ERROR", "Invalid JSON format");
            }
            catch (Exception ex) // Exception: System 네임스페이스
            {
                Log.Error(ex, "Error handling message");
                await SendMessageAsync(webSocket, "ERROR", "Internal server error");
            }
        }

        private async Task HandleLoginAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                var username = payload.GetProperty("username").GetString();
                var password = payload.GetProperty("password").GetString();

                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                {
                    await SendMessageAsync(webSocket, "ERROR", "Username and password required");
                    return;
                }

                var user = await _authService.LoginAsync(username, password);
                if (user != null)
                {
                    await SendMessageAsync(webSocket, "LOGIN_SUCCESS", $"Welcome {user.Username}!");
                    Log.Information($"User logged in: {user.Username}");
                }
                else
                {
                    await SendMessageAsync(webSocket, "ERROR", "Invalid username or password");
                }
            }
        }

        private async Task HandleRegisterAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
             if (root.TryGetProperty("payload", out var payload))
            {
                var username = payload.GetProperty("username").GetString();
                var password = payload.GetProperty("password").GetString();

                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                {
                    await SendMessageAsync(webSocket, "ERROR", "Username and password required");
                    return;
                }

                var user = await _authService.RegisterAsync(username, password);
                if (user != null)
                {
                    await SendMessageAsync(webSocket, "REGISTER_SUCCESS", "Registration successful");
                    Log.Information($"User registered: {user.Username}");
                }
                else
                {
                    await SendMessageAsync(webSocket, "ERROR", "Username already exists");
                }
            }
        }

        private async Task SendMessageAsync(System.Net.WebSockets.WebSocket webSocket, string type, string payload)
        {
            var response = new { type, payload };
            // JsonSerializer: System.Text.Json 네임스페이스
            var json = JsonSerializer.Serialize(response);
            // Encoding: System.Text 네임스페이스
            var buffer = Encoding.UTF8.GetBytes(json);

            // WebSocketState, WebSocketMessageType: System.Net.WebSockets 네임스페이스
            if (webSocket.State == WebSocketState.Open)
            {
                // CancellationToken: System.Threading 네임스페이스
                await webSocket.SendAsync(
                    new ArraySegment<byte>(buffer, 0, buffer.Length),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
    }
}
