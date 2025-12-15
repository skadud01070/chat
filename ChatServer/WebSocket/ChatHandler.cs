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

        // 생성자: 인증 처리를 위해 AuthService를 주입받습니다.
        public ChatHandler(AuthService authService)
        {
            _authService = authService;
        }

        // 메시지 처리 메인 함수
        public async Task HandleMessageAsync(System.Net.WebSockets.WebSocket webSocket, string message)
        {
            try
            {
                // 1. 받은 메시지(JSON 문자열)를 파싱합니다.
                var jsonDoc = JsonDocument.Parse(message);
                var root = jsonDoc.RootElement;

                // 2. "type" 속성을 확인하여 어떤 종류의 메시지인지 판단합니다.
                if (root.TryGetProperty("type", out var typeElement))
                {
                    var type = typeElement.GetString();
                    switch (type)
                    {
                        case "LOGIN": // 로그인 요청인 경우
                            await HandleLoginAsync(webSocket, root);
                            break;
                        case "REGISTER": // 회원가입 요청인 경우
                            await HandleRegisterAsync(webSocket, root);
                            break;
                        default: // 알 수 없는 타입인 경우
                            await SendMessageAsync(webSocket, "ERROR", "Unknown message type");
                            break;
                    }
                }
            }
            catch (JsonException)
            {
                // JSON 형식이 잘못된 경우 에러 메시지 전송
                await SendMessageAsync(webSocket, "ERROR", "Invalid JSON format");
            }
            catch (Exception ex)
            {
                // 기타 서버 에러 발생 시 로그를 남기고 에러 메시지 전송
                Log.Error(ex, "Error handling message");
                await SendMessageAsync(webSocket, "ERROR", "Internal server error");
            }
        }

        // 로그인 요청 처리 함수
        private async Task HandleLoginAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            // payload에서 username과 password를 꺼냅니다.
            if (root.TryGetProperty("payload", out var payload))
            {
                var username = payload.GetProperty("username").GetString();
                var password = payload.GetProperty("password").GetString();

                // 입력값 검증
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                {
                    await SendMessageAsync(webSocket, "ERROR", "Username and password required");
                    return;
                }

                // AuthService를 통해 로그인 시도
                var user = await _authService.LoginAsync(username, password);
                if (user != null)
                {
                    // 성공 시 LOGIN_SUCCESS 메시지 전송
                    await SendMessageAsync(webSocket, "LOGIN_SUCCESS", $"Welcome {user.Username}!");
                    Log.Information($"User logged in: {user.Username}");
                }
                else
                {
                    // 실패 시 에러 메시지 전송
                    await SendMessageAsync(webSocket, "ERROR", "Invalid username or password");
                }
            }
        }

        // 회원가입 요청 처리 함수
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

                // AuthService를 통해 회원가입 시도
                var user = await _authService.RegisterAsync(username, password);
                if (user != null)
                {
                    // 성공 시 REGISTER_SUCCESS 메시지 전송
                    await SendMessageAsync(webSocket, "REGISTER_SUCCESS", "Registration successful");
                    Log.Information($"User registered: {user.Username}");
                }
                else
                {
                    // 실패(이미 존재하는 아이디 등) 시 에러 메시지 전송
                    await SendMessageAsync(webSocket, "ERROR", "Username already exists");
                }
            }
        }

        // 클라이언트에게 메시지를 보내는 헬퍼 함수
        private async Task SendMessageAsync(System.Net.WebSockets.WebSocket webSocket, string type, string payload)
        {
            // 보낼 데이터를 익명 객체로 만들고 JSON으로 변환합니다.
            var response = new { type, payload };
            var json = JsonSerializer.Serialize(response);
            var buffer = Encoding.UTF8.GetBytes(json);

            // 연결이 열려있을 때만 전송합니다.
            if (webSocket.State == WebSocketState.Open)
            {
                await webSocket.SendAsync(
                    new ArraySegment<byte>(buffer, 0, buffer.Length),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
    }
}
