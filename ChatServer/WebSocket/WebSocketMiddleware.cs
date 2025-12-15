using System.Net.WebSockets;
using System.Text;
using ChatServer.Utilities;
using Serilog;

namespace ChatServer.WebSocket
{
    // WebSocket 연결 요청을 가로채서 처리하는 미들웨어 클래스입니다.
    // HTTP 요청 중 "/ws" 경로로 들어오는 WebSocket 요청만 처리합니다.
    public class WebSocketMiddleware
    {
        private readonly RequestDelegate _next; // 다음 미들웨어 (WebSocket이 아닐 때 넘기기 위함)
        private readonly ChatHandler _chatHandler; // 실제 메시지 처리를 담당하는 핸들러

        // 생성자: 필요한 객체들을 주입받습니다.
        public WebSocketMiddleware(RequestDelegate next, ChatHandler chatHandler)
        {
            _next = next;
            _chatHandler = chatHandler;
        }

        // 요청이 들어올 때마다 실행되는 함수
        public async Task InvokeAsync(HttpContext context)
        {
            // 1. 요청 경로가 "/ws" 인지 확인합니다.
            if (context.Request.Path == "/ws")
            {
                // 2. WebSocket 요청인지 확인합니다.
                if (context.WebSockets.IsWebSocketRequest)
                {
                    // 3. WebSocket 연결을 수락합니다. (이제부터 실시간 통신 시작)
                    using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                    Log.Information("WebSocket Connected");
                    
                    // 4. 연결이 끊길 때까지 메시지를 주고받는 루프를 실행합니다.
                    await HandleConnection(webSocket);
                }
                else
                {
                    // WebSocket 요청이 아니면 400 Bad Request 에러를 반환합니다.
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                }
            }
            else
            {
                // "/ws" 경로가 아니면 다음 미들웨어로 요청을 넘깁니다.
                await _next(context);
            }
        }

        // 연결된 WebSocket을 처리하는 함수 (메시지 수신 루프)
        private async Task HandleConnection(System.Net.WebSockets.WebSocket webSocket)
        {
            var buffer = new byte[1024 * 4]; // 메시지를 담을 버퍼 (4KB)
            
            try 
            {
                // 첫 번째 메시지를 기다립니다.
                var receiveResult = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);

                // 연결 종료 요청이 올 때까지 계속 반복합니다.
                while (!receiveResult.CloseStatus.HasValue)
                {
                    // 받은 바이트 배열을 문자열로 변환합니다.
                    var message = Encoding.UTF8.GetString(buffer, 0, receiveResult.Count);
                    Log.Information($"Received: {message}");

                    // ChatHandler에게 메시지 처리를 위임합니다.
                    await _chatHandler.HandleMessageAsync(webSocket, message);

                    // 다음 메시지를 기다립니다.
                    receiveResult = await webSocket.ReceiveAsync(
                        new ArraySegment<byte>(buffer), CancellationToken.None);
                }

                // 루프가 끝나면(연결 종료 요청), 연결을 닫습니다.
                await webSocket.CloseAsync(
                    receiveResult.CloseStatus.Value,
                    receiveResult.CloseStatusDescription,
                    CancellationToken.None);
            }
            catch (WebSocketException ex)
            {
                // 통신 중 에러가 발생하면 로그를 남깁니다.
                Log.Warning($"WebSocket error: {ex.Message}");
            }
            
            Log.Information("WebSocket Disconnected");
        }
    }
}
